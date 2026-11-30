using System.Globalization;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Accounting;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests;

/// <summary>Tesorería y gastos · Etapa 3 (018): cuentas, libro inmutable, traspasos, caja chica, gastos con aprobación por monto y conciliación de cargos.</summary>
public sealed class TreasuryTests : IDisposable
{
    private const string CompanyRfc = "EKU9003173C9";
    private readonly TestHarness _harness = new(AppRoles.Accounting, "conta-1");
    private readonly TreasuryService _treasury;
    private readonly ExpenseService _expenses;
    private readonly PayablesService _payables;
    private readonly BankReconciliationService _bank;
    private readonly MemoryExpenseFiles _files = new();

    public TreasuryTests()
    {
        var posting = new AccountingPostingService(_harness.Db, _harness.Clock);
        var company = new CompanyFiscalProfile("EMPRESA DE PRUEBAS", CompanyRfc, "601", "97000", "A", "P");
        _treasury = new TreasuryService(_harness.Db, _harness.User, _harness.Clock, posting);
        _expenses = new ExpenseService(_harness.Db, _harness.User, _harness.Clock, posting, _treasury, company, new ConfigurationBuilder().Build(), _files);
        _payables = new PayablesService(_harness.Db, _harness.User, _harness.Clock, posting, company, new ConfigurationBuilder().Build(), _treasury);
        _bank = new BankReconciliationService(_harness.Db, _harness.Clock, _harness.User, NullLogger<BankReconciliationService>.Instance);

        // InMemory no aplica HasData: se siembra el mismo catálogo de la migración 018 (copias, no las instancias estáticas).
        _harness.Db.ExpenseCategories.AddRange(ExpenseCategorySeed.All.Select(item => new ExpenseCategory
        {
            Id = item.Id, Code = item.Code, Name = item.Name, LedgerAccountCode = item.LedgerAccountCode, LedgerAccountName = item.LedgerAccountName,
            IsDeductible = item.IsDeductible, IsActive = item.IsActive,
        }));
        _harness.Db.SaveChanges();
        _harness.Db.ChangeTracker.Clear();
    }

    public void Dispose() => _harness.Dispose();

    // ------------------------------------------------------------------ Cuentas y libro

    [Fact]
    public async Task Accounts_validate_kind_and_clabe_and_start_with_an_opening_balance_without_entry()
    {
        await _harness.EnsureWarehouseAsync();
        var noWarehouse = await Assert.ThrowsAsync<BadRequestException>(() => _treasury.CreateAccountAsync(
            new UpsertTreasuryAccountRequest { Code = "CCH-X", Name = "Caja sin sucursal", Kind = TreasuryAccountKind.PettyCash }, TestHarness.Ct));
        Assert.Equal("treasury.warehouse_required", noWarehouse.ErrorCode);
        var badClabe = await Assert.ThrowsAsync<BadRequestException>(() => _treasury.CreateAccountAsync(
            new UpsertTreasuryAccountRequest { Code = "BAN-X", Name = "Banco malo", BankAccount = "032180000118359710" }, TestHarness.Ct));
        Assert.Equal("treasury.invalid_clabe", badClabe.ErrorCode);

        var bank = await BankAsync(50_000m);
        Assert.Equal(50_000m, bank.Balance);
        Assert.Equal("102.01", bank.LedgerAccountCode);
        Assert.Equal("**************9719", bank.MaskedBankAccount);
        var usd = await _treasury.CreateAccountAsync(new UpsertTreasuryAccountRequest { Code = "BAN-USD", Name = "Banco dólares", Currency = "USD" }, TestHarness.Ct);
        Assert.Equal("102.02", usd.LedgerAccountCode);

        var ledger = await _treasury.LedgerAsync(bank.Id, null, null, TestHarness.Ct);
        var opening = Assert.Single(ledger.Movements);
        Assert.Equal("OpeningBalance", opening.Kind);
        Assert.Null(opening.AccountingEntryFolio);
        Assert.Equal(50_000m, ledger.ClosingBalance);
        Assert.Empty(await _harness.Db.AccountingEntries.ToListAsync(TestHarness.Ct));

        var change = await Assert.ThrowsAsync<BusinessRuleException>(() => _treasury.UpdateAccountAsync(bank.Id,
            new UpsertTreasuryAccountRequest { Code = "BAN-1", Name = "Banco", Currency = "USD" }, TestHarness.Ct));
        Assert.Equal("treasury.immutable_fields", change.ErrorCode);
        var notZero = await Assert.ThrowsAsync<BusinessRuleException>(() => _treasury.SetActiveAsync(bank.Id, false, TestHarness.Ct));
        Assert.Equal("treasury.balance_not_zero", notZero.ErrorCode);
    }

    [Fact]
    public async Task Replenishing_petty_cash_is_a_two_leg_transfer_with_its_entry_and_cash_never_goes_negative()
    {
        var bank = await BankAsync(20_000m);
        var petty = await PettyCashAsync(fund: 3_000m);
        Assert.Equal(3_000m, petty.SuggestedReplenishment);

        var transfer = await _treasury.TransferAsync(new TreasuryTransferRequest { FromAccountId = bank.Id, ToAccountId = petty.Id, Amount = 3_000m, Reference = "CH-100" }, TestHarness.Ct);
        Assert.Equal("TransferOut", transfer.Out.Kind);
        Assert.Equal("Replenishment", transfer.In.Kind);
        Assert.Equal(transfer.Out.TransferGroup, transfer.In.TransferGroup);
        Assert.Equal(17_000m, transfer.Out.BalanceAfter);
        Assert.Equal(3_000m, transfer.In.BalanceAfter);
        Assert.NotNull(transfer.Out.AccountingEntryFolio);
        Assert.Equal(transfer.Out.AccountingEntryFolio, transfer.In.AccountingEntryFolio);
        var lines = await EntryLinesAsync(AccountingSources.Treasury, transfer.Out.Id);
        Assert.Equal(3_000m, Debit(lines, "101.01"));
        Assert.Equal(3_000m, Credit(lines, "102.01"));
        Assert.Equal(0m, (await _treasury.GetAccountAsync(petty.Id, TestHarness.Ct)).SuggestedReplenishment);

        var overdraw = await Assert.ThrowsAsync<BusinessRuleException>(() => _treasury.ManualAsync(petty.Id, new ManualTreasuryMovementRequest
        {
            Kind = TreasuryMovementKind.Withdrawal, Amount = 3_500m, Description = "Retiro mayor al saldo", CounterpartAccountCode = "601.84",
            CounterpartAccountName = "Otros gastos generales",
        }, TestHarness.Ct));
        Assert.Equal("treasury.insufficient_funds", overdraw.ErrorCode);

        // Revertir el traspaso devuelve el saldo a las dos cuentas y revierte su póliza.
        var reversed = await _treasury.ReverseAsync(transfer.In.Id, new ReverseTreasuryMovementRequest { Reason = "Cheque capturado por error" }, TestHarness.Ct);
        Assert.Equal(2, reversed.Count);
        Assert.Equal(20_000m, (await _treasury.GetAccountAsync(bank.Id, TestHarness.Ct)).Balance);
        Assert.Equal(0m, (await _treasury.GetAccountAsync(petty.Id, TestHarness.Ct)).Balance);
        Assert.Equal(0m, Net(await AllLinesAsync(), "101.01"));
        var twice = await Assert.ThrowsAsync<ConflictException>(() => _treasury.ReverseAsync(transfer.Out.Id,
            new ReverseTreasuryMovementRequest { Reason = "Otra vez por error" }, TestHarness.Ct));
        Assert.Equal("treasury.already_reversed", twice.ErrorCode);
    }

    [Fact]
    public async Task Manual_withdrawal_posts_against_its_counterpart_and_usd_requires_a_rate()
    {
        var bank = await BankAsync(10_000m);
        var fee = await _treasury.ManualAsync(bank.Id, new ManualTreasuryMovementRequest
        {
            Kind = TreasuryMovementKind.Withdrawal, Amount = 116m, Reference = "COM-NOV", Description = "Comisión por manejo de cuenta",
            CounterpartAccountCode = "701.10", CounterpartAccountName = "Comisiones bancarias",
        }, TestHarness.Ct);
        Assert.Equal(-116m, fee.Amount);
        Assert.Equal(9_884m, fee.BalanceAfter);
        var lines = await EntryLinesAsync(AccountingSources.Treasury, fee.Id);
        Assert.Equal(116m, Debit(lines, "701.10"));
        Assert.Equal(116m, Credit(lines, "102.01"));

        var usd = await _treasury.CreateAccountAsync(new UpsertTreasuryAccountRequest { Code = "BAN-USD", Name = "Banco dólares", Currency = "USD" }, TestHarness.Ct);
        var noRate = await Assert.ThrowsAsync<BadRequestException>(() => _treasury.ManualAsync(usd.Id, new ManualTreasuryMovementRequest
        {
            Kind = TreasuryMovementKind.Deposit, Amount = 100m, Description = "Depósito en dólares", CounterpartAccountCode = "702.02",
            CounterpartAccountName = "Intereses a favor",
        }, TestHarness.Ct));
        Assert.Equal("treasury.exchange_rate_required", noRate.ErrorCode);
        var deposit = await _treasury.ManualAsync(usd.Id, new ManualTreasuryMovementRequest
        {
            Kind = TreasuryMovementKind.Deposit, Amount = 100m, ExchangeRate = 18.5m, Description = "Intereses en dólares", CounterpartAccountCode = "702.02",
            CounterpartAccountName = "Intereses a favor",
        }, TestHarness.Ct);
        Assert.Equal(1_850m, Debit(await EntryLinesAsync(AccountingSources.Treasury, deposit.Id), "102.02"));
    }

    // ------------------------------------------------------------------ Gastos

    [Fact]
    public async Task Ticket_expense_needs_a_voucher_is_approved_by_a_supervisor_and_paid_from_petty_cash_without_creditable_vat()
    {
        var bank = await BankAsync(10_000m);
        var petty = await PettyCashAsync(fund: 2_000m);
        await _treasury.TransferAsync(new TreasuryTransferRequest { FromAccountId = bank.Id, ToAccountId = petty.Id, Amount = 2_000m }, TestHarness.Ct);

        var expense = await _expenses.CreateAsync(new UpsertExpenseRequest
        {
            WarehouseId = 1, CategoryId = 2, Description = "Gasolina camioneta de reparto", PayeeName = "Gasolinera Centro", Subtotal = 862.07m, TaxAmount = 137.93m,
        }, TestHarness.Ct);
        Assert.Equal("Draft", expense.Status);
        Assert.Equal(1_000m, expense.Total);
        Assert.False(expense.IsDeductible);
        Assert.Contains("GTO-", expense.Folio, StringComparison.Ordinal);

        var noVoucher = await Assert.ThrowsAsync<BusinessRuleException>(() => _expenses.SubmitAsync(expense.Id, TestHarness.Ct));
        Assert.Equal("expenses.voucher_required", noVoucher.ErrorCode);
        var notImage = await Assert.ThrowsAsync<BadRequestException>(() => _expenses.AttachAsync(expense.Id, new MemoryStream("hola"u8.ToArray()), "x.txt", TestHarness.Ct));
        Assert.Equal("expenses.invalid_file", notImage.ErrorCode);
        expense = await _expenses.AttachAsync(expense.Id, new MemoryStream(Png(1)), "ticket.png", TestHarness.Ct);
        Assert.Equal("Ticket", expense.VoucherKind);
        Assert.True(expense.HasAttachment);

        expense = await _expenses.SubmitAsync(expense.Id, TestHarness.Ct);
        Assert.Equal("Manager", expense.RequiredApproval);
        Assert.DoesNotContain(ExpenseActions.Approve, expense.AvailableActions);
        var self = await Assert.ThrowsAsync<ForbiddenException>(() => _expenses.ApproveAsync(expense.Id, new ExpenseDecisionRequest(), TestHarness.Ct));
        Assert.Equal("expenses.self_approval", self.ErrorCode);

        _harness.ActAs(AppRoles.Sales, "vendedor-1");
        var stranger = await Assert.ThrowsAsync<ForbiddenException>(() => _expenses.ApproveAsync(expense.Id, new ExpenseDecisionRequest(), TestHarness.Ct));
        Assert.Equal("expenses.not_approver", stranger.ErrorCode);
        _harness.ActAs(AppRoles.Supervisor, "super-1");
        Assert.Single(await _expenses.PendingApprovalAsync(TestHarness.Ct));
        expense = await _expenses.ApproveAsync(expense.Id, new ExpenseDecisionRequest { Notes = "Ruta norte" }, TestHarness.Ct);
        Assert.Equal("Approved", expense.Status);

        _harness.ActAs(AppRoles.Accounting, "conta-1");
        expense = await _expenses.PayAsync(expense.Id, new PayExpenseRequest { TreasuryAccountId = petty.Id }, TestHarness.Ct);
        Assert.Equal("Paid", expense.Status);
        Assert.NotNull(expense.TreasuryMovementFolio);
        Assert.Equal(1_000m, (await _treasury.GetAccountAsync(petty.Id, TestHarness.Ct)).SuggestedReplenishment);
        var lines = await EntryLinesAsync(AccountingSources.Expense, expense.Id);
        Assert.Equal(1_000m, Debit(lines, "601.84")); // sin CFDI el IVA no se acredita: se suma al gasto
        Assert.Equal(0m, Debit(lines, "118.01"));
        Assert.Equal(1_000m, Credit(lines, "101.01"));

        // La misma foto no puede respaldar otro gasto.
        var other = await _expenses.CreateAsync(new UpsertExpenseRequest
        {
            WarehouseId = 1, CategoryId = 1, Description = "Papelería varia", PayeeName = "Papelería Sol", Subtotal = 100m,
        }, TestHarness.Ct);
        var duplicate = await Assert.ThrowsAsync<ConflictException>(() => _expenses.AttachAsync(other.Id, new MemoryStream(Png(1)), "ticket.png", TestHarness.Ct));
        Assert.Equal("expenses.duplicate_attachment", duplicate.ErrorCode);
    }

    [Fact]
    public async Task Expense_above_threshold_needs_direction_and_cfdi_makes_vat_creditable_and_cancel_reverses_payment()
    {
        var bank = await BankAsync(50_000m);
        var expense = await _expenses.CreateAsync(new UpsertExpenseRequest
        {
            WarehouseId = 1, CategoryId = 3, Description = "Mantenimiento del montacargas", Xml = Cfdi("MAN010101AB1", 10_000m, 1_600m),
        }, TestHarness.Ct);
        Assert.Equal("Cfdi", expense.VoucherKind);
        Assert.True(expense.IsDeductible);
        Assert.Equal("MAN010101AB1", expense.PayeeRfc);
        Assert.Equal(11_600m, expense.TotalMxn);

        var reused = await Assert.ThrowsAsync<ConflictException>(() => _expenses.CreateAsync(new UpsertExpenseRequest
        {
            WarehouseId = 1, CategoryId = 3, Description = "Mismo CFDI otra vez", Xml = Cfdi("MAN010101AB1", 10_000m, 1_600m, uuid: expense.Uuid),
        }, TestHarness.Ct));
        Assert.Equal("expenses.duplicate_uuid", reused.ErrorCode);
        var otherCompany = await Assert.ThrowsAsync<BusinessRuleException>(() => _expenses.CreateAsync(new UpsertExpenseRequest
        {
            WarehouseId = 1, CategoryId = 3, Description = "CFDI de otra empresa", Xml = Cfdi("MAN010101AB1", 100m, 16m, receiver: "XAXX010101000"),
        }, TestHarness.Ct));
        Assert.Equal("expenses.xml_receiver_mismatch", otherCompany.ErrorCode);

        expense = await _expenses.SubmitAsync(expense.Id, TestHarness.Ct);
        Assert.Equal("Direction", expense.RequiredApproval);
        _harness.ActAs(AppRoles.Supervisor, "super-1");
        var supervisor = await Assert.ThrowsAsync<ForbiddenException>(() => _expenses.ApproveAsync(expense.Id, new ExpenseDecisionRequest(), TestHarness.Ct));
        Assert.Equal("expenses.direction_required", supervisor.ErrorCode);
        Assert.Empty(await _expenses.PendingApprovalAsync(TestHarness.Ct));
        _harness.ActAs(AppRoles.Direction, "direccion-1");
        await _expenses.ApproveAsync(expense.Id, new ExpenseDecisionRequest { Notes = "Autorizado" }, TestHarness.Ct);

        _harness.ActAs(AppRoles.Accounting, "conta-1");
        expense = await _expenses.PayAsync(expense.Id, new PayExpenseRequest { TreasuryAccountId = bank.Id, PaymentReference = "SPEI-MANT" }, TestHarness.Ct);
        var lines = await EntryLinesAsync(AccountingSources.Expense, expense.Id);
        Assert.Equal(10_000m, Debit(lines, "601.84"));
        Assert.Equal(1_600m, Debit(lines, "118.01"));
        Assert.Equal(11_600m, Credit(lines, "102.01"));
        Assert.Equal(38_400m, (await _treasury.GetAccountAsync(bank.Id, TestHarness.Ct)).Balance);

        // Un gasto pagado solo se cancela con su salida y su póliza revertidas.
        var outflowId = (await _harness.Db.TreasuryMovements.SingleAsync(item => item.Kind == TreasuryMovementKind.Expense, TestHarness.Ct)).Id;
        var reversal = await Assert.ThrowsAsync<BusinessRuleException>(() => _treasury.ReverseAsync(outflowId,
            new ReverseTreasuryMovementRequest { Reason = "Intento directo de reversa" }, TestHarness.Ct));
        Assert.Equal("treasury.not_reversible", reversal.ErrorCode);
        expense = await _expenses.CancelAsync(expense.Id, new CancelPayablesDocumentRequest { Reason = "Factura duplicada del taller" }, TestHarness.Ct);
        Assert.Equal("Cancelled", expense.Status);
        Assert.Equal(50_000m, (await _treasury.GetAccountAsync(bank.Id, TestHarness.Ct)).Balance);
        var all = await AllLinesAsync();
        Assert.Equal(0m, Net(all, "601.84"));
        Assert.Equal(0m, Net(all, "118.01"));
        Assert.Equal(0m, Net(all, "102.01"));
    }

    [Fact]
    public async Task Department_manager_of_any_role_approves_expenses_of_their_department_up_to_the_threshold()
    {
        await _harness.EnsureWarehouseAsync();
        var department = new Department { Code = "ALM", Name = "Almacén", WarehouseId = 1, ManagerUserId = "gerente-1", IsActive = true,
            CreatedAtUtc = TestHarness.NowUtc, UpdatedAtUtc = TestHarness.NowUtc };
        _harness.Db.Add(department);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var expense = await _expenses.CreateAsync(new UpsertExpenseRequest
        {
            WarehouseId = 1, DepartmentId = department.Id, CategoryId = 1, Description = "Etiquetas para anaqueles", PayeeName = "Papelería Sol", Subtotal = 400m,
        }, TestHarness.Ct);
        await _expenses.AttachAsync(expense.Id, new MemoryStream(Png(2)), "nota.png", TestHarness.Ct);
        await _expenses.SubmitAsync(expense.Id, TestHarness.Ct);

        _harness.ActAs(AppRoles.Inventory, "gerente-1");
        var pending = Assert.Single(await _expenses.PendingApprovalAsync(TestHarness.Ct));
        Assert.Contains(ExpenseActions.Approve, pending.AvailableActions);
        var rejected = await Assert.ThrowsAsync<BadRequestException>(() => _expenses.RejectAsync(expense.Id, new ExpenseDecisionRequest { Notes = "no" }, TestHarness.Ct));
        Assert.Equal("expenses.rejection_notes_required", rejected.ErrorCode);
        var done = await _expenses.RejectAsync(expense.Id, new ExpenseDecisionRequest { Notes = "Se compran por almacén general" }, TestHarness.Ct);
        Assert.Equal("Rejected", done.Status);
        Assert.Equal("gerente-1", done.ReviewedByUserId);
    }

    // ------------------------------------------------------------------ Pagos a proveedor y conciliación de cargos

    [Fact]
    public async Task Supplier_payment_from_a_bank_account_records_the_outflow_reconciles_against_the_statement_and_cancel_reverses_it()
    {
        var bank = await BankAsync(20_000m);
        var petty = await PettyCashAsync(fund: 1_000m);
        var invoice = await OpenInvoiceAsync(1_000m, 160m);

        var wrongKind = await Assert.ThrowsAsync<BusinessRuleException>(() => _payables.CreatePaymentAsync(new CreateSupplierPaymentRequest
        {
            SupplierId = invoice.SupplierId, Method = SupplierPaymentMethod.Transfer, Reference = "SPEI-1", TreasuryAccountId = petty.Id,
            Applications = [new SupplierPaymentApplicationRequest { InvoiceId = invoice.Id, Amount = 1_160m }],
        }, TestHarness.Ct));
        Assert.Equal("payables.treasury_account_kind", wrongKind.ErrorCode);

        var payment = await _payables.CreatePaymentAsync(new CreateSupplierPaymentRequest
        {
            SupplierId = invoice.SupplierId, Method = SupplierPaymentMethod.Transfer, Reference = "SPEI778899", TreasuryAccountId = bank.Id,
            Applications = [new SupplierPaymentApplicationRequest { InvoiceId = invoice.Id, Amount = 1_160m }],
        }, TestHarness.Ct);
        Assert.Equal(bank.Id, payment.TreasuryAccountId);
        Assert.Equal(18_840m, (await _treasury.GetAccountAsync(bank.Id, TestHarness.Ct)).Balance);
        Assert.Equal(1_160m, Credit(await EntryLinesAsync(AccountingSources.SupplierPayment, payment.Id), "102.01"));

        // El cargo del estado de cuenta se concilia solo contra la salida de tesorería (mismo importe, referencia y cuenta).
        var import = await _bank.ImportAsync(new ImportBankStatementRequest
        {
            BankAccount = "BBVA 9719", Lines = [new BankStatementLineRequest { Date = "2026-11-09", Description = "SPEI ENVIADO PROVEEDOR", Reference = "SPEI778899", Amount = -1_160m }],
        }, TestHarness.Ct);
        Assert.Equal(1, import.AutoMatched);
        var report = await _bank.GetAsync(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30), null, TestHarness.Ct);
        var line = Assert.Single(report.BankLines);
        Assert.Equal("Matched", line.Status);
        var outflow = Assert.Single(report.TreasuryMovements!, item => item.Kind == "SupplierPayment");
        Assert.Equal(line.Id, outflow.BankStatementLineId);
        Assert.Equal(new[] { outflow.Id }, line.TreasuryMovementIds);

        // Conciliado no se cancela; se desconcilia primero.
        var reconciled = await Assert.ThrowsAsync<ConflictException>(() => _payables.CancelPaymentAsync(payment.Id,
            new CancelPayablesDocumentRequest { Reason = "Transferencia rechazada por el banco" }, TestHarness.Ct));
        Assert.Equal("treasury.movement_reconciled", reconciled.ErrorCode);
        _harness.Db.ChangeTracker.Clear();
        await _bank.UnmatchAsync(line.Id, TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();
        await _payables.CancelPaymentAsync(payment.Id, new CancelPayablesDocumentRequest { Reason = "Transferencia rechazada por el banco" }, TestHarness.Ct);
        Assert.Equal(20_000m, (await _treasury.GetAccountAsync(bank.Id, TestHarness.Ct)).Balance);

        // Conciliación manual de un cargo contra varios movimientos, con la comisión como diferencia explicada.
        var fee = await _treasury.ManualAsync(bank.Id, new ManualTreasuryMovementRequest
        {
            Kind = TreasuryMovementKind.Withdrawal, Amount = 50m, Description = "Comisión SPEI", CounterpartAccountCode = "701.10", CounterpartAccountName = "Comisiones bancarias",
        }, TestHarness.Ct);
        await _bank.ImportAsync(new ImportBankStatementRequest
        {
            BankAccount = "BBVA 9719", Lines = [new BankStatementLineRequest { Date = "2026-11-08", Description = "CARGOS DEL DIA", Amount = -58m }],
        }, TestHarness.Ct);
        var charge = (await _bank.GetAsync(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30), null, TestHarness.Ct)).BankLines.Single(item => item.Amount == -58m);
        var noNotes = await Assert.ThrowsAsync<BadRequestException>(() => _bank.MatchTreasuryAsync(charge.Id, new MatchTreasuryMovementsRequest { MovementIds = [fee.Id] }, TestHarness.Ct));
        Assert.Equal("bank.difference_notes_required", noNotes.ErrorCode);
        var matched = await _bank.MatchTreasuryAsync(charge.Id, new MatchTreasuryMovementsRequest { MovementIds = [fee.Id], Notes = "IVA de la comisión" }, TestHarness.Ct);
        Assert.Equal(-8m, matched.Difference);
    }

    // ------------------------------------------------------------------ Apoyo

    private async Task<TreasuryAccountResponse> BankAsync(decimal opening)
    {
        await _harness.EnsureWarehouseAsync();
        return await _treasury.CreateAccountAsync(new UpsertTreasuryAccountRequest
        {
            Code = $"BAN-{await _harness.Db.TreasuryAccounts.CountAsync(TestHarness.Ct) + 1}", Name = "BBVA cuenta operativa", BankName = "BBVA",
            BankAccount = "032180000118359719", OpeningBalance = opening, OpeningDate = new DateTime(2026, 11, 1),
        }, TestHarness.Ct);
    }

    private async Task<TreasuryAccountResponse> PettyCashAsync(decimal fund)
    {
        await _harness.EnsureWarehouseAsync();
        return await _treasury.CreateAccountAsync(new UpsertTreasuryAccountRequest
        {
            Code = "CCH-1", Name = "Caja chica matriz", Kind = TreasuryAccountKind.PettyCash, WarehouseId = 1, FundAmount = fund, CustodianUserId = "cajero-1",
        }, TestHarness.Ct);
    }

    /// <summary>Factura manual autorizada por Dirección (sin recepciones), lista para pagarse.</summary>
    private async Task<SupplierInvoiceResponse> OpenInvoiceAsync(decimal subtotal, decimal tax)
    {
        await _harness.EnsureWarehouseAsync();
        var supplier = new Supplier { SupplierCode = "PRV-T", LegalName = "Servicios del Golfo", TaxId = "SGO010101AA1", IsActive = true, Country = "MX", CreditDays = 15 };
        _harness.Db.Suppliers.Add(supplier);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        var invoice = await _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, WarehouseId = 1, SupplierFolio = "F-9", IssueDate = new DateTime(2026, 11, 5), Subtotal = subtotal, TaxAmount = tax,
            ManualJustification = "Servicio sin CFDI disponible todavía (prueba)",
        }, TestHarness.Ct);
        _harness.ActAs(AppRoles.Direction, "direccion-1");
        invoice = await _payables.AuthorizeInvoiceAsync(invoice.Id, new ReviewSupplierInvoiceRequest { Notes = "Autorizada para pruebas" }, TestHarness.Ct);
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        _harness.Db.ChangeTracker.Clear();
        return invoice;
    }

    private async Task<List<AccountingEntryLine>> EntryLinesAsync(string sourceType, int sourceId)
    {
        var id = sourceId.ToString();
        return await _harness.Db.AccountingEntries.AsNoTracking().Where(entry => entry.SourceType == sourceType && entry.SourceId == id)
            .SelectMany(entry => entry.Lines).ToListAsync(TestHarness.Ct);
    }

    private Task<List<AccountingEntryLine>> AllLinesAsync() =>
        _harness.Db.AccountingEntries.AsNoTracking().SelectMany(entry => entry.Lines).ToListAsync(TestHarness.Ct);

    private static decimal Debit(IEnumerable<AccountingEntryLine> lines, string account) => lines.Where(line => line.AccountCode == account).Sum(line => line.Debit);

    private static decimal Credit(IEnumerable<AccountingEntryLine> lines, string account) => lines.Where(line => line.AccountCode == account).Sum(line => line.Credit);

    private static decimal Net(IEnumerable<AccountingEntryLine> lines, string account) => Debit(lines, account) - Credit(lines, account);

    /// <summary>PNG mínimo (firma + un byte distinto para que cada «foto» tenga su propio SHA-256).</summary>
    private static byte[] Png(byte seed) => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, seed];

    private static string F(decimal value) => value.ToString("0.00####", CultureInfo.InvariantCulture);

    private static string Cfdi(string issuer, decimal subtotal, decimal tax, string receiver = CompanyRfc, string? uuid = null)
    {
        uuid ??= Guid.NewGuid().ToString().ToUpperInvariant();
        return $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <cfdi:Comprobante xmlns:cfdi="http://www.sat.gob.mx/cfd/4" xmlns:tfd="http://www.sat.gob.mx/TimbreFiscalDigital" Version="4.0" Serie="T" Folio="77" Fecha="2026-11-06T10:15:00" SubTotal="{F(subtotal)}" Moneda="MXN" Total="{F(subtotal + tax)}" TipoDeComprobante="I" MetodoPago="PUE" FormaPago="03" Exportacion="01" LugarExpedicion="97000">
              <cfdi:Emisor Rfc="{issuer}" Nombre="TALLER DE PRUEBAS" RegimenFiscal="601"/>
              <cfdi:Receptor Rfc="{receiver}" Nombre="EMPRESA DE PRUEBAS" DomicilioFiscalReceptor="97000" RegimenFiscalReceptor="601" UsoCFDI="G03"/>
              <cfdi:Conceptos><cfdi:Concepto ClaveProdServ="72101500" Cantidad="1" ClaveUnidad="E48" Descripcion="Servicio" ValorUnitario="{F(subtotal)}" Importe="{F(subtotal)}" ObjetoImp="02"/></cfdi:Conceptos>
              <cfdi:Impuestos TotalImpuestosTrasladados="{F(tax)}"><cfdi:Traslados><cfdi:Traslado Base="{F(subtotal)}" Impuesto="002" TipoFactor="Tasa" TasaOCuota="0.160000" Importe="{F(tax)}"/></cfdi:Traslados></cfdi:Impuestos>
              <cfdi:Complemento><tfd:TimbreFiscalDigital Version="1.1" UUID="{uuid}"/></cfdi:Complemento>
            </cfdi:Comprobante>
            """;
    }

    private sealed class MemoryExpenseFiles : IExpenseFileStore
    {
        private readonly Dictionary<string, byte[]> _files = [];

        public Task<StoredExpenseFile> SaveAsync(int expenseId, byte[] content, string extension, CancellationToken cancellationToken)
        {
            var path = $"expenses/{expenseId}/{Guid.NewGuid():N}{extension}";
            _files[path] = content;
            return Task.FromResult(new StoredExpenseFile(path, content.LongLength));
        }

        public Stream? Open(string relativePath) => _files.TryGetValue(relativePath, out var content) ? new MemoryStream(content) : null;

        public void TryDelete(string relativePath) => _files.Remove(relativePath);
    }
}
