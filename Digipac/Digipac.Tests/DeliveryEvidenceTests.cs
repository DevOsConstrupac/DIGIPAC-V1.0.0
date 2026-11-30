using System.Security.Cryptography;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Tests;

/// <summary>Logística avanzada · Etapa 3: evidencia fotográfica obligatoria, metadatos, duplicados y autorización sin foto.</summary>
public sealed class DeliveryEvidenceTests : IDisposable
{
    private const string Driver = "chofer-1";
    private const string Supervisor = "sup-1";
    private readonly TestHarness _harness = new();
    private readonly MemoryEvidenceStorage _storage = new();

    public void Dispose() => _harness.Dispose();

    private DeliveryEvidenceService Evidence() => new(_harness.Db, _storage, _harness.User, _harness.Clock, _harness.Notifications);

    private LogisticsIncidentService Incidents() => new(_harness.Db, _harness.User, _harness.Clock, _harness.Scope);

    // ------------------------------------------------------------------ Subida y metadatos

    [Fact]
    public async Task Upload_stores_hash_capture_metadata_and_the_stop_it_belongs_to()
    {
        var (load, orders) = await InRouteAsync();
        var bytes = Jpeg(1);
        var capturedAt = TestHarness.NowUtc.AddMinutes(-3);

        var saved = await UploadAsync(orders[0].Id, bytes, capture: new EvidenceCapture(21.025400m, -89.607300m, 12.5m, capturedAt));

        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(bytes)), saved.Sha256);
        Assert.Equal((21.025400m, -89.607300m, 12.5m, capturedAt), (saved.Latitude!.Value, saved.Longitude!.Value, saved.AccuracyMeters!.Value, saved.DeviceCapturedAtUtc!.Value));
        Assert.Equal((load.Id, 1, nameof(OrderStatus.InTransit), Driver), (saved.LoadId!.Value, saved.StopSequence!.Value, saved.OrderStatusAtUpload, saved.UploadedByUserId));
        Assert.Equal((EvidenceTypes.Delivery, "image/jpeg", TestHarness.NowUtc), (saved.EvidenceType, saved.ContentType, saved.UploadedAtUtc));
        Assert.EndsWith(".jpg", saved.StoredFileName);
        Assert.DoesNotContain("foto-entrega", saved.StoredFileName); // nombre aleatorio, no el del cliente
        Assert.Equal(bytes, _storage.Files[(orders[0].Id, saved.StoredFileName)]);
    }

    [Theory]
    [InlineData("texto", null, null, null, "evidence.invalid_type")]
    [InlineData("jpeg", "Selfie", null, null, "evidence.invalid_evidence_type")]
    [InlineData("jpeg", null, 21.02, null, "evidence.invalid_location")]
    [InlineData("jpeg", null, 0.0, 0.0, "evidence.invalid_location")]
    public async Task Upload_rejects_fake_images_unknown_types_and_bad_locations(string kind, string? type, double? lat, double? lng, string code)
    {
        var (_, orders) = await InRouteAsync();
        var bytes = kind == "texto" ? "no soy una foto"u8.ToArray() : Jpeg(2);

        var error = await Assert.ThrowsAsync<BadRequestException>(() => UploadAsync(orders[0].Id, bytes, type,
            new EvidenceCapture((decimal?)lat, (decimal?)lng, null, null)));

        Assert.Equal(code, error.ErrorCode);
        Assert.Empty(_storage.Files);
    }

    [Fact]
    public async Task Upload_rejects_future_capture_times_and_oversized_files()
    {
        var (_, orders) = await InRouteAsync();

        Assert.Equal("evidence.invalid_capture_time", (await Assert.ThrowsAsync<BadRequestException>(() =>
            UploadAsync(orders[0].Id, Jpeg(3), capture: new EvidenceCapture(null, null, null, TestHarness.NowUtc.AddHours(2))))).ErrorCode);

        var huge = new byte[DeliveryEvidenceService.MaxFileSize + 1];
        huge[0] = 0xFF; huge[1] = 0xD8; huge[2] = 0xFF;
        Assert.Equal("evidence.file_too_large", (await Assert.ThrowsAsync<BadRequestException>(() => UploadAsync(orders[0].Id, huge))).ErrorCode);
    }

    [Fact]
    public async Task The_same_photo_cannot_back_two_deliveries_unless_they_are_one_consolidated_stop()
    {
        var (_, orders) = await InRouteAsync(orderCount: 3);
        var photo = Jpeg(4);
        await UploadAsync(orders[0].Id, photo);

        Assert.Equal("evidence.duplicate", (await Assert.ThrowsAsync<ConflictException>(() => UploadAsync(orders[0].Id, photo))).ErrorCode);
        var other = await Assert.ThrowsAsync<ConflictException>(() => UploadAsync(orders[1].Id, photo));
        Assert.Equal("evidence.duplicate", other.ErrorCode);
        Assert.Contains($"ALM1-VENTA-{orders[0].Id:000000}", other.Message);

        // Pedidos 2 y 3 en el mismo consolidado: una sola parada, una sola foto vale para ambos.
        _harness.Db.Consolidations.Add(new Consolidation
        {
            RouteDate = TestHarness.NowUtc.Date, Zone = "N", StopKey = "c 60 500 centro", Customer = "Constructora", DeliveryAddress = "Calle 60",
            CreatedByUserId = "seed", RowVersion = TestHarness.NewVersion(),
            Orders = [new ConsolidationOrder { OrderId = orders[1].Id, AddedByUserId = "seed" }, new ConsolidationOrder { OrderId = orders[2].Id, AddedByUserId = "seed" }],
        });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        var shared = Jpeg(5);
        var first = await UploadAsync(orders[1].Id, shared);
        var second = await UploadAsync(orders[2].Id, shared);
        Assert.Equal(first.ConsolidationId, second.ConsolidationId);
        Assert.NotNull(first.ConsolidationId);
    }

    // ------------------------------------------------------------------ Política de cierre

    [Fact]
    public async Task Delivery_needs_a_photo_of_type_delivery_not_just_any_photo()
    {
        var (_, orders) = await InRouteAsync();
        var order = orders[0];

        await UploadAsync(order.Id, Jpeg(6), EvidenceTypes.Material);
        var blocked = await Assert.ThrowsAsync<BusinessRuleException>(() => _harness.Workflow.ExecuteAsync(order.Id, "deliver", Reason(), TestHarness.Ct));
        Assert.Equal("workflow.evidence_required", blocked.ErrorCode);
        Assert.Contains("«Entrega»", blocked.Message);
        _harness.Db.ChangeTracker.Clear();

        var detail = await _harness.Workflow.GetDetailAsync(order.Id, TestHarness.Ct);
        Assert.Equal((true, false, 1, false), (detail.Evidence!.Required, detail.Evidence.HasDeliveryPhoto, detail.Evidence.PhotosSinceStage, detail.Evidence.Satisfied));

        await UploadAsync(order.Id, Jpeg(7));
        var delivered = await _harness.Workflow.ExecuteAsync(order.Id, "deliver", Reason(), TestHarness.Ct);
        Assert.Equal(OrderStatus.Delivered, delivered.Order.Status);
    }

    [Fact]
    public async Task Partial_delivery_also_requires_a_delivery_photo()
    {
        var (_, orders) = await InRouteAsync();
        var partial = new WorkflowActionRequest { Reason = "Obra cerrada a medio día", DeliveredWeight = 40m, RescheduledDate = TestHarness.NowUtc.AddDays(1) };

        Assert.Equal("workflow.evidence_required", (await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _harness.Workflow.ExecuteAsync(orders[0].Id, "partial", partial, TestHarness.Ct))).ErrorCode);
        _harness.Db.ChangeTracker.Clear();

        await UploadAsync(orders[0].Id, Jpeg(8));
        var detail = await _harness.Workflow.ExecuteAsync(orders[0].Id, "partial", partial, TestHarness.Ct);
        Assert.Equal(OrderStatus.PartiallyDelivered, detail.Order.Status);
    }

    [Fact]
    public async Task Pickup_orders_are_exempt_from_photographic_evidence()
    {
        var (_, orders) = await InRouteAsync();
        var order = await _harness.Db.DeliveryOrders.SingleAsync(item => item.Id == orders[0].Id, TestHarness.Ct);
        order.DeliveryMethod = DeliveryMethods.Pickup;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        var delivered = await _harness.Workflow.ExecuteAsync(order.Id, "deliver", Reason(), TestHarness.Ct);
        Assert.Equal(OrderStatus.Delivered, delivered.Order.Status);
        Assert.False(delivered.Evidence!.Required);
    }

    [Fact]
    public async Task Bulk_delivery_is_rejected_when_an_order_has_no_delivery_photo()
    {
        var (_, orders) = await InRouteAsync(orderCount: 2);
        await UploadAsync(orders[0].Id, Jpeg(9));
        _harness.ActAs(AppRoles.IT, "it-1");

        var error = await Assert.ThrowsAsync<ConflictException>(() => _harness.Workflow.BulkTransitionAsync(new BulkTransitionRequest
        {
            OrderIds = orders.Select(order => order.Id).ToList(), TargetStatus = OrderStatus.Delivered,
        }, TestHarness.Ct));
        Assert.Equal("workflow.bulk_rejected", error.ErrorCode);
        Assert.Contains($"#{orders[1].Id}: no tiene foto de entrega", error.Message);
    }

    // ------------------------------------------------------------------ Autorización sin foto e incidencia

    [Fact]
    public async Task Supervisor_waiver_with_reason_raises_an_incident_and_unlocks_the_delivery()
    {
        var (load, orders) = await InRouteAsync();
        var order = orders[0];

        Assert.Equal("evidence.waiver_role", (await Assert.ThrowsAsync<ForbiddenException>(() =>
            Evidence().WaiveAsync(order.Id, "Cliente no permitió fotos en la obra", TestHarness.Ct))).ErrorCode);

        _harness.ActAs(AppRoles.Supervisor, Supervisor);
        Assert.Equal("evidence.waiver_reason_required", (await Assert.ThrowsAsync<BadRequestException>(() =>
            Evidence().WaiveAsync(order.Id, "sin foto", TestHarness.Ct))).ErrorCode);

        var waiver = await Evidence().WaiveAsync(order.Id, "Cliente no permitió fotos en la obra (zona militar)", TestHarness.Ct);
        Assert.Equal($"ALM1-INC-{waiver.IncidentId:000000}", waiver.Folio);
        Assert.Equal("evidence.waiver_exists", (await Assert.ThrowsAsync<ConflictException>(() =>
            Evidence().WaiveAsync(order.Id, "Otra vez la misma autorización", TestHarness.Ct))).ErrorCode);
        Assert.Contains(_harness.Notifications.WarehouseNotifications, item => item.Title.Contains(waiver.Folio));

        _harness.ActAs(AppRoles.Driver, Driver);
        var beforeDelivery = await _harness.Workflow.GetDetailAsync(order.Id, TestHarness.Ct);
        Assert.Equal((waiver.Folio, true), (beforeDelivery.Evidence!.WaiverFolio, beforeDelivery.Evidence.Satisfied));
        _harness.Db.ChangeTracker.Clear();
        var delivered = await _harness.Workflow.ExecuteAsync(order.Id, "deliver", Reason(), TestHarness.Ct);
        Assert.Equal(OrderStatus.Delivered, delivered.Order.Status);

        // La incidencia queda abierta: quien autorizó no la resuelve; Logística sí.
        _harness.ActAs(AppRoles.Supervisor, Supervisor);
        var open = Assert.Single(await Incidents().ListAsync(LogisticsIncidentStatus.Open, null, TestHarness.Ct));
        Assert.Equal((LogisticsIncidentTypes.EvidenceWaived, load.Id, false), (open.Type, open.LoadId!.Value, open.CanResolve));
        Assert.Equal("incident.four_eyes", (await Assert.ThrowsAsync<ForbiddenException>(() =>
            Incidents().ResolveAsync(open.Id, "Revisado con el cliente", TestHarness.Ct))).ErrorCode);

        _harness.ActAs(AppRoles.Logistics, "log-1");
        var resolved = await Incidents().ResolveAsync(open.Id, "Se confirmó la entrega por teléfono con el residente", TestHarness.Ct);
        Assert.Equal((LogisticsIncidentStatus.Resolved, "Resuelta", false), (resolved.Status, resolved.StatusLabel, resolved.CanResolve));
        Assert.Empty(await Incidents().ListAsync(LogisticsIncidentStatus.Open, null, TestHarness.Ct));
    }

    [Fact]
    public async Task Waiver_is_not_granted_when_a_photo_exists_or_the_order_is_not_in_route()
    {
        var (_, orders) = await InRouteAsync(orderCount: 2);
        await UploadAsync(orders[0].Id, Jpeg(10));
        var pending = await _harness.AddOrderAsync(OrderStatus.PendingRouting);
        _harness.ActAs(AppRoles.Supervisor, Supervisor);

        Assert.Equal("evidence.waiver_not_needed", (await Assert.ThrowsAsync<ConflictException>(() =>
            Evidence().WaiveAsync(orders[0].Id, "No hace falta, ya hay foto", TestHarness.Ct))).ErrorCode);
        Assert.Equal("evidence.waiver_not_in_route", (await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Evidence().WaiveAsync(pending.Id, "Aún no sale a ruta este pedido", TestHarness.Ct))).ErrorCode);
    }

    // ------------------------------------------------------------------ Apoyo

    private async Task<(Load Load, List<DeliveryOrder> Orders)> InRouteAsync(int orderCount = 1)
    {
        var (load, _, orders) = await _harness.AddLoadAsync(LoadStatus.InTransit, OrderStatus.InTransit, orderCount);
        load.DriverUserId = Driver;
        var warehouse = await _harness.Db.Warehouses.SingleAsync(item => item.Id == 1, TestHarness.Ct);
        warehouse.FolioPrefix = "ALM1";
        foreach (var order in orders)
        {
            order.ExternalFolio = $"ALM1-VENTA-{order.Id:000000}";
            order.SalesWarehouseId = 1;
        }

        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();
        _harness.ActAs(AppRoles.Driver, Driver);
        return (load, orders);
    }

    private async Task<DeliveryEvidence> UploadAsync(int orderId, byte[] bytes, string? type = null, EvidenceCapture? capture = null)
    {
        using var stream = new MemoryStream(bytes);
        return await Evidence().UploadAsync(orderId, stream, bytes.Length, "foto-entrega.jpeg", type, "Material en sitio",
            capture ?? new EvidenceCapture(null, null, null, null), TestHarness.Ct);
    }

    /// <summary>JPEG mínimo (firma FF D8 FF) con un byte distinto por foto para que cada huella sea única.</summary>
    private static byte[] Jpeg(byte seed) => [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, seed, 0xFF, 0xD9];

    private static WorkflowActionRequest Reason() => new() { Reason = "Entrega registrada en sitio" };

    private sealed class MemoryEvidenceStorage : IEvidenceStorage
    {
        public Dictionary<(int OrderId, string Name), byte[]> Files { get; } = [];

        public Task SaveAsync(int orderId, string storedFileName, byte[] content, CancellationToken cancellationToken)
        {
            Files[(orderId, storedFileName)] = content;
            return Task.CompletedTask;
        }

        public Stream? OpenRead(int orderId, string storedFileName) =>
            Files.TryGetValue((orderId, storedFileName), out var bytes) ? new MemoryStream(bytes) : null;

        public void TryDelete(int orderId, string storedFileName) => Files.Remove((orderId, storedFileName));
    }
}
