using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Services;
using Digipac.Services.Commercial;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Tests;

/// <summary>Etapa 3: traspasos con salida en tránsito, entrada confirmada, diferencias → hallazgo, e insumos por almacén.</summary>
public sealed class WarehouseTransferTests : IDisposable
{
    private readonly TestHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    private WarehouseTransferService Transfers =>
        new(_harness.Db, _harness.User, _harness.Posting, _harness.Reservations, _harness.Notifications);

    private async Task<(WarehouseStock Stock, Material Material)> SourceStockAsync(decimal onHand = 50m)
    {
        await _harness.EnsureWarehouseAsync(1);
        await _harness.EnsureWarehouseAsync(2);
        var stock = await _harness.AddStockAsync(onHand);
        var material = await _harness.Db.Materials.SingleAsync(item => item.Id == stock.MaterialId, TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();
        return (stock, material);
    }

    private Task<WarehouseTransferResponse> RequestAsync(int materialId, decimal quantity) =>
        Transfers.CreateAsync(new CreateWarehouseTransferRequest
        {
            Kind = WarehouseTransferKinds.Inventory, SourceWarehouseId = 1, DestinationWarehouseId = 2, Notes = "Reabasto sucursal",
            Lines = [new CreateWarehouseTransferLineRequest { MaterialId = materialId, Quantity = quantity }],
        }, TestHarness.Ct);

    private Task<WarehouseStock?> StockAsync(int warehouseId, int materialId) =>
        _harness.Db.WarehouseStocks.AsNoTracking().FirstOrDefaultAsync(item => item.WarehouseId == warehouseId && item.MaterialId == materialId, TestHarness.Ct);

    [Fact]
    public async Task Manual_transfer_ships_in_transit_and_confirms_the_full_entry()
    {
        var (_, material) = await SourceStockAsync(onHand: 50m);

        await Assert.ThrowsAsync<BusinessRuleException>(() => RequestAsync(material.Id, 60m));
        var requested = await RequestAsync(material.Id, 20m);
        Assert.Equal(($"ALM-TRA-{requested.Id:000000}", "Requested", "Inventory"), (requested.Folio, requested.Status, requested.Kind));
        Assert.Contains(WarehouseTransferActions.Cancel, requested.AvailableActions!);
        Assert.Contains(_harness.Notifications.WarehouseNotifications, item => item.WarehouseId == 1 && item.Title.Contains("por aprobar"));

        await Transfers.ApproveAsync(requested.Id, TestHarness.Ct);
        var shipped = await Transfers.ShipAsync(requested.Id, new ProcurementNotesRequest(), TestHarness.Ct);
        Assert.Equal("InTransit", shipped.Status);
        Assert.Equal(20m, shipped.Lines[0].ShippedQuantity);

        // Salió del origen y ya es inventario del destino, en tránsito (no disponible para vender).
        Assert.Equal(30m, (await StockAsync(1, material.Id))!.QuantityOnHand);
        var inTransit = (await StockAsync(2, material.Id))!;
        Assert.Equal((0m, 20m, 0m), (inTransit.QuantityOnHand, inTransit.QuantityInTransit, inTransit.AvailableQuantity));
        Assert.Contains(_harness.Notifications.WarehouseNotifications, item => item.WarehouseId == 2 && item.Title.Contains("en camino"));

        var received = await Transfers.ReceiveAsync(requested.Id, new ReceiveWarehouseTransferRequest(), TestHarness.Ct);
        Assert.Equal(("Received", false, 20m), (received.Status, received.HasDiscrepancies, received.Lines[0].ReceivedQuantity));
        Assert.Empty(received.Findings!);

        var destination = (await StockAsync(2, material.Id))!;
        Assert.Equal((20m, 0m), (destination.QuantityOnHand, destination.QuantityInTransit));

        var ledger = await _harness.Db.InventoryMovements.AsNoTracking()
            .Where(item => item.ReferenceType == MovementReference.WarehouseTransferType && item.ReferenceId == requested.Id.ToString())
            .OrderBy(item => item.Id).Select(item => new { item.WarehouseId, item.MovementType, item.Quantity, item.DocumentFolio }).ToListAsync(TestHarness.Ct);
        Assert.Equal(
            [(1, InventoryMovementType.TransferOut, -20m), (2, InventoryMovementType.TransferInTransit, 20m),
             (2, InventoryMovementType.TransferInTransitClose, -20m), (2, InventoryMovementType.TransferIn, 20m)],
            ledger.Select(item => (item.WarehouseId, item.MovementType, item.Quantity)));
        Assert.All(ledger, item => Assert.Equal(requested.Folio, item.DocumentFolio));
    }

    [Fact]
    public async Task Shortage_records_the_real_entry_and_raises_a_linked_finding()
    {
        var (_, material) = await SourceStockAsync(onHand: 50m);
        var transfer = await RequestAsync(material.Id, 20m);
        await Transfers.ApproveAsync(transfer.Id, TestHarness.Ct);
        await Transfers.ShipAsync(transfer.Id, new ProcurementNotesRequest(), TestHarness.Ct);

        var received = await Transfers.ReceiveAsync(transfer.Id, new ReceiveWarehouseTransferRequest
        {
            Lines = [new ReceiveWarehouseTransferLineRequest { LineId = transfer.Lines[0].Id, ReceivedQuantity = 17m, Notes = "3 sacos rotos" }],
        }, TestHarness.Ct);

        Assert.True(received.HasDiscrepancies);
        Assert.Equal((17m, "3 sacos rotos"), (received.Lines[0].ReceivedQuantity, received.Lines[0].DiscrepancyNotes));
        var destination = (await StockAsync(2, material.Id))!;
        Assert.Equal((17m, 0m), (destination.QuantityOnHand, destination.QuantityInTransit));

        var finding = Assert.Single(received.Findings!);
        Assert.Equal((2, "Inventory", "High", "Open"), (finding.WarehouseId, finding.Scope, finding.Severity, finding.Status));
        Assert.Equal((20m, 17m, -3m), (finding.ExpectedQuantity, finding.ActualQuantity, finding.Difference));
        Assert.Equal($"ALM2-HAL-{finding.Id:000000}", finding.Folio);
        Assert.Contains(transfer.Folio, finding.Title);
        Assert.Contains(_harness.Notifications.WarehouseNotifications, item => item.WarehouseId == 1 && item.Title.Contains("diferencias"));
    }

    [Fact]
    public async Task Only_unshipped_manual_transfers_can_be_cancelled()
    {
        var (_, material) = await SourceStockAsync(onHand: 50m);
        var first = await RequestAsync(material.Id, 5m);
        var cancelled = await Transfers.CancelAsync(first.Id, new CancelWarehouseTransferRequest { Reason = "Ya no se requiere" }, TestHarness.Ct);
        Assert.Equal(("Cancelled", "Ya no se requiere"), (cancelled.Status, cancelled.CancellationReason));
        Assert.Empty(cancelled.AvailableActions!);

        var second = await RequestAsync(material.Id, 5m);
        await Transfers.ApproveAsync(second.Id, TestHarness.Ct);
        await Transfers.ShipAsync(second.Id, new ProcurementNotesRequest(), TestHarness.Ct);
        await Assert.ThrowsAsync<ConflictException>(() =>
            Transfers.CancelAsync(second.Id, new CancelWarehouseTransferRequest { Reason = "Tarde para cancelar" }, TestHarness.Ct));
    }

    [Fact]
    public async Task Approved_transfer_received_directly_still_moves_stock_like_before()
    {
        var (_, material) = await SourceStockAsync(onHand: 10m);
        var transfer = await RequestAsync(material.Id, 4m);
        await Transfers.ApproveAsync(transfer.Id, TestHarness.Ct);

        var received = await Transfers.ReceiveAsync(transfer.Id, new ProcurementNotesRequest(), TestHarness.Ct);

        Assert.Equal("Received", received.Status);
        Assert.Equal(6m, (await StockAsync(1, material.Id))!.QuantityOnHand);
        var destination = (await StockAsync(2, material.Id))!;
        Assert.Equal((4m, 0m), (destination.QuantityOnHand, destination.QuantityInTransit));
    }

    [Fact]
    public async Task Sales_transfer_carries_the_reservation_and_the_hold_to_the_destination()
    {
        var (stock, material) = await SourceStockAsync(onHand: 30m);
        var order = await _harness.AddOrderAsync(OrderStatus.Created);
        order.ExternalFolio = $"ALM2-VENTA-{order.Id:000000}";
        var tracked = await _harness.Db.WarehouseStocks.SingleAsync(item => item.Id == stock.Id, TestHarness.Ct);
        _harness.Reservations.Reserve(tracked, 8m, order.Id, "seller-1", "Apartado para traspaso");
        _harness.Db.WarehouseTransfers.Add(new WarehouseTransfer
        {
            Folio = $"ALM-TR-{order.Id:000000}", SourceWarehouseId = 1, DestinationWarehouseId = 2, DeliveryOrderId = order.Id,
            Status = WarehouseTransferStatus.Requested, RequestedByUserId = "seller-1",
            Lines = [new WarehouseTransferLine { MaterialId = material.Id, PartNumber = material.PartNumber, Description = material.Description, Quantity = 8m }],
        });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        var transferId = await _harness.Db.WarehouseTransfers.Where(item => item.DeliveryOrderId == order.Id).Select(item => item.Id).SingleAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        await Transfers.ApproveAsync(transferId, TestHarness.Ct);
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Transfers.CancelAsync(transferId, new CancelWarehouseTransferRequest { Reason = "No se puede así" }, TestHarness.Ct));
        await Transfers.ShipAsync(transferId, new ProcurementNotesRequest(), TestHarness.Ct);

        var source = (await StockAsync(1, material.Id))!;
        Assert.Equal((22m, 0m), (source.QuantityOnHand, source.QuantityReserved));

        await Transfers.ReceiveAsync(transferId, new ReceiveWarehouseTransferRequest(), TestHarness.Ct);
        var destination = (await StockAsync(2, material.Id))!;
        Assert.Equal((8m, 8m), (destination.QuantityOnHand, destination.QuantityReserved));

        var holds = await _harness.Db.MaterialHolds.AsNoTracking().Where(item => item.DeliveryOrderId == order.Id).OrderBy(item => item.Id).ToListAsync(TestHarness.Ct);
        Assert.Equal([(1, MaterialHoldStatus.Transferred), (2, MaterialHoldStatus.Pending)], holds.Select(item => (item.WarehouseId, item.Status)));
    }

    [Fact]
    public async Task Office_supply_transfer_moves_stock_between_warehouses_and_flags_overage()
    {
        await _harness.EnsureWarehouseAsync(1);
        await _harness.EnsureWarehouseAsync(2);
        var supplies = new OfficeSupplyService(_harness.Db, _harness.Clock, _harness.User);
        var paper = await supplies.UpsertAsync(null, new UpsertOfficeSupplyRequest { Code = "PAP-500", Name = "Hojas carta", UnitOfMeasure = "PAQ", MinimumQuantity = 2m }, TestHarness.Ct);
        await supplies.MoveAsync(paper.Id, new OfficeSupplyMovementRequest { Type = "Entry", Quantity = 10m, WarehouseId = 1 }, TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        await Assert.ThrowsAsync<BadRequestException>(() => Transfers.CreateAsync(new CreateWarehouseTransferRequest
        {
            Kind = WarehouseTransferKinds.OfficeSupply, SourceWarehouseId = 1, DestinationWarehouseId = 2,
            Lines = [new CreateWarehouseTransferLineRequest { MaterialId = 1, Quantity = 1m }],
        }, TestHarness.Ct));

        var transfer = await Transfers.CreateAsync(new CreateWarehouseTransferRequest
        {
            Kind = WarehouseTransferKinds.OfficeSupply, SourceWarehouseId = 1, DestinationWarehouseId = 2,
            Lines = [new CreateWarehouseTransferLineRequest { OfficeSupplyId = paper.Id, Quantity = 4m }],
        }, TestHarness.Ct);
        Assert.Equal($"ALM-TRI-{transfer.Id:000000}", transfer.Folio);

        await Transfers.ApproveAsync(transfer.Id, TestHarness.Ct);
        await Transfers.ShipAsync(transfer.Id, new ProcurementNotesRequest(), TestHarness.Ct);

        var inTransit = Assert.Single(await supplies.ListAsync(null, false, TestHarness.Ct));
        Assert.Equal(10m, inTransit.Quantity); // el total incluye lo que viaja
        Assert.Equal([(1, 6m, 0m), (2, 0m, 4m)], inTransit.Stocks!.OrderBy(item => item.WarehouseId).Select(item => (item.WarehouseId, item.Quantity, item.QuantityInTransit)));

        var received = await Transfers.ReceiveAsync(transfer.Id, new ReceiveWarehouseTransferRequest
        {
            Lines = [new ReceiveWarehouseTransferLineRequest { LineId = transfer.Lines[0].Id, ReceivedQuantity = 5m }],
        }, TestHarness.Ct);

        var finding = Assert.Single(received.Findings!);
        Assert.Equal(("OfficeSupply", 1m), (finding.Scope, finding.Difference));

        var after = Assert.Single(await supplies.ListAsync(null, false, TestHarness.Ct));
        Assert.Equal((11m, 0m), (after.Quantity, after.UnassignedQuantity));
        Assert.Equal([(1, 6m, 0m), (2, 5m, 0m)], after.Stocks!.OrderBy(item => item.WarehouseId).Select(item => (item.WarehouseId, item.Quantity, item.QuantityInTransit)));
        Assert.Equal(5m, Assert.Single(await supplies.ListAsync(null, false, TestHarness.Ct, warehouseId: 2)).Quantity);
    }
}
