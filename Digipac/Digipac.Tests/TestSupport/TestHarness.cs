using Digipac.Data;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Security;
using Digipac.Services;
using Digipac.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests.TestSupport;

public sealed class TestHarness : IDisposable
{
    public static readonly DateTime NowUtc = new(2026, 11, 8, 18, 0, 0, DateTimeKind.Utc); // 12:00 en Mérida

    public TestHarness(string role = AppRoles.IT, string userId = "user-1")
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"digipac-tests-{Guid.NewGuid():N}")
            // InMemory no tiene transacciones: los BeginTransaction de los servicios no hacen nada.
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        Db = new AppDbContext(options);
        User = new FakeCurrentUser(userId, role);
        Time = new FixedTimeProvider(NowUtc);
        Clock = new BusinessClock(new ConfigurationBuilder().Build(), Time, NullLogger<BusinessClock>.Instance);

        Posting = new InventoryPostingService(Db);
        Reservations = new SalesReservationService(Db, Posting);
        Loads = new LoadLifecycleService(Db, Notifications);
        Assignment = new TaskAssignmentService(Db);
        Transitions = new OrderTransitionService(Db, Loads, Notifications, Reservations, Assignment);
        Partials = new PartialDeliveryService(Db, Transitions, Reservations, Clock);
        Scope = new FakeUserScope();
        Workflow = new WorkflowService(Db, User, Transitions, Partials, Notifications, Scope);
    }

    public AppDbContext Db { get; }
    public FakeCurrentUser User { get; }
    public FakeNotifications Notifications { get; } = new();
    public IBusinessClock Clock { get; }
    /// <summary>Hora fija de las pruebas; <see cref="FixedTimeProvider.Advance"/> la mueve (vigencias, vencimientos).</summary>
    public FixedTimeProvider Time { get; }
    public InventoryPostingService Posting { get; }
    public SalesReservationService Reservations { get; }
    public LoadLifecycleService Loads { get; }
    public OrderTransitionService Transitions { get; }
    public PartialDeliveryService Partials { get; }
    public WorkflowService Workflow { get; }
    public TaskAssignmentService Assignment { get; }
    public FakeUserScope Scope { get; }

    public static CancellationToken Ct => CancellationToken.None;

    public void ActAs(string role, string userId = "user-1")
    {
        User.Role = role;
        User.Id = userId;
    }

    public static byte[] NewVersion() => Guid.NewGuid().ToByteArray()[..8];

    public async Task<DeliveryOrder> AddOrderAsync(OrderStatus status, decimal weight = 100m, DateTime? stageEnteredAtUtc = null)
    {
        var order = new DeliveryOrder
        {
            Customer = "Constructora del Sureste",
            DeliveryAddress = "Calle 60 #500, Centro",
            Sector = "Centro",
            Weight = weight,
            Status = status,
            CreatedAt = NowUtc.AddDays(-1),
            StageEnteredAtUtc = stageEnteredAtUtc ?? NowUtc.AddHours(-2),
            RowVersion = NewVersion()
        };

        Db.DeliveryOrders.Add(order);
        await Db.SaveChangesAsync(Ct);
        return order;
    }

    public async Task EnsureWarehouseAsync(int id = 1)
    {
        if (await Db.Warehouses.AnyAsync(item => item.Id == id, Ct))
        {
            return;
        }

        Db.Warehouses.Add(new Warehouse { Id = id, Code = $"ALM{id}", Name = $"Almacén {id}", Address = "Periférico Norte km 10", IsActive = true });
        await Db.SaveChangesAsync(Ct);
    }

    public async Task<WarehouseStock> AddStockAsync(decimal onHand, decimal reservedForOrder = 0m, int? orderId = null)
    {
        await EnsureWarehouseAsync();

        var material = new Material
        {
            SourceKey = $"MAT-{Guid.NewGuid():N}"[..12],
            PartNumber = "CEM-50",
            Group = "Cementos",
            Description = "Cemento gris 50 kg",
            UnitOfMeasure = "SACO",
            UnitCost = 100m,
            IsActive = true,
            IsSellable = true,
            IsInventoryTracked = true
        };

        Db.Materials.Add(material);
        await Db.SaveChangesAsync(Ct);

        var stock = new WarehouseStock
        {
            WarehouseId = 1,
            MaterialId = material.Id,
            QuantityOnHand = onHand,
            QuantityReserved = reservedForOrder,
            AverageUnitCost = 100m,
            RowVersion = NewVersion()
        };

        Db.WarehouseStocks.Add(stock);

        if (reservedForOrder > 0 && orderId is { } id)
        {
            Db.InventoryMovements.Add(new InventoryMovement
            {
                WarehouseId = 1,
                MaterialId = material.Id,
                MovementType = InventoryMovementType.SaleReservation,
                Quantity = reservedForOrder,
                UnitCost = 100m,
                PreviousBalance = onHand,
                NewBalance = onHand,
                ReferenceType = SalesReservationService.ReferenceType,
                ReferenceId = id.ToString(),
                UserId = "seed"
            });
        }

        await Db.SaveChangesAsync(Ct);
        return stock;
    }

    public async Task<(Load Load, Vehicle Vehicle, List<DeliveryOrder> Orders)> AddLoadAsync(
        LoadStatus loadStatus,
        OrderStatus orderStatus,
        int orderCount = 1,
        bool vehicleIsActive = true)
    {
        await EnsureWarehouseAsync();

        var vehicle = new Vehicle
        {
            Name = "Camión 01",
            Capacity = 10_000m,
            Brand = "Volvo",
            Model = "FH",
            LicensePlate = "YUC-001",
            IsActive = vehicleIsActive,
            IsAvailable = false,
            RowVersion = NewVersion()
        };

        Db.Vehicles.Add(vehicle);
        await Db.SaveChangesAsync(Ct);

        var orders = new List<DeliveryOrder>();
        for (var index = 0; index < orderCount; index++)
        {
            orders.Add(await AddOrderAsync(orderStatus));
        }

        var load = new Load
        {
            VehicleId = vehicle.Id,
            RouteDate = Clock.Today,
            Status = loadStatus,
            CreatedByUserId = "seed",
            OriginWarehouseId = 1,
            ReturnWarehouseId = 1,
            TotalWeight = orders.Sum(order => order.Weight),
            Orders = orders.Select((order, index) => new LoadOrder
            {
                OrderId = order.Id,
                Sequence = index + 1,
                AssignedWeight = order.Weight
            }).ToList()
        };

        Db.Loads.Add(load);
        await Db.SaveChangesAsync(Ct);

        vehicle.CurrentLoadId = load.Id;
        await Db.SaveChangesAsync(Ct);

        return (load, vehicle, orders);
    }

    /// <summary>Lectura sin caché: los servicios limpian el ChangeTracker al terminar.</summary>
    public Task<T> ReloadAsync<T>(int id) where T : class =>
        Db.Set<T>().AsNoTracking().SingleAsync(entity => EF.Property<int>(entity, "Id") == id, Ct);

    public void Dispose() => Db.Dispose();
}

public sealed class FakeCurrentUser(string id, string role) : ICurrentUser
{
    public string? Id { get; set; } = id;
    public string? Role { get; set; } = role;
    public string? Username => Id;
    public bool IsAuthenticated => Id is not null;
    public string RequireId() => Id ?? throw new InvalidOperationException("Sin usuario.");
    public bool IsInRole(string role) => string.Equals(Role, role, StringComparison.OrdinalIgnoreCase);
    public bool IsInAnyRole(params string[] roles) => roles.Any(IsInRole);
}

public sealed class FakeNotifications : INotificationService
{
    public int StageNotifications { get; private set; }

    public Task QueueStageNotificationsAsync(DeliveryOrder order, WorkflowStage stage, string? onlyUserId, string? actorUserId, CancellationToken cancellationToken)
    {
        StageNotifications++;
        return Task.CompletedTask;
    }

    public Task QueueLoadReturnNotificationAsync(Load load, string? actorUserId, CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Avisos por almacén registrados (almacén, título).</summary>
    public List<(int WarehouseId, string Title)> WarehouseNotifications { get; } = [];

    /// <summary>Avisos directos registrados (destinatario, título).</summary>
    public List<(string RecipientUserId, string Title)> UserNotifications { get; } = [];

    public Task QueueUserNotificationAsync(
        string recipientUserId, string module, string entityType, int entityId, string title, string message, string? link,
        string? department, CancellationToken cancellationToken)
    {
        UserNotifications.Add((recipientUserId, title));
        return Task.CompletedTask;
    }

    public Task QueueWarehouseNotificationAsync(
        int warehouseId, IReadOnlyCollection<string> roles, string module, string entityType, int entityId,
        string title, string message, string? link, string? actorUserId, CancellationToken cancellationToken)
    {
        WarehouseNotifications.Add((warehouseId, title));
        return Task.CompletedTask;
    }
    public Task CompleteOpenForEntityAsync(string entityType, int entityId, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task PublishPendingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<NotificationListResponse> GetForUserAsync(string userId, bool unreadOnly, int take, CancellationToken cancellationToken) =>
        Task.FromResult(new NotificationListResponse([], 0));

    public Task MarkReadAsync(string userId, long notificationId, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task<int> MarkAllReadAsync(string userId, CancellationToken cancellationToken) => Task.FromResult(0);
    public Task<int> DismissForEntityAsync(string userId, string entityType, int entityId, CancellationToken cancellationToken) => Task.FromResult(0);
}

public sealed class NullMaps : IMapsService
{
    public bool IsConfigured => false;

    public Task<RouteResult> CalculateRouteAsync(string origin, IReadOnlyList<string> stops, string destination, bool optimizeOrder, CancellationToken cancellationToken = default) =>
        throw new Digipac.Errors.ExternalServiceException("Sin Google en pruebas.", "maps.not_configured");

    public Task<RouteMatrix> ComputeRouteMatrixAsync(IReadOnlyList<string> origins, IReadOnlyList<string> destinations, CancellationToken cancellationToken = default) =>
        throw new Digipac.Errors.ExternalServiceException("Sin Google en pruebas.", "maps.not_configured");
}

public sealed class FakeUserScope : IUserScope
{
    public WarehouseScope Current { get; private set; } = WarehouseScope.Global;

    public void Set(WarehouseScope scope) => Current = scope;

    public Task<WarehouseScope> GetAsync(CancellationToken cancellationToken) => Task.FromResult(Current);

    public Task<WarehouseScope> RequireAsync(CancellationToken cancellationToken) =>
        Current.IsUnassigned
            ? throw new Digipac.Errors.ForbiddenException("Sin sucursal.", UserScope.UnassignedCode)
            : Task.FromResult(Current);

    public async Task<int?> ResolveWarehouseAsync(int? requested, CancellationToken cancellationToken)
    {
        var scope = await RequireAsync(cancellationToken);
        return scope.IsGlobal ? requested : scope.WarehouseId;
    }
}

public sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
{
    private DateTime _utcNow = utcNow;

    public void Advance(TimeSpan by) => _utcNow = _utcNow.Add(by);

    public override DateTimeOffset GetUtcNow() => new(_utcNow, TimeSpan.Zero);
}
