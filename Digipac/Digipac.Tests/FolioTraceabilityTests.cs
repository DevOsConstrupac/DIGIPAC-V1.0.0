using Digipac.Errors;
using Digipac.Models;
using Digipac.Services;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Tests;

/// <summary>Etapa 1: prefijo de almacén {PREFIJO}-{TIPO}-{000000} y trazabilidad del kárdex.</summary>
public sealed class FolioTraceabilityTests : IDisposable
{
    private readonly TestHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    // ---- Formato

    [Theory]
    [InlineData("MER", "VENTA", 123, null, "MER-VENTA-000123")]
    [InlineData("MER", "TR", 45, 2, "MER-TR-000045-2")]
    [InlineData(null, "VENTA", 123, null, "VENTA-000123")]
    [InlineData("CAN1", "MOV", 1234567, null, "CAN1-MOV-1234567")]
    public void Build_uses_prefix_type_and_global_consecutive(string? prefix, string type, long number, int? part, string expected)
        => Assert.Equal(expected, Folios.Build(prefix, type, number, part));

    [Theory]
    [InlineData("MERIDA-CENTRO", "MER")]
    [InlineData("1-ÑUÑOA", "NUN")]
    [InlineData("A", "AX")]
    [InlineData("ALM1", "ALM")]
    [InlineData("C2", "C2")]
    public void Suggestion_takes_first_letters_without_accents_or_symbols(string code, string expected)
        => Assert.Equal(expected, Folios.SuggestBase(code));

    [Fact]
    public void Candidates_follow_the_same_order_as_the_sql_backfill()
    {
        var candidates = Folios.Candidates("MERIDA").ToList();
        Assert.Equal(["MER", "MER2", "MER9", "MERA", "MERZ", "MER10", "MER99"],
            new[] { candidates[0], candidates[1], candidates[8], candidates[9], candidates[34], candidates[35], candidates[^1] });
        Assert.All(candidates, item => Assert.Matches(Folios.PrefixPattern, item));
    }

    [Theory]
    [InlineData("mer", "MER")]
    [InlineData("  can1 ", "CAN1")]
    [InlineData("", null)]
    public void Normalize_prefix_uppercases(string input, string? expected) => Assert.Equal(expected, Folios.NormalizePrefix(input));

    [Theory]
    [InlineData("M")]
    [InlineData("1ME")]
    [InlineData("MERIDA")]
    [InlineData("ME-R")]
    public void Invalid_prefixes_are_rejected(string input) => Assert.Throws<BadRequestException>(() => Folios.NormalizePrefix(input));

    [Theory]
    [InlineData("MER-VENTA-000123-MER-TR-000123-1", "MER-VENTA-000123")]
    [InlineData("VENTA-000123-REQ-000123", "VENTA-000123")]
    [InlineData("MASADMIN-889", "MASADMIN-889")]
    public void Sale_core_strips_linked_transfers_and_requisitions(string folio, string expected) => Assert.Equal(expected, Folios.SaleCore(folio));

    [Theory]
    [InlineData("MER-VENTA-000123", 123)]
    [InlineData("venta-42", 42)]
    [InlineData("MER-TR-000123", null)]
    public void Sale_number_accepts_prefixed_and_legacy_tickets(string folio, int? expected) => Assert.Equal(expected, Folios.SaleNumber(folio));

    // ---- Prefijo del almacén

    [Fact]
    public async Task New_warehouses_get_a_free_prefix_and_duplicates_are_rejected()
    {
        _harness.Db.Warehouses.AddRange(
            new Warehouse { Code = "MERIDA-NORTE", Name = "Mérida Norte", Address = "Calle 1" },
            new Warehouse { Code = "MERIDA-SUR", Name = "Mérida Sur", Address = "Calle 2" });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var prefixes = await _harness.Db.Warehouses.OrderBy(item => item.Id).Select(item => item.FolioPrefix).ToListAsync(TestHarness.Ct);
        Assert.Equal(["MER", "MER2"], prefixes);

        Assert.Equal("MER3", await _harness.Db.SuggestFolioPrefixAsync("Mérida Oriente", null, TestHarness.Ct));
        await Assert.ThrowsAsync<ConflictException>(() =>
            _harness.Db.ResolveFolioPrefixAsync("mer2", "OTRA", null, null, TestHarness.Ct));

        var first = await _harness.Db.Warehouses.OrderBy(item => item.Id).FirstAsync(TestHarness.Ct);
        Assert.Equal("MER", await _harness.Db.ResolveFolioPrefixAsync(null, first.Code, first.Id, first.FolioPrefix, TestHarness.Ct));
        Assert.Equal("MDN", await _harness.Db.ResolveFolioPrefixAsync("mdn", first.Code, first.Id, first.FolioPrefix, TestHarness.Ct));
    }

    // ---- Kárdex

    [Fact]
    public async Task Movements_freeze_warehouse_prefix_and_sale_core_folio()
    {
        var order = await _harness.AddOrderAsync(OrderStatus.Created);
        order.ExternalFolio = $"ALM-VENTA-{order.Id:000000}-CAN-TR-{order.Id:000000}";
        var stock = await _harness.AddStockAsync(onHand: 20m);

        _harness.Reservations.Reserve(stock, 5m, order.Id, "user-1", "Reserva de prueba");
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var movement = await _harness.Db.InventoryMovements.SingleAsync(item => item.ReferenceId == order.Id.ToString(), TestHarness.Ct);
        Assert.Equal("ALM", movement.WarehousePrefix);
        Assert.Equal($"ALM-VENTA-{order.Id:000000}", movement.DocumentFolio);
        Assert.Equal($"ALM-MOV-{movement.Id:000000}", movement.Folio);

        // Un cambio de prefijo posterior no reescribe el kárdex ya emitido.
        var warehouse = await _harness.Db.Warehouses.SingleAsync(item => item.Id == 1, TestHarness.Ct);
        warehouse.FolioPrefix = "MDA";
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        var reloaded = await _harness.Db.InventoryMovements.SingleAsync(item => item.Id == movement.Id, TestHarness.Ct);
        Assert.Equal("ALM", reloaded.WarehousePrefix);
        Assert.Equal($"ALM-MOV-{movement.Id:000000}", reloaded.Folio);
    }

    [Fact]
    public async Task Movements_of_documents_still_on_temporary_folio_are_not_stamped_with_it()
    {
        var order = await _harness.AddOrderAsync(OrderStatus.Created);
        order.ExternalFolio = "TMP-0123456789abcdef0123456789";
        var stock = await _harness.AddStockAsync(onHand: 10m);

        _harness.Reservations.Reserve(stock, 1m, order.Id, "user-1", "Reserva");
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var movement = await _harness.Db.InventoryMovements.SingleAsync(item => item.ReferenceId == order.Id.ToString(), TestHarness.Ct);
        Assert.Null(movement.DocumentFolio);
        Assert.Equal("ALM", movement.WarehousePrefix);
    }

    [Fact]
    public async Task Transfer_movements_carry_the_transfer_folio()
    {
        await _harness.EnsureWarehouseAsync(1);
        await _harness.EnsureWarehouseAsync(2);
        var stock = await _harness.AddStockAsync(onHand: 10m);
        var transfer = new WarehouseTransfer
        {
            Folio = "ALM-TR-000077", SourceWarehouseId = 1, DestinationWarehouseId = 2,
            Status = WarehouseTransferStatus.Approved, RequestedByUserId = "user-1",
        };
        _harness.Db.WarehouseTransfers.Add(transfer);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        _harness.Posting.Issue(stock, 3m, InventoryMovementType.TransferOut, fromReserved: false,
            MovementReference.ForTransfer(transfer.Id, "user-1", "Salida"));
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var movement = await _harness.Db.InventoryMovements.SingleAsync(item => item.MovementType == InventoryMovementType.TransferOut, TestHarness.Ct);
        Assert.Equal("ALM-TR-000077", movement.DocumentFolio);
    }

    // ---- Documentos con folio derivado

    [Fact]
    public async Task Quotes_and_loads_freeze_the_prefix_when_created()
    {
        await _harness.EnsureWarehouseAsync(1);
        var quote = new Quote { CustomerId = 1, CustomerName = "Cliente", WarehouseId = 1, CreatedByUserId = "user-1", RowVersion = TestHarness.NewVersion() };
        _harness.Db.Quotes.Add(quote);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        Assert.Equal($"ALM-COT-{quote.Id:000000}", quote.Folio);

        var legacy = new Quote { CustomerId = 1, CustomerName = "Histórica", WarehouseId = 1, CreatedByUserId = "user-1", RowVersion = TestHarness.NewVersion() };
        _harness.Db.Quotes.Add(legacy);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        legacy.FolioPrefix = null; // equivalente a una cotización anterior a la migración 007
        Assert.Equal($"COT-{legacy.Id:000000}", legacy.Folio);

        var (load, _, _) = await _harness.AddLoadAsync(LoadStatus.Planned, OrderStatus.Created);
        Assert.Equal($"ALM-CARGA-{load.Id:000000}", load.Folio);
    }
}
