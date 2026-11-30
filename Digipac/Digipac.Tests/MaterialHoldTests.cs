using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Services;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Tests;

/// <summary>Etapa 2: apartado físico conciliado con el kárdex y su flujo de estatus en almacén.</summary>
public sealed class MaterialHoldTests : IDisposable
{
    private readonly TestHarness _harness = new();
    private MaterialHoldService Holds => new(_harness.Db, _harness.User);

    public void Dispose() => _harness.Dispose();

    private async Task<(DeliveryOrder Order, WarehouseStock Stock)> ReservedOrderAsync(decimal reserve = 10m, decimal onHand = 50m)
    {
        var order = await _harness.AddOrderAsync(OrderStatus.Created);
        order.ExternalFolio = $"ALM-VENTA-{order.Id:000000}";
        var stock = await _harness.AddStockAsync(onHand);
        _harness.Reservations.Reserve(stock, reserve, order.Id, "seller-1", "Reserva de venta");
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();
        return (order, stock);
    }

    private Task<List<MaterialHold>> HoldsOfAsync(int orderId) =>
        _harness.Db.MaterialHolds.AsNoTracking().Where(item => item.DeliveryOrderId == orderId).OrderBy(item => item.Id).ToListAsync(TestHarness.Ct);

    [Fact]
    public async Task Reserving_opens_a_pending_hold_with_folio_and_document()
    {
        var (order, stock) = await ReservedOrderAsync(reserve: 10m);

        var hold = Assert.Single(await HoldsOfAsync(order.Id));
        Assert.Equal(MaterialHoldStatus.Pending, hold.Status);
        Assert.Equal((10m, stock.WarehouseId, stock.MaterialId), (hold.Quantity, hold.WarehouseId, hold.MaterialId));
        Assert.Equal(MaterialHoldSources.Sale, hold.Source);
        Assert.Equal($"ALM-VENTA-{order.Id:000000}", hold.DocumentFolio);
        Assert.Equal($"ALM-APT-{hold.Id:000000}", hold.Folio);

        // Más reserva del mismo material → crece el mismo apartado pendiente.
        var tracked = await _harness.Db.WarehouseStocks.SingleAsync(item => item.Id == stock.Id, TestHarness.Ct);
        _harness.Reservations.Reserve(tracked, 2m, order.Id, "seller-1", "Ajuste de venta");
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        Assert.Equal(12m, Assert.Single(await HoldsOfAsync(order.Id)).Quantity);
    }

    [Fact]
    public async Task Physical_flow_goes_through_ready_for_review_and_count()
    {
        var (order, _) = await ReservedOrderAsync(reserve: 10m);
        var id = (await HoldsOfAsync(order.Id))[0].Id;

        await Assert.ThrowsAsync<ConflictException>(() => Holds.ReadyAsync(id, new MaterialHoldNotesRequest(), TestHarness.Ct));

        var held = await Holds.PlaceAsync(id, new PlaceMaterialHoldRequest { Location = "Andén 2 · tarima 4" }, TestHarness.Ct);
        Assert.Equal(("Held", "Apartado", "Andén 2 · tarima 4", "user-1"), (held.Status, held.StatusLabel, held.Location, held.ResponsibleUserId));
        Assert.Equal([MaterialHoldActions.Ready, MaterialHoldActions.Relocate], held.AvailableActions);

        var ready = await Holds.ReadyAsync(id, new MaterialHoldNotesRequest(), TestHarness.Ct);
        Assert.Equal("Listo para revisión o conteo de material", ready.StatusLabel);

        // Conteo con diferencia: regresa a Apartado para corregir.
        var mismatch = await Holds.VerifyAsync(id, new VerifyMaterialHoldRequest { CountedQuantity = 9m }, TestHarness.Ct);
        Assert.Equal(("Held", 9m), (mismatch.Status, mismatch.CountedQuantity));
        Assert.Contains("diferencia", mismatch.Events!.Last().Notes);

        await Holds.ReadyAsync(id, new MaterialHoldNotesRequest(), TestHarness.Ct);
        var verified = await Holds.VerifyAsync(id, new VerifyMaterialHoldRequest { CountedQuantity = 10m }, TestHarness.Ct);
        Assert.Equal("Verified", verified.Status);
        Assert.NotNull(verified.VerifiedAtUtc);

        var relocated = await Holds.RelocateAsync(id, new PlaceMaterialHoldRequest { Location = "Patio de embarque" }, TestHarness.Ct);
        Assert.Equal(("Verified", "Patio de embarque"), (relocated.Status, relocated.Location));
        Assert.Equal(["Pending", "Held", "ReadyForReview", "Held", "ReadyForReview", "Verified", "Verified"],
            relocated.Events!.Select(item => item.ToStatus));
    }

    [Fact]
    public async Task Full_delivery_closes_the_hold_as_delivered()
    {
        var (order, _) = await ReservedOrderAsync(reserve: 10m);

        await _harness.Reservations.DispatchForOrderAsync(order.Id, 1m, "driver-1", "Entrega", TestHarness.Ct);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var hold = Assert.Single(await HoldsOfAsync(order.Id));
        Assert.Equal(MaterialHoldStatus.Delivered, hold.Status);
        Assert.NotNull(hold.ClosedAtUtc);
    }

    [Fact]
    public async Task Partial_delivery_splits_the_hold_and_keeps_the_rest_open()
    {
        var (order, _) = await ReservedOrderAsync(reserve: 10m);
        var id = (await HoldsOfAsync(order.Id))[0].Id;
        await Holds.PlaceAsync(id, new PlaceMaterialHoldRequest { Location = "Rack A-3" }, TestHarness.Ct);

        await _harness.Reservations.DispatchForOrderAsync(order.Id, 0.4m, "driver-1", "Entrega parcial", TestHarness.Ct);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var holds = await HoldsOfAsync(order.Id);
        Assert.Equal(2, holds.Count);
        Assert.Equal((MaterialHoldStatus.Held, 6m, "Rack A-3"), (holds[0].Status, holds[0].Quantity, holds[0].Location));
        Assert.Equal((MaterialHoldStatus.Delivered, 4m, "Rack A-3"), (holds[1].Status, holds[1].Quantity, holds[1].Location));
    }

    [Fact]
    public async Task Cancelling_the_order_releases_the_hold()
    {
        var (order, _) = await ReservedOrderAsync(reserve: 10m);

        await _harness.Reservations.ReleaseForOrderAsync(order.Id, "seller-1", "Pedido cancelado", TestHarness.Ct);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        Assert.Equal(MaterialHoldStatus.Released, Assert.Single(await HoldsOfAsync(order.Id)).Status);
        var list = await Holds.ListAsync(null, null, null, openOnly: true, order.Id, null, TestHarness.Ct);
        Assert.Empty(list.Items);
        Assert.All(list.Summary, item => Assert.Equal(0, item.Count));
    }

    [Fact]
    public async Task Transfer_hold_moves_from_source_to_destination_on_receipt()
    {
        await _harness.EnsureWarehouseAsync(1);
        await _harness.EnsureWarehouseAsync(2);
        var order = await _harness.AddOrderAsync(OrderStatus.Created);
        order.ExternalFolio = $"ALM2-VENTA-{order.Id:000000}-ALM-TR-{order.Id:000000}";
        var stock = await _harness.AddStockAsync(onHand: 20m);
        var material = await _harness.Db.Materials.SingleAsync(item => item.Id == stock.MaterialId, TestHarness.Ct);

        // Igual que la venta con surtido por traspaso: apartado en el origen y traspaso nuevo en el mismo guardado.
        _harness.Reservations.Reserve(stock, 4m, order.Id, "seller-1", "Apartado para traspaso");
        var transfer = new WarehouseTransfer
        {
            Folio = $"ALM-TR-{order.Id:000000}", SourceWarehouseId = 1, DestinationWarehouseId = 2, DeliveryOrderId = order.Id,
            Status = WarehouseTransferStatus.Approved, RequestedByUserId = "seller-1",
            Lines = [new WarehouseTransferLine { MaterialId = material.Id, PartNumber = material.PartNumber, Description = material.Description, Quantity = 4m }],
        };
        _harness.Db.WarehouseTransfers.Add(transfer);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var atSource = Assert.Single(await HoldsOfAsync(order.Id));
        Assert.Equal((MaterialHoldSources.Transfer, transfer.Id, 1), (atSource.Source, atSource.WarehouseTransferId, atSource.WarehouseId));
        _harness.Db.ChangeTracker.Clear();

        // Mismos movimientos que WarehouseTransferService.ReceiveAsync (su bloqueo UPDLOCK no corre en InMemory).
        var source = await _harness.Db.WarehouseStocks.SingleAsync(item => item.Id == stock.Id, TestHarness.Ct);
        var received = await _harness.Db.WarehouseTransfers.SingleAsync(item => item.Id == transfer.Id, TestHarness.Ct);
        _harness.Posting.ReleaseReservation(source, 4m, MovementReference.ForOrder(order.Id, "user-1", "Reserva trasladada"));
        _harness.Posting.Issue(source, 4m, InventoryMovementType.TransferOut, fromReserved: false, MovementReference.ForTransfer(transfer.Id, "user-1", "Salida"));
        var destination = await _harness.Posting.GetOrCreateStockAsync(2, material.Id, 100m, TestHarness.Ct);
        _harness.Posting.Receive(destination, 4m, 100m, InventoryMovementType.TransferIn, MovementReference.ForTransfer(transfer.Id, "user-1", "Entrada"));
        _harness.Reservations.Reserve(destination, 4m, order.Id, "user-1", "Reserva recibida");
        received.Status = WarehouseTransferStatus.Received;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var holds = await HoldsOfAsync(order.Id);
        Assert.Equal(2, holds.Count);
        Assert.Equal((MaterialHoldStatus.Transferred, 1), (holds[0].Status, holds[0].WarehouseId));
        Assert.Equal((MaterialHoldStatus.Pending, 2, 4m, MaterialHoldSources.Sale), (holds[1].Status, holds[1].WarehouseId, holds[1].Quantity, holds[1].Source));
        Assert.Equal($"ALM2-VENTA-{order.Id:000000}", holds[1].DocumentFolio);
        Assert.Equal("ALM2", holds[1].FolioPrefix);
    }
}
