using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Services.Accounting;
using Digipac.Tests.TestSupport;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests;

public sealed class OperationsModuleTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.Sales, "seller-1");
    private readonly ToggleablePac _pac = new(new SandboxPacService(new FixedTimeProvider(TestHarness.NowUtc)));
    private readonly SalesAccountingStack _stack;

    public OperationsModuleTests()
    {
        _stack = new SalesAccountingStack(_harness, pac: _pac);
        // El vendedor opera en la sucursal 1: las devoluciones validan su alcance.
        _harness.Db.AuthUsers.Add(new AuthUser { Id = "seller-1", Username = "vendedor.matriz", Role = AppRoles.Sales, WarehouseId = 1, IsActive = true });
        _harness.Db.SaveChanges();
    }

    public void Dispose() => _harness.Dispose();

    private async Task<Material> MaterialAsync(decimal onHand)
    {
        var stock = await _harness.AddStockAsync(onHand);
        var material = await _harness.Db.Materials.SingleAsync(item => item.Id == stock.MaterialId, TestHarness.Ct);
        material.TaxRate = 16m;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return material;
    }

    private Task<SalesOrderResponse> SellAsync(Material material, decimal quantity, SalesPaymentRequest payment, int? customerId = null) =>
        _stack.Sales.CreateAsync(new CreateSalesOrderRequest
        {
            Customer = "Constructora", CustomerId = customerId, CustomerPhone = "9991234567", Weight = 10m, DeliveryAddress = "Calle 60 #500, Centro",
            Sector = "Centro", WarehouseId = 1, Payment = payment,
            Lines = [new SalesOrderLineRequest { MaterialId = material.Id, Quantity = quantity, UnitPrice = 100m }],
        }, TestHarness.Ct);

    // ---- Idempotencia del timbrado

    [Fact]
    public async Task A_retry_after_a_lost_pac_response_recovers_the_same_uuid_without_stamping_twice()
    {
        var cement = await MaterialAsync(10m);
        _pac.LoseNextResponse = true;
        var sale = await SellAsync(cement, 1m, new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 200m });

        var invoice = await _harness.Db.CfdiInvoices.AsNoTracking().SingleAsync(item => item.Id == sale.Fiscal!.InvoiceId, TestHarness.Ct);
        Assert.Equal((CfdiStatus.Error, 1, 1), (invoice.Status, invoice.StampAttempts, _pac.StampCalls));
        Assert.Equal(64, invoice.IdempotencyKey!.Length);

        // El PAC sí lo timbró: el reintento lo consulta con la misma clave y recupera el UUID sin pedir otro timbrado.
        var retried = await _stack.Cfdi.StampAsync(invoice.Id, TestHarness.Ct);
        Assert.Equal((CfdiStatus.Stamped, 1), (retried.Status, _pac.StampCalls));
        Assert.Equal(SandboxPacService.UuidFor(invoice.IdempotencyKey), retried.Uuid);

        // Aunque alguien vuelva a enviar el mismo comprobante, el PAC responde el mismo UUID.
        var again = await _pac.TimbrarAsync(retried.Xml!, invoice.IdempotencyKey, TestHarness.Ct);
        Assert.Equal(retried.Uuid, again.Uuid);
    }

    // ---- Devoluciones, notas de crédito y reembolsos

    [Fact]
    public async Task Partial_return_of_a_paid_sale_emits_a_related_credit_note_refunds_the_cash_cut_and_frees_stock()
    {
        var cement = await MaterialAsync(20m);
        var sale = await SellAsync(cement, 10m, new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 1_200m });
        var stockBefore = await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal(10m, stockBefore.QuantityReserved);
        var original = await _harness.Db.CfdiInvoices.AsNoTracking().SingleAsync(item => item.Id == sale.Fiscal!.InvoiceId, TestHarness.Ct);

        var partial = await _stack.Returns.CreateAsync(sale.Id, new CreateSalesReturnRequest
        {
            Reason = "Cliente pidió de más", RefundMethod = "Cash", Lines = [new SalesReturnLineRequest { SalesOrderLineId = sale.Lines[0].Id, Quantity = 4m }],
        }, TestHarness.Ct);

        Assert.Equal(("Partial", 464m, 464m, 0m, "Cash"), (partial.Kind, partial.Total, partial.RefundAmount, partial.AppliedToReceivable, partial.RefundMethod));
        Assert.Equal(("Stamped", original.Uuid), (partial.CreditNoteStatus, partial.RelatedUuid));

        var note = await _harness.Db.CfdiInvoices.AsNoTracking().SingleAsync(item => item.Id == partial.CreditNoteInvoiceId, TestHarness.Ct);
        Assert.Equal((CfdiType.Egress, "NC", 464m), (note.Type, note.Serie, note.Total));
        Assert.Contains("TipoDeComprobante=\"E\"", note.Xml);
        Assert.Contains($"<cfdi:CfdiRelacionados TipoRelacion=\"01\"><cfdi:CfdiRelacionado UUID=\"{original.Uuid}\"", note.Xml);
        Assert.Contains("UsoCFDI=\"S01\"", note.Xml); // venta a público en general

        var refund = await _harness.Db.SalesPayments.AsNoTracking().SingleAsync(item => item.IsRefund, TestHarness.Ct);
        Assert.Equal((-464m, PaymentInstrument.Cash), (refund.Amount, refund.Instrument));
        var cut = (await _stack.Cash.SummaryAsync(null, null, 1, TestHarness.Ct)).Cuts.Single();
        Assert.Equal(696m, cut.Cash); // 1,160 cobrados − 464 reembolsados

        var stock = await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal((20m, 6m), (stock.QuantityOnHand, stock.QuantityReserved)); // seguía apartado: solo se libera

        var entry = await _harness.Db.AccountingEntries.Include(item => item.Lines).AsNoTracking().SingleAsync(item => item.SourceType == AccountingSources.Return, TestHarness.Ct);
        Assert.Equal(AccountingEntryType.Expense, entry.Type);
        Assert.Equal(entry.Lines.Sum(line => line.Debit), entry.Lines.Sum(line => line.Credit));
        Assert.Contains(entry.Lines, line => line.AccountCode == ChartOfAccounts.SalesReturns.Code && line.Debit == 400m);

        var order = await _harness.Db.DeliveryOrders.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal((464m, 464m, 0m), (order.ReturnedAmount, order.RefundedAmount, order.BalanceDue));

        // Ya despachado, el resto vuelve a existencia; la última devolución cierra la venta.
        await _harness.Reservations.DispatchForOrderAsync(sale.Id, 1m, "almacen", "Entrega", TestHarness.Ct);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        var total = await _stack.Returns.CreateAsync(sale.Id, new CreateSalesReturnRequest { Reason = "Cancelación de la venta", RefundMethod = "Cash", ReturnAll = true }, TestHarness.Ct);
        Assert.Equal(("Total", 696m, 6m), (total.Kind, total.Total, total.Lines[0].RestockedQuantity));
        Assert.Equal(20m, (await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(TestHarness.Ct)).QuantityOnHand);

        var none = await Assert.ThrowsAsync<BusinessRuleException>(() => _stack.Returns.CreateAsync(sale.Id,
            new CreateSalesReturnRequest { Reason = "Otra vez", RefundMethod = "Cash", ReturnAll = true }, TestHarness.Ct));
        Assert.Equal("returns.nothing_to_return", none.ErrorCode);
    }

    [Fact]
    public async Task Damaged_returned_material_goes_to_quarantine_and_comes_back_only_after_review()
    {
        var cement = await MaterialAsync(20m);
        var sale = await SellAsync(cement, 10m, new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 1_200m });
        var stock = await _harness.Db.WarehouseStocks.SingleAsync(TestHarness.Ct);
        new InventoryPostingService(_harness.Db).Issue(stock, 10m, InventoryMovementType.SaleDispatch, fromReserved: true,
            MovementReference.ForOrder(sale.Id, "seller-1", "Entrega"));
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        var invalid = await Assert.ThrowsAsync<BadRequestException>(() => _stack.Returns.CreateAsync(sale.Id, new CreateSalesReturnRequest
        {
            Reason = "Sacos rotos", ReasonCode = "Capricho", RefundMethod = "Cash", Lines = [new SalesReturnLineRequest { SalesOrderLineId = sale.Lines[0].Id, Quantity = 1m }],
        }, TestHarness.Ct));
        Assert.Equal("returns.invalid_reason_code", invalid.ErrorCode);

        await _stack.Returns.CreateAsync(sale.Id, new CreateSalesReturnRequest
        {
            Reason = "Sacos rotos en la entrega", ReasonCode = "DamagedInTransit", RefundMethod = "Cash",
            Lines = [new SalesReturnLineRequest { SalesOrderLineId = sale.Lines[0].Id, Quantity = 3m, Condition = ReturnCondition.Damaged },
                     new SalesReturnLineRequest { SalesOrderLineId = sale.Lines[0].Id, Quantity = 1m }],
        }, TestHarness.Ct);
        var line = await _harness.Db.SalesReturnLines.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal((ReturnCondition.Damaged, 4m, 0m), (line.Condition, line.QuarantinedQuantity, line.RestockedQuantity));
        Assert.Equal(10m, (await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(TestHarness.Ct)).QuantityOnHand); // 20 − 10 entregados; nada regresa a venta
        var item = await _harness.Db.QuarantineItems.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal((4m, QuarantineStatus.Pending), (item.Quantity, item.Status));

        _harness.ActAs(AppRoles.Inventory, "almacen-1");
        var returns = new SupplierReturnService(_harness.Db, _harness.User, _harness.Clock, new InventoryPostingService(_harness.Db), _stack.Posting,
            new TreasuryService(_harness.Db, _harness.User, _harness.Clock, _stack.Posting));
        var resolved = await returns.ResolveQuarantineAsync(item.Id, new ResolveQuarantineRequest { Resolution = QuarantineStatus.Restocked, Notes = "Solo la bolsa exterior rota" }, TestHarness.Ct);
        Assert.Equal("Restocked", resolved.Status);
        Assert.Equal(14m, (await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(TestHarness.Ct)).QuantityOnHand);
        var again = await Assert.ThrowsAsync<ConflictException>(() => returns.ResolveQuarantineAsync(item.Id,
            new ResolveQuarantineRequest { Resolution = QuarantineStatus.WrittenOff, Notes = "Segunda revisión del mismo" }, TestHarness.Ct));
        Assert.Equal("quarantine.already_resolved", again.ErrorCode);
    }

    [Fact]
    public async Task Large_returns_are_registered_by_accounting_and_cash_refunds_cannot_exceed_the_drawer()
    {
        var cement = await MaterialAsync(40m);
        var sale = await SellAsync(cement, 30m, new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 3_500m });
        var blocked = await Assert.ThrowsAsync<ForbiddenException>(() => _stack.Returns.CreateAsync(sale.Id,
            new CreateSalesReturnRequest { Reason = "Cancelación total", RefundMethod = "Cash", ReturnAll = true }, TestHarness.Ct));
        Assert.Equal("returns.approval_required", blocked.ErrorCode);

        // Con turno abierto, el reembolso en efectivo no puede superar el cajón (fondo 100, sin cobros en este turno).
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        _harness.Db.CashRegisterCuts.Add(new CashRegisterCut
        {
            WarehouseId = 1, BusinessDate = _harness.Clock.Today, Sequence = 99, Status = CashCutStatus.Open, OpenedAtUtc = TestHarness.NowUtc,
            CashierUserId = "conta-1", OpeningFloat = 100m,
        });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        var drawer = await Assert.ThrowsAsync<BusinessRuleException>(() => _stack.Returns.CreateAsync(sale.Id, new CreateSalesReturnRequest
        {
            Reason = "Cliente pidió de más", RefundMethod = "Cash", Lines = [new SalesReturnLineRequest { SalesOrderLineId = sale.Lines[0].Id, Quantity = 2m }],
        }, TestHarness.Ct));
        Assert.Equal("returns.cash_insufficient", drawer.ErrorCode);
    }

    [Fact]
    public async Task Returning_an_unpaid_credit_sale_reduces_the_receivable_instead_of_refunding()
    {
        var cement = await MaterialAsync(20m);
        var (customer, evaluationId) = await _stack.ApprovedCreditAsync(1_160m);
        var sale = await SellAsync(cement, 10m, new SalesPaymentRequest { Method = SalesPaymentMethod.Credit, CreditEvaluationId = evaluationId, DownPayment = 0m }, customer.Id);

        var cashAttempt = await _stack.Returns.CreateAsync(sale.Id, new CreateSalesReturnRequest
        {
            Reason = "Material dañado", RefundMethod = "Cash", Lines = [new SalesReturnLineRequest { SalesOrderLineId = sale.Lines[0].Id, Quantity = 2m }],
        }, TestHarness.Ct);

        Assert.Equal((0m, 232m, "CreditToReceivable"), (cashAttempt.RefundAmount, cashAttempt.AppliedToReceivable, cashAttempt.RefundMethod));
        var receivable = await _harness.Db.AccountsReceivable.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal(928m, receivable.Balance);
        Assert.False(await _harness.Db.SalesPayments.AnyAsync(item => item.IsRefund, TestHarness.Ct));
        var note = await _harness.Db.CfdiInvoices.AsNoTracking().SingleAsync(item => item.Type == CfdiType.Egress, TestHarness.Ct);
        Assert.Contains("UsoCFDI=\"G02\"", note.Xml);
    }

    [Fact]
    public async Task Returns_need_a_stamped_invoice_and_a_valid_refund_method()
    {
        var cement = await MaterialAsync(20m);
        var card = await SellAsync(cement, 1m, new SalesPaymentRequest { Method = SalesPaymentMethod.Card, Instrument = PaymentInstrument.CreditCard, Reference = "883421" });
        var line = new SalesReturnLineRequest { SalesOrderLineId = card.Lines[0].Id, Quantity = 1m };

        var noReference = await Assert.ThrowsAsync<BadRequestException>(() => _stack.Returns.CreateAsync(card.Id,
            new CreateSalesReturnRequest { Reason = "Devolución", RefundMethod = "CardReversal", Lines = [line] }, TestHarness.Ct));
        Assert.Equal("returns.reference_required", noReference.ErrorCode);
        var toReceivable = await Assert.ThrowsAsync<BusinessRuleException>(() => _stack.Returns.CreateAsync(card.Id,
            new CreateSalesReturnRequest { Reason = "Devolución", RefundMethod = "CreditToReceivable", Lines = [line] }, TestHarness.Ct));
        Assert.Equal("returns.refund_required", toReceivable.ErrorCode);
        var reversal = await _stack.Returns.CreateAsync(card.Id,
            new CreateSalesReturnRequest { Reason = "Devolución", RefundMethod = "CardReversal", RefundReference = "REV-1", Lines = [line] }, TestHarness.Ct);
        Assert.Equal(PaymentInstrument.CreditCard, (await _harness.Db.SalesPayments.AsNoTracking().SingleAsync(item => item.IsRefund, TestHarness.Ct)).Instrument);
        Assert.Equal(116m, reversal.RefundAmount);

        _pac.Fail = true;
        var pending = await SellAsync(cement, 1m, new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 200m });
        var blocked = await Assert.ThrowsAsync<BusinessRuleException>(() => _stack.Returns.CreateAsync(pending.Id,
            new CreateSalesReturnRequest { Reason = "Devolución", RefundMethod = "Cash", ReturnAll = true }, TestHarness.Ct));
        Assert.Equal("returns.invoice_not_stamped", blocked.ErrorCode);
    }

    // ---- Conciliación bancaria y cierre de periodo

    [Fact]
    public async Task Bank_statement_auto_matches_by_amount_and_reference_and_the_period_closes_only_when_reconciled()
    {
        var cement = await MaterialAsync(50m);
        await SellAsync(cement, 1m, new SalesPaymentRequest { Method = SalesPaymentMethod.Card, Instrument = PaymentInstrument.CreditCard, Reference = "883421" });
        await SellAsync(cement, 2m, new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, Instrument = PaymentInstrument.BankTransfer, Reference = "SPEI-77" });
        await SellAsync(cement, 1m, new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 200m });

        // Los cobros se mueven a octubre para poder cerrar ese mes.
        foreach (var payment in _harness.Db.SalesPayments) payment.ReceivedAtUtc = new DateTime(2026, 10, 15, 18, 0, 0, DateTimeKind.Utc);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var import = await _stack.Bank.ImportAsync(new ImportBankStatementRequest
        {
            BankAccount = "BBVA 0123",
            Lines =
            [
                new BankStatementLineRequest { Date = "2026-10-16", Description = "DEP TERMINAL AUT 883421", Reference = "883421", Amount = 116m },
                new BankStatementLineRequest { Date = "16/10/2026", Description = "SPEI RECIBIDO", Reference = "SPEI-77", Amount = 230m },
                new BankStatementLineRequest { Date = "2026-10-17", Description = "COMISION", Amount = 0m },
            ],
        }, TestHarness.Ct);
        Assert.Equal((2, 0, 1, 1), (import.Imported, import.Duplicates, import.Skipped, import.AutoMatched));

        var repeated = await _stack.Bank.ImportAsync(new ImportBankStatementRequest
        {
            BankAccount = "BBVA 0123",
            Lines = [new BankStatementLineRequest { Date = "2026-10-16", Description = "DEP TERMINAL AUT 883421", Reference = "883421", Amount = 116m }],
        }, TestHarness.Ct);
        Assert.Equal((0, 1), (repeated.Imported, repeated.Duplicates));

        var october = await _stack.Bank.GetAsync(new DateTime(2026, 10, 1), new DateTime(2026, 10, 31), null, TestHarness.Ct);
        Assert.Equal((2, 1, 1, 1), (october.Summary.ElectronicPayments, october.Summary.Reconciled, october.Summary.Pending, october.Summary.UnmatchedBankLines));

        var close = new ClosePeriodRequest { Year = 2026, Month = 10 };
        var unreconciled = await Assert.ThrowsAsync<BusinessRuleException>(() => _stack.Bank.ClosePeriodAsync(close, TestHarness.Ct));
        Assert.Equal("period.unreconciled", unreconciled.ErrorCode);

        var spei = october.BankLines.Single(item => item.Status == "Unmatched");
        var transfer = october.Payments.Single(item => item.Instrument == "BankTransfer");
        await Assert.ThrowsAsync<BadRequestException>(() => _stack.Bank.MatchAsync(spei.Id, new MatchBankLineRequest { SalesPaymentIds = [transfer.SalesPaymentId] }, TestHarness.Ct));
        var matched = await _stack.Bank.MatchAsync(spei.Id, new MatchBankLineRequest { SalesPaymentIds = [transfer.SalesPaymentId], Notes = "Comisión SPEI $2" }, TestHarness.Ct);
        Assert.Equal(("Matched", -2m), (matched.Status, matched.Difference));

        var closed = await _stack.Bank.ClosePeriodAsync(close, TestHarness.Ct);
        Assert.Equal((2, 348m, -2m), (closed.ReconciledPayments, closed.ReconciledAmount, closed.BankDifferences));
        await Assert.ThrowsAsync<ConflictException>(() => _stack.Bank.UnmatchAsync(spei.Id, TestHarness.Ct));
        var current = await Assert.ThrowsAsync<BusinessRuleException>(() => _stack.Bank.ClosePeriodAsync(new ClosePeriodRequest { Year = 2026, Month = 11 }, TestHarness.Ct));
        Assert.Equal("period.not_finished", current.ErrorCode);
    }

    // La autorización para consultar el buró ya no aplica: ver CreditHistoryTests (historial entregado por el cliente).

    // ---- Sucursales y contexto

    [Fact]
    public async Task Branches_are_created_with_their_own_series_and_main_warehouse_and_invoice_with_it()
    {
        var cement = await MaterialAsync(10m); // el almacén 1 del arnés existe antes de crear la sucursal
        _harness.ActAs(AppRoles.IT, "it-1");
        var branches = new BranchService(_harness.Db, new UserScope(_harness.Db, _harness.User), _harness.Clock, _harness.User, NullLogger<BranchService>.Instance);
        var request = new SaveBranchRequest
        {
            Code = "pte", Name = "Sucursal Poniente", Address = "Calle 50 #100, Caucel", Latitude = 21.0m, Longitude = -89.7m, InvoiceSerie = "pte", CreateMainWarehouse = true,
        };
        var created = await branches.CreateAsync(request, TestHarness.Ct);
        Assert.Equal(("PTE", "PTE", "Almacén Sucursal Poniente"), (created.Code, created.InvoiceSerie, created.MainWarehouseName));
        Assert.True(await _harness.Db.Warehouses.AnyAsync(item => item.Code == "PTE-ALM" && item.Type == WarehouseTypes.Warehouse, TestHarness.Ct));

        var duplicate = await Assert.ThrowsAsync<ConflictException>(() => branches.CreateAsync(new SaveBranchRequest
        {
            Code = "OTRA", Name = "Otra sucursal", Address = "Calle 1 #1", Latitude = 21m, Longitude = -89m, InvoiceSerie = "PTE",
        }, TestHarness.Ct));
        Assert.Equal("branch.duplicate_serie", duplicate.ErrorCode);

        // Las ventas de la sucursal salen con su serie.
        _harness.ActAs(AppRoles.Sales, "seller-1");
        _harness.Db.WarehouseStocks.Add(new WarehouseStock { WarehouseId = created.Id, MaterialId = cement.Id, QuantityOnHand = 5m, AverageUnitCost = 100m, RowVersion = TestHarness.NewVersion() });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        var sale = await _stack.Sales.CreateAsync(new CreateSalesOrderRequest
        {
            Customer = "Mostrador", CustomerPhone = "9991234567", Weight = 10m, DeliveryAddress = "Calle 50", Sector = "Caucel", WarehouseId = created.Id,
            Payment = new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 200m },
            Lines = [new SalesOrderLineRequest { MaterialId = cement.Id, Quantity = 1m, UnitPrice = 100m }],
        }, TestHarness.Ct);
        Assert.Equal("PTE", sale.Fiscal!.InvoiceSerie);

        _harness.Db.AuthUsers.Add(new AuthUser { Id = "cajero-pte", Username = "cajero.pte", Role = AppRoles.Sales, WarehouseId = created.Id, IsActive = true });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.ActAs(AppRoles.Direction, "owner-1");
        var deactivate = await Assert.ThrowsAsync<BusinessRuleException>(() => branches.UpdateAsync(created.Id, new SaveBranchRequest
        {
            Code = "PTE", Name = "Sucursal Poniente", Address = "Calle 50 #100, Caucel", Latitude = 21.0m, Longitude = -89.7m, InvoiceSerie = "PTE", IsActive = false,
        }, TestHarness.Ct));
        Assert.Equal("branch.has_users", deactivate.ErrorCode);
        Assert.Equal(1, (await branches.GetAsync(created.Id, TestHarness.Ct)).AssignedUsers);
    }

    [Fact]
    public async Task Global_roles_operate_inside_the_branch_selected_as_context()
    {
        await _harness.AddStockAsync(1m);
        _harness.ActAs(AppRoles.Direction, "owner-1");
        var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };

        Assert.True((await new UserScope(_harness.Db, _harness.User, http).GetAsync(TestHarness.Ct)).IsGlobal);

        http.HttpContext.Request.Headers[UserScope.ContextHeader] = "1";
        var scoped = await new UserScope(_harness.Db, _harness.User, http).GetAsync(TestHarness.Ct);
        Assert.Equal((false, 1), (scoped.IsGlobal, scoped.WarehouseId));
        await Assert.ThrowsAsync<ForbiddenException>(() => new UserScope(_harness.Db, _harness.User, http).ResolveWarehouseAsync(2, TestHarness.Ct));

        http.HttpContext.Request.Headers[UserScope.ContextHeader] = "999";
        await Assert.ThrowsAsync<BadRequestException>(() => new UserScope(_harness.Db, _harness.User, http).GetAsync(TestHarness.Ct));

        // Un rol de sucursal no puede «brincar» a otra con el encabezado.
        _harness.ActAs(AppRoles.Sales, "seller-1");
        http.HttpContext.Request.Headers[UserScope.ContextHeader] = "1";
        Assert.False((await new UserScope(_harness.Db, _harness.User, http).GetAsync(TestHarness.Ct)).IsGlobal);
    }

    // ---- Recuperación de contraseña sin SMTP

    [Fact]
    public async Task Without_smtp_the_reset_email_is_written_to_the_pickup_folder()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"digipac-mail-{Guid.NewGuid():N}");
        try
        {
            // From vacío como en appsettings.json: antes rompía el envío (ArgumentException «from»).
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Email:Smtp:PickupDirectory"] = folder, ["Email:Smtp:From"] = "", ["Email:Smtp:User"] = "",
            }).Build();
            var sender = new SmtpPasswordResetSender(configuration, _harness.Clock, new TestHostEnvironment(), NullLogger<SmtpPasswordResetSender>.Instance);
            var user = new AuthUser { Id = "u1", Username = "vendedor", Email = "Vendedor@Digipac.com" };
            Assert.True(sender.CanDeliver(user));
            Assert.Contains("carpeta de recogida", sender.DeliveryMode);

            await sender.SendAsync(user, "https://digipac.local/reset-password#token=abc123", TestHarness.NowUtc.AddMinutes(30), TestHarness.Ct);
            var mail = File.ReadAllText(Assert.Single(Directory.GetFiles(folder, "*.eml")));
            Assert.Contains("Vendedor@Digipac.com", mail);
            Assert.Contains("Subject:", mail);

            var none = new SmtpPasswordResetSender(new ConfigurationBuilder().Build(), _harness.Clock, new TestHostEnvironment("Production"), NullLogger<SmtpPasswordResetSender>.Instance);
            Assert.False(none.CanDeliver(user));
            Assert.Contains("ticket a IT", none.DeliveryMode);
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
    }

    private sealed class TestHostEnvironment(string name = "Development") : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Digipac";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
