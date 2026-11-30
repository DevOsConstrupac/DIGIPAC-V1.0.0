using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Services.Commercial;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Tests;

/// <summary>Etapa 4: insumos por departamento, resurtimiento desde la existencia general y revisión diaria con avisos.</summary>
public sealed class DepartmentSupplyTests : IDisposable
{
    private readonly TestHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    private DepartmentSupplyService Departments => new(_harness.Db, _harness.User, _harness.Notifications);
    private OfficeSupplyService Supplies => new(_harness.Db, _harness.Clock, _harness.User);

    private async Task<(DepartmentResponse Department, OfficeSupplyResponse Paper)> SetupAsync(decimal generalStock = 10m)
    {
        await _harness.EnsureWarehouseAsync(1);
        _harness.Db.AuthUsers.Add(new AuthUser { Id = "manager-1", Username = "recepcion", Role = AppRoles.Sales, WarehouseId = 1, IsActive = true });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var department = await Departments.SaveAsync(null, new SaveDepartmentRequest
        {
            Code = "rec", Name = "Recepción", WarehouseId = 1, ManagerUserId = "manager-1",
        }, TestHarness.Ct);
        var paper = await Supplies.UpsertAsync(null, new UpsertOfficeSupplyRequest { Code = "PAP-500", Name = "Hojas carta", UnitOfMeasure = "PAQ" }, TestHarness.Ct);
        if (generalStock > 0)
        {
            await Supplies.MoveAsync(paper.Id, new OfficeSupplyMovementRequest { Type = "Entry", Quantity = generalStock, WarehouseId = 1 }, TestHarness.Ct);
        }

        _harness.Db.ChangeTracker.Clear();
        return (department, paper);
    }

    [Theory]
    [InlineData(0, 2, 4, 6, "Out", 6)]
    [InlineData(2, 2, 4, 6, "Missing", 4)]
    [InlineData(3, 2, 4, 6, "Low", 3)]
    [InlineData(5, 2, 4, 6, "Ok", 0)]
    [InlineData(1, 2, 0, 0, "Missing", 3)]
    [InlineData(0, 0, 0, 0, "Ok", 0)]
    public void Status_follows_minimum_reorder_point_and_target(decimal quantity, decimal minimum, decimal reorder, decimal target, string status, decimal suggested)
        => Assert.Equal((status, suggested), DepartmentSupplyService.Evaluate(quantity, minimum, reorder, target));

    [Fact]
    public async Task Departments_have_unique_code_per_branch_and_an_active_manager()
    {
        var (department, _) = await SetupAsync();
        Assert.Equal(("REC", "recepcion", 1), (department.Code, department.ManagerUsername, department.WarehouseId));

        await Assert.ThrowsAsync<ConflictException>(() => Departments.SaveAsync(null,
            new SaveDepartmentRequest { Code = "REC", Name = "Otra recepción", WarehouseId = 1 }, TestHarness.Ct));
        await Assert.ThrowsAsync<BadRequestException>(() => Departments.SaveAsync(null,
            new SaveDepartmentRequest { Code = "CAJA", Name = "Caja", WarehouseId = 1, ManagerUserId = "no-existe" }, TestHarness.Ct));

        var mine = await Departments.ManagedByAsync("manager-1", TestHarness.Ct);
        Assert.Equal("Recepción", Assert.Single(mine).Name);
    }

    [Fact]
    public async Task Request_is_fulfilled_from_general_stock_and_consumption_lowers_the_department()
    {
        var (department, paper) = await SetupAsync(generalStock: 10m);
        await Departments.SaveLevelsAsync(department.Id, new SaveDepartmentSupplyLevelsRequest
        {
            OfficeSupplyId = paper.Id, MinimumQuantity = 2m, ReorderPoint = 4m, TargetQuantity = 6m, Location = "Cajón 1",
        }, TestHarness.Ct);

        var request = await Departments.CreateRequestAsync(new CreateOfficeSupplyRequest
        {
            DepartmentId = department.Id, Lines = [new CreateOfficeSupplyRequestLine { OfficeSupplyId = paper.Id, Quantity = 6m }],
        }, TestHarness.Ct);
        Assert.Equal(($"ALM-RSI-{request.Id:000000}", "Requested", 10m), (request.Folio, request.Status, request.Lines[0].GeneralAvailable));
        Assert.Contains(_harness.Notifications.WarehouseNotifications, item => item.WarehouseId == 1 && item.Title.Contains(request.Folio));

        var fulfilled = await Departments.FulfillRequestAsync(request.Id, new FulfillOfficeSupplyRequest(), TestHarness.Ct);
        Assert.Equal(("Fulfilled", 6m), (fulfilled.Status, fulfilled.Lines[0].FulfilledQuantity));
        Assert.Contains(_harness.Notifications.UserNotifications, item => item.RecipientUserId == "manager-1");

        var stock = await Departments.StockAsync(department.Id, TestHarness.Ct);
        var row = Assert.Single(stock.Rows);
        Assert.Equal((6m, "Ok", 4m, "Cajón 1"), (row.Quantity, row.Status, row.GeneralAvailable, row.Location));
        Assert.Equal(10m, Assert.Single(await Supplies.ListAsync(null, false, TestHarness.Ct)).Quantity); // el total no cambia al surtir

        var consumed = await Departments.ConsumeAsync(department.Id, new ConsumeDepartmentSupplyRequest { OfficeSupplyId = paper.Id, Quantity = 5m }, TestHarness.Ct);
        Assert.Equal((1m, "Missing", "Hace falta"), (consumed.Rows[0].Quantity, consumed.Rows[0].Status, consumed.Rows[0].StatusLabel));
        Assert.Equal((1, 0), (consumed.Department.MissingSupplies, consumed.Department.LowSupplies));
        Assert.Equal(5m, Assert.Single(await Supplies.ListAsync(null, false, TestHarness.Ct)).Quantity);
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Departments.ConsumeAsync(department.Id, new ConsumeDepartmentSupplyRequest { OfficeSupplyId = paper.Id, Quantity = 2m }, TestHarness.Ct));

        var movements = await _harness.Db.OfficeSupplyMovements.AsNoTracking().Where(item => item.OfficeSupplyRequestId == request.Id)
            .OrderBy(item => item.Id).Select(item => new { item.Type, item.Quantity, item.DepartmentId }).ToListAsync(TestHarness.Ct);
        Assert.Equal([("SupplyToDepartment", -6m, (int?)null), ("FromWarehouse", 6m, (int?)department.Id)],
            movements.Select(item => (item.Type, item.Quantity, item.DepartmentId)));
    }

    [Fact]
    public async Task Partial_fulfillment_keeps_the_rest_pending_and_empty_general_stock_is_rejected()
    {
        var (department, paper) = await SetupAsync(generalStock: 3m);
        var request = await Departments.CreateRequestAsync(new CreateOfficeSupplyRequest
        {
            DepartmentId = department.Id, Lines = [new CreateOfficeSupplyRequestLine { OfficeSupplyId = paper.Id, Quantity = 5m }],
        }, TestHarness.Ct);

        var partial = await Departments.FulfillRequestAsync(request.Id, new FulfillOfficeSupplyRequest(), TestHarness.Ct);
        Assert.Equal(("PartiallyFulfilled", 3m, 2m), (partial.Status, partial.Lines[0].FulfilledQuantity, partial.Lines[0].PendingQuantity));
        Assert.Equal(["fulfill"], partial.AvailableActions);

        await Assert.ThrowsAsync<BusinessRuleException>(() => Departments.FulfillRequestAsync(request.Id, new FulfillOfficeSupplyRequest(), TestHarness.Ct));
        await Assert.ThrowsAsync<ConflictException>(() => Departments.ApproveRequestAsync(request.Id, new OfficeSupplyRequestDecision(), TestHarness.Ct));
    }

    [Fact]
    public async Task Daily_review_notifies_the_manager_and_requests_only_what_is_not_already_requested()
    {
        var (department, paper) = await SetupAsync(generalStock: 0m);
        await Departments.SaveLevelsAsync(department.Id, new SaveDepartmentSupplyLevelsRequest
        {
            OfficeSupplyId = paper.Id, MinimumQuantity = 2m, ReorderPoint = 4m, TargetQuantity = 10m,
        }, TestHarness.Ct);

        var first = await Departments.RunReplenishmentAsync(TestHarness.Ct);
        Assert.Equal((1, 1, 1, 1), (first.DepartmentsChecked, first.Notified, first.RequestsCreated, first.RequestLinesAdded));
        var notice = Assert.Single(_harness.Notifications.UserNotifications);
        Assert.Equal("manager-1", notice.RecipientUserId);
        Assert.Contains("1 hacen falta", notice.Title);

        var automatic = Assert.Single(await Departments.ListRequestsAsync(null, department.Id, openOnly: true, TestHarness.Ct));
        Assert.Equal(("Automatic", 10m), (automatic.Source, automatic.Lines[0].Quantity));

        _harness.Db.ChangeTracker.Clear();
        var second = await Departments.RunReplenishmentAsync(TestHarness.Ct);
        Assert.Equal((0, 0), (second.RequestsCreated, second.RequestLinesAdded));
        Assert.Equal(10m, Assert.Single(await Departments.ListRequestsAsync(null, department.Id, openOnly: true, TestHarness.Ct)).Lines[0].Quantity);
    }

    [Fact]
    public async Task Warehouse_level_supply_operations_ignore_department_stock()
    {
        var (department, paper) = await SetupAsync(generalStock: 8m);
        var request = await Departments.CreateRequestAsync(new CreateOfficeSupplyRequest
        {
            DepartmentId = department.Id, Lines = [new CreateOfficeSupplyRequestLine { OfficeSupplyId = paper.Id, Quantity = 5m }],
        }, TestHarness.Ct);
        await Departments.FulfillRequestAsync(request.Id, new FulfillOfficeSupplyRequest(), TestHarness.Ct);

        var atWarehouse = Assert.Single(await Supplies.ListAsync(null, false, TestHarness.Ct, warehouseId: 1));
        Assert.Equal(3m, atWarehouse.Quantity);                       // solo la existencia general
        Assert.Equal((8m, 0m), (Assert.Single(await Supplies.ListAsync(null, false, TestHarness.Ct)).Quantity, atWarehouse.UnassignedQuantity));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Supplies.MoveAsync(paper.Id, new OfficeSupplyMovementRequest { Type = "Issue", Quantity = 4m, Area = "Ventas", WarehouseId = 1 }, TestHarness.Ct));
    }

    /// <summary>MOVIMIENTOSINSUMOS.Type es nvarchar(20): InMemory no lo valida, esta prueba sí.</summary>
    [Fact]
    public void Office_supply_movement_types_fit_their_column()
    {
        var values = typeof(OfficeSupplyMovementTypes).GetFields().Where(field => field.IsLiteral).Select(field => (string)field.GetRawConstantValue()!).ToList();
        Assert.NotEmpty(values);
        Assert.All(values, value => Assert.True(value.Length <= 20, $"{value} excede 20 caracteres"));
    }
}
