using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Services.Accounting;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Digipac.Tests;

/// <summary>Compras · Etapa 1 (016): recepciones REC, rechazos, costo real, moneda, historial de costos y provisión.</summary>
public sealed class PurchaseReceiptTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.Purchasing, "buyer-1");
    private readonly PurchaseOrderService _purchases;

    public PurchaseReceiptTests() => _purchases = Build(_harness);

    public void Dispose() => _harness.Dispose();

    private static PurchaseOrderService Build(TestHarness harness, decimal? tolerance = null)
    {
        var settings = new Dictionary<string, string?>();
        if (tolerance is { } value) settings["Purchasing:CostVarianceTolerancePercent"] = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return new PurchaseOrderService(harness.Db, harness.User, harness.Posting, harness.Reservations,
            new AccountingPostingService(harness.Db, harness.Clock), new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
    }

    /// <summary>OC aprobada de 10 sacos a 100 (o en USD a 5.50 con TC estimado 18) para el almacén 1 (prefijo ALM).</summary>
    private async Task<(PurchaseOrderResponse Order, int MaterialId, int SupplierId)> ApprovedOrderAsync(
        string currency = Currencies.Mxn, decimal? exchangeRate = null, decimal quantity = 10m, decimal? unitCost = null, decimal onHand = 0m)
    {
        var stock = await _harness.AddStockAsync(onHand: onHand);
        var material = await _harness.Db.Materials.SingleAsync(item => item.Id == stock.MaterialId, TestHarness.Ct);
        material.IsPurchasable = true;
        var supplier = new Supplier { SupplierCode = $"PRV-{material.Id}", LegalName = "Cementos del Golfo", TaxId = $"CGO01010{material.Id:000}A", IsActive = true };
        _harness.Db.Suppliers.Add(supplier);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        var request = await _purchases.CreateRequestAsync(new CreatePurchaseRequestRequest
        {
            DestinationWarehouseId = 1,
            SupplierId = supplier.Id,
            Currency = currency,
            ExchangeRate = exchangeRate,
            Lines = [new PurchaseRequestLineRequest { MaterialId = material.Id, Quantity = quantity, UnitCost = unitCost }],
        }, TestHarness.Ct);
        await _purchases.ConvertToOrderAsync(request.Id, TestHarness.Ct);
        var approved = await _purchases.ApproveAsync(request.Id, TestHarness.Ct);
        return (approved, material.Id, supplier.Id);
    }

    [Fact]
    public async Task Receipt_creates_REC_document_kardex_link_average_cost_and_balanced_accrual()
    {
        var (order, materialId, _) = await ApprovedOrderAsync(onHand: 10m); // 10 sacos a promedio 100
        var lineId = order.Lines.Single().Id;

        var updated = await _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            SupplierDocument = "REM-4431",
            CostVarianceReason = "Aumento de lista del proveedor en noviembre",
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 10m, UnitCost = 120m }],
        }, TestHarness.Ct);

        Assert.Equal("Received", updated.Status);
        Assert.Equal(1, updated.ReceiptsCount);

        var receipt = (await _purchases.ListReceiptsAsync(order.Id, null, null, null, null, TestHarness.Ct)).Single();
        Assert.Equal($"ALM-REC-{receipt.Id:000000}", receipt.Folio);
        Assert.Equal("REM-4431", receipt.SupplierDocument);
        Assert.Equal(1200m, receipt.SubtotalMxn);
        Assert.Equal("Aumento de lista del proveedor en noviembre", receipt.CostVarianceReason);

        var line = receipt.Lines.Single();
        Assert.Equal(100m, line.OrderedUnitCost);
        Assert.Equal(120m, line.UnitCostMxn);
        Assert.Equal(20m, line.CostVariancePercent);
        Assert.Equal(100m, line.PreviousAverageCost);
        Assert.Equal(110m, line.NewAverageCost); // (10×100 + 10×120) / 20

        var movement = await _harness.Db.InventoryMovements.SingleAsync(item => item.Id == line.InventoryMovementId, TestHarness.Ct);
        Assert.Equal(InventoryMovementType.PurchaseReceipt, movement.MovementType);
        Assert.Equal(MovementReference.PurchaseOrderType, movement.ReferenceType); // el kárdex sigue apuntando a la OC
        Assert.Equal(120m, movement.UnitCost);
        Assert.Contains(receipt.Folio, movement.Notes);
        Assert.Equal(materialId, movement.MaterialId);

        var entry = await _harness.Db.AccountingEntries.Include(item => item.Lines)
            .SingleAsync(item => item.SourceType == AccountingSources.PurchaseReceipt, TestHarness.Ct);
        Assert.Equal(receipt.Id.ToString(), entry.SourceId);
        Assert.Equal(entry.Lines.Sum(item => item.Debit), entry.Lines.Sum(item => item.Credit));
        Assert.Equal(1200m, entry.Lines.Single(item => item.AccountCode == "115.01").Debit);
        Assert.Equal(1200m, entry.Lines.Single(item => item.AccountCode == "201.02").Credit);
        Assert.Equal(entry.Folio, receipt.AccountingEntryFolio);
    }

    [Fact]
    public async Task Rejected_quantity_needs_reason_stays_pending_and_does_not_touch_inventory()
    {
        var (order, materialId, _) = await ApprovedOrderAsync();
        var lineId = order.Lines.Single().Id;

        await Assert.ThrowsAsync<BadRequestException>(() => _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 6m, RejectedQuantity = 4m }],
        }, TestHarness.Ct));

        var updated = await _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 6m, RejectedQuantity = 4m, RejectionReason = "Sacos rotos" }],
        }, TestHarness.Ct);

        Assert.Equal("PartiallyReceived", updated.Status);
        Assert.Equal(4m, updated.Lines.Single().PendingQuantity);

        var line = (await _purchases.ListReceiptsAsync(order.Id, null, null, null, null, TestHarness.Ct)).Single().Lines.Single();
        Assert.Equal(10m, line.DeliveredQuantity);
        Assert.Equal(6m, line.AcceptedQuantity);
        Assert.Equal(4m, line.RejectedQuantity);
        Assert.Equal("Sacos rotos", line.RejectionReason);

        var stock = await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(item => item.MaterialId == materialId, TestHarness.Ct);
        Assert.Equal(6m, stock.QuantityOnHand);
    }

    [Fact]
    public async Task Fully_rejected_receipt_is_documented_without_accrual_and_order_stays_approved()
    {
        var (order, _, _) = await ApprovedOrderAsync();
        var lineId = order.Lines.Single().Id;

        var updated = await _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 0m, RejectedQuantity = 10m, RejectionReason = "Material equivocado" }],
        }, TestHarness.Ct);

        Assert.Equal("Approved", updated.Status);
        Assert.Equal(1, updated.ReceiptsCount);
        Assert.False(await _harness.Db.AccountingEntries.AnyAsync(item => item.SourceType == AccountingSources.PurchaseReceipt, TestHarness.Ct));
        Assert.Null((await _purchases.ListReceiptsAsync(order.Id, null, null, null, null, TestHarness.Ct)).Single().Lines.Single().InventoryMovementId);
    }

    [Fact]
    public async Task Cost_variance_beyond_tolerance_requires_reason_and_within_tolerance_does_not()
    {
        var purchases = Build(_harness, tolerance: 10m);
        var (order, _, _) = await ApprovedOrderAsync();
        var lineId = order.Lines.Single().Id;

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 5m, UnitCost = 115m }],
        }, TestHarness.Ct));
        Assert.Equal("purchase.cost_variance_reason_required", error.ErrorCode);

        var updated = await purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 5m, UnitCost = 108m }],
        }, TestHarness.Ct);

        Assert.Equal("PartiallyReceived", updated.Status);
        Assert.Null((await purchases.ListReceiptsAsync(order.Id, null, null, null, null, TestHarness.Ct)).Single().CostVarianceReason);
    }

    [Fact]
    public async Task Usd_order_requires_rate_and_receipt_posts_kardex_in_mxn()
    {
        await Assert.ThrowsAsync<BadRequestException>(() => ApprovedOrderAsync(Currencies.Usd, exchangeRate: null, unitCost: 5.5m));

        var (order, materialId, _) = await ApprovedOrderAsync(Currencies.Usd, exchangeRate: 18m, unitCost: 5.5m);
        Assert.Equal("USD", order.Currency);
        Assert.Equal(18m, order.ExchangeRate);
        var lineId = order.Lines.Single().Id;

        await _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            ExchangeRate = 18.5m,
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 4m }],
        }, TestHarness.Ct);
        // Sin tipo de cambio: se toma el estimado de la OC.
        await _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest(), TestHarness.Ct);

        var receipts = (await _purchases.ListReceiptsAsync(order.Id, null, null, null, null, TestHarness.Ct)).OrderBy(item => item.Id).ToList();
        Assert.Equal(("Receipt", 18.5m), (receipts[0].ExchangeRateSource, receipts[0].ExchangeRate));
        Assert.Equal(22m, receipts[0].Subtotal);         // 4 × 5.50 USD
        Assert.Equal(407m, receipts[0].SubtotalMxn);     // 4 × 101.75 MXN
        Assert.Equal(("Order", 18m), (receipts[1].ExchangeRateSource, receipts[1].ExchangeRate));
        Assert.Equal(99m, receipts[1].Lines.Single().UnitCostMxn);

        var costs = await _harness.Db.InventoryMovements.AsNoTracking()
            .Where(item => item.MaterialId == materialId && item.MovementType == InventoryMovementType.PurchaseReceipt)
            .OrderBy(item => item.Id).Select(item => item.UnitCost).ToListAsync(TestHarness.Ct);
        Assert.Equal([101.75m, 99m], costs);

        var mxnOrder = await ApprovedOrderAsync();
        await Assert.ThrowsAsync<BadRequestException>(() => _purchases.ReceiveAsync(mxnOrder.Order.Id,
            new ReceivePurchaseOrderRequest { ExchangeRate = 17m }, TestHarness.Ct));
    }

    [Fact]
    public async Task Warehouse_cannot_capture_costs_and_sees_receipts_without_costs()
    {
        var (order, _, _) = await ApprovedOrderAsync();
        var lineId = order.Lines.Single().Id;
        _harness.ActAs(AppRoles.Warehouse, "almacen-1");

        await Assert.ThrowsAsync<ForbiddenException>(() => _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 2m, UnitCost = 90m }],
        }, TestHarness.Ct));

        await _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 2m }],
        }, TestHarness.Ct);

        var receipt = (await _purchases.ListReceiptsAsync(order.Id, null, null, null, null, TestHarness.Ct)).Single();
        var hidden = RoleDataVisibility.ForRole(receipt, AppRoles.Warehouse);
        Assert.True(hidden.CostsHidden);
        Assert.Equal(0m, hidden.SubtotalMxn);
        Assert.Null(hidden.AccountingEntryFolio);
        Assert.All(hidden.Lines, line => Assert.Equal(0m, line.UnitCostMxn));
        Assert.Equal(2m, hidden.Lines.Single().AcceptedQuantity);
        Assert.False(RoleDataVisibility.ForRole(receipt, AppRoles.Purchasing).CostsHidden);
    }

    [Fact]
    public async Task Cost_history_lists_entries_and_last_cost_by_supplier()
    {
        var (order, materialId, supplierId) = await ApprovedOrderAsync(quantity: 20m);
        var lineId = order.Lines.Single().Id;

        await _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 5m, UnitCost = 101m }],
        }, TestHarness.Ct);
        _harness.Time.Advance(TimeSpan.FromMinutes(5));
        await _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 5m, UnitCost = 103m }],
        }, TestHarness.Ct);

        var history = await _purchases.CostHistoryAsync(materialId, null, null, TestHarness.Ct);
        Assert.Equal(2, history.Entries.Count);
        var summary = Assert.Single(history.BySupplier);
        Assert.Equal(supplierId, summary.SupplierId);
        Assert.Equal(2, summary.Receipts);
        Assert.Equal(101m, summary.MinUnitCostMxn);
        Assert.Equal(103m, summary.MaxUnitCostMxn);

        Assert.Empty((await _purchases.CostHistoryAsync(materialId, null, warehouseId: 99, TestHarness.Ct)).Entries);
    }

    [Fact]
    public async Task Over_receipt_and_empty_lines_are_rejected()
    {
        var (order, _, _) = await ApprovedOrderAsync();
        var lineId = order.Lines.Single().Id;

        await Assert.ThrowsAsync<BusinessRuleException>(() => _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 11m }],
        }, TestHarness.Ct));

        await Assert.ThrowsAsync<BadRequestException>(() => _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 0m }],
        }, TestHarness.Ct));

        Assert.False(await _harness.Db.PurchaseReceipts.AnyAsync(TestHarness.Ct));
    }
}

/// <summary>Compras · Etapa 1 (016): catálogo de proveedores.</summary>
public sealed class SupplierCatalogTests : IDisposable
{
    private const string ValidClabe = "032180000118359719";

    private readonly TestHarness _harness = new(AppRoles.Purchasing, "buyer-1");
    private readonly SupplierService _suppliers;

    public SupplierCatalogTests() => _suppliers = new SupplierService(_harness.Db, _harness.User);

    public void Dispose() => _harness.Dispose();

    private static UpsertSupplierRequest National(string code = "PRV-001", string rfc = "CGO010101AB1") => new()
    {
        SupplierCode = code,
        LegalName = "Cementos del Golfo SA de CV",
        TaxId = rfc,
        FiscalRegime = "601",
        PostalCode = "97000",
        CreditDays = 30,
        CreditLimit = 250000m,
        BankName = "Banamex",
        BankAccount = ValidClabe,
        Email = "Ventas@CementosGolfo.mx",
    };

    [Fact]
    public async Task Create_normalizes_and_masks_the_bank_account()
    {
        var created = await _suppliers.CreateAsync(National(code: "prv-001", rfc: "cgo010101ab1"), TestHarness.Ct);

        Assert.Equal("PRV-001", created.SupplierCode);
        Assert.Equal("CGO010101AB1", created.TaxId);
        Assert.Equal("MX", created.Country);
        Assert.Equal("MXN", created.DefaultCurrency);
        Assert.Equal("ventas@cementosgolfo.mx", created.Email);
        Assert.Equal("**************9719", created.MaskedBankAccount);

        var stored = await _harness.Db.Suppliers.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal(ValidClabe, stored.BankAccount);
    }

    [Theory]
    [InlineData("RFC-MALO", null, "supplier.invalid_rfc")]
    [InlineData("CGO010101AB1", "032180000118359710", "supplier.invalid_clabe")]
    [InlineData("CGO010101AB1", "12345", "supplier.invalid_clabe")]
    public async Task Create_validates_rfc_and_clabe(string rfc, string? clabe, string code)
    {
        var request = National(rfc: rfc);
        request.BankAccount = clabe;

        var error = await Assert.ThrowsAsync<BadRequestException>(() => _suppliers.CreateAsync(request, TestHarness.Ct));
        Assert.Equal(code, error.ErrorCode);
    }

    [Fact]
    public async Task Foreign_supplier_skips_rfc_and_requires_country()
    {
        var request = new UpsertSupplierRequest
        {
            SupplierCode = "PRV-US1", LegalName = "Steel Supply Inc", TaxId = "98-7654321", IsForeign = true,
            DefaultCurrency = "usd", BankAccount = "US64SVBKUS6S3300958879",
        };

        await Assert.ThrowsAsync<BadRequestException>(() => _suppliers.CreateAsync(request, TestHarness.Ct));

        request.Country = "us";
        var created = await _suppliers.CreateAsync(request, TestHarness.Ct);
        Assert.True(created.IsForeign);
        Assert.Equal("US", created.Country);
        Assert.Equal("USD", created.DefaultCurrency);
    }

    [Fact]
    public async Task Duplicate_code_or_rfc_conflicts_and_edit_keeps_bank_account_when_blank()
    {
        var first = await _suppliers.CreateAsync(National(), TestHarness.Ct);
        await Assert.ThrowsAsync<ConflictException>(() => _suppliers.CreateAsync(National(code: "PRV-002"), TestHarness.Ct));
        await Assert.ThrowsAsync<ConflictException>(() => _suppliers.CreateAsync(National(rfc: "XAXX010101000"), TestHarness.Ct));

        var edit = National();
        edit.BankAccount = null;
        edit.CreditDays = 45;
        var updated = await _suppliers.UpdateAsync(first.Id, edit, TestHarness.Ct);

        Assert.Equal(45, updated.CreditDays);
        Assert.Equal("**************9719", updated.MaskedBankAccount);
        Assert.Equal("buyer-1", updated.UpdatedByUserId);
    }

    [Fact]
    public async Task Deactivation_requires_reason_is_blocked_by_open_orders_and_can_be_reverted()
    {
        var supplier = await _suppliers.CreateAsync(National(), TestHarness.Ct);
        _harness.Db.PurchaseOrders.Add(new PurchaseOrder
        {
            Folio = "ALM-OC-000777", SupplierId = supplier.Id, DestinationWarehouseId = 1,
            Status = PurchaseOrderStatus.Approved, CreatedByUserId = "buyer-1",
        });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        await Assert.ThrowsAsync<BadRequestException>(() => _suppliers.DeactivateAsync(supplier.Id, "x", TestHarness.Ct));
        var blocked = await Assert.ThrowsAsync<BusinessRuleException>(() => _suppliers.DeactivateAsync(supplier.Id, "Ya no surte", TestHarness.Ct));
        Assert.Contains("ALM-OC-000777", blocked.Message);

        var order = await _harness.Db.PurchaseOrders.SingleAsync(TestHarness.Ct);
        order.Status = PurchaseOrderStatus.Received;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var inactive = await _suppliers.DeactivateAsync(supplier.Id, "Ya no surte", TestHarness.Ct);
        Assert.False(inactive.IsActive);
        Assert.Equal("Ya no surte", inactive.DeactivationReason);
        Assert.Empty(await _suppliers.ListAsync(null, includeInactive: false, TestHarness.Ct));

        var active = await _suppliers.ActivateAsync(supplier.Id, TestHarness.Ct);
        Assert.True(active.IsActive);
        Assert.Null(active.DeactivationReason);
    }

    [Theory]
    [InlineData(ValidClabe, true)]
    [InlineData("032180000118359718", false)]
    [InlineData("03218000011835971A", false)]
    public void Clabe_check_digit(string clabe, bool valid) => Assert.Equal(valid, SupplierService.IsValidClabe(clabe));
}
