using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Services.Commercial;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Tests;

/// <summary>Etapa 5: órdenes de auditoría con conteo ciego, texto de hallazgo, cierre con cuatro ojos, recordatorios y reporte.</summary>
public sealed class InventoryAuditOrderTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.Inventory, "auditor-1");

    public void Dispose() => _harness.Dispose();

    private InventoryAuditOrderService Audits => new(_harness.Db, _harness.User, _harness.Clock, _harness.Posting, _harness.Notifications);
    private InventoryFindingService Findings => new(_harness.Db, _harness.User, _harness.Clock, _harness.Notifications);

    private async Task<(WarehouseStock Cement, WarehouseStock Rebar)> StockAsync()
    {
        var cement = await _harness.AddStockAsync(onHand: 50m);
        var rebar = await _harness.AddStockAsync(onHand: 20m);
        _harness.Db.ChangeTracker.Clear();
        return (cement, rebar);
    }

    private Task<AuditOrderResponse> CycleAsync(params int[] materialIds) => Audits.CreateAsync(new CreateAuditOrderRequest
    {
        WarehouseId = 1, Type = AuditOrderTypes.Cycle, Title = "Conteo de cementos", MaterialIds = [.. materialIds], ScheduledDate = TestHarness.NowUtc,
    }, TestHarness.Ct);

    private async Task<AuditOrderResponse> CountedAsync(WarehouseStock cement, WarehouseStock rebar)
    {
        var order = await CycleAsync(cement.MaterialId, rebar.MaterialId);
        var counting = await Audits.StartAsync(order.Id, TestHarness.Ct);
        var lines = counting.Lines!;
        return await Audits.SaveCountsAsync(order.Id, new SaveAuditCountsRequest
        {
            Lines =
            [
                new SaveAuditCountLine { LineId = lines.Single(l => l.MaterialId == cement.MaterialId).Id, CountedQuantity = 47m, FindingText = "3 sacos rotos en el rack B" },
                new SaveAuditCountLine { LineId = lines.Single(l => l.MaterialId == rebar.MaterialId).Id, CountedQuantity = 20m },
            ],
        }, TestHarness.Ct);
    }

    [Fact]
    public async Task Counting_is_blind_and_requires_every_line_before_review()
    {
        var (cement, rebar) = await StockAsync();
        var order = await CycleAsync(cement.MaterialId, rebar.MaterialId);
        Assert.Equal(($"ALM-AUD-{order.Id:000000}", "Scheduled", 2), (order.Folio, order.Status, order.TotalLines));

        var counting = await Audits.StartAsync(order.Id, TestHarness.Ct);
        Assert.True(counting.BlindCount);
        Assert.All(counting.Lines!, line => Assert.Null(line.SystemQuantity));

        var cementLine = counting.Lines!.Single(l => l.MaterialId == cement.MaterialId).Id;
        var rebarLine = counting.Lines!.Single(l => l.MaterialId == rebar.MaterialId).Id;
        await Audits.SaveCountsAsync(order.Id, new SaveAuditCountsRequest { Lines = [new SaveAuditCountLine { LineId = cementLine, CountedQuantity = 47m }] }, TestHarness.Ct);
        await Assert.ThrowsAsync<BusinessRuleException>(() => Audits.SubmitAsync(order.Id, TestHarness.Ct));

        await Audits.SaveCountsAsync(order.Id, new SaveAuditCountsRequest { Lines = [new SaveAuditCountLine { LineId = rebarLine, CountedQuantity = 20m }] }, TestHarness.Ct);
        var review = await Audits.SubmitAsync(order.Id, TestHarness.Ct);
        Assert.Equal(("InReview", false, 1), (review.Status, review.BlindCount, review.LinesWithDifference));
        Assert.Contains(review.Lines!, line => line.SystemQuantity == 50m && line.Difference == -3m);
    }

    [Fact]
    public async Task Closing_without_adjustments_raises_findings_for_differences_and_notes()
    {
        var (cement, rebar) = await StockAsync();
        var counted = await CountedAsync(cement, rebar);
        await Audits.SubmitAsync(counted.Id, TestHarness.Ct);

        var closed = await Audits.CloseAsync(counted.Id, new CloseAuditOrderRequest { ApplyAdjustments = false }, TestHarness.Ct);
        Assert.Equal(("Closed", false), (closed.Status, closed.AdjustmentsApplied));

        var finding = Assert.Single(await _harness.Db.InventoryFindings.AsNoTracking().ToListAsync(TestHarness.Ct));
        Assert.Equal(("Audit", counted.Folio, -3m, "3 sacos rotos en el rack B"), (finding.Source, finding.SourceFolio, finding.Difference, finding.Description));
        Assert.Equal($"ALM-HAL-{finding.Id:000000}", closed.Lines!.Single(l => l.MaterialId == cement.MaterialId).FindingFolio);
        Assert.Equal(50m, (await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(s => s.Id == cement.Id, TestHarness.Ct)).QuantityOnHand);
    }

    [Fact]
    public async Task Adjustments_need_a_different_approver_and_apply_the_counted_difference_on_current_stock()
    {
        var (cement, rebar) = await StockAsync();
        var counted = await CountedAsync(cement, rebar);
        await Audits.SubmitAsync(counted.Id, TestHarness.Ct);

        // Quien contó no puede aprobar los ajustes.
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Audits.CloseAsync(counted.Id, new CloseAuditOrderRequest { ApplyAdjustments = true }, TestHarness.Ct));
        _harness.Db.ChangeTracker.Clear();

        // Mientras tanto hubo una entrada de 10 al cemento: el ajuste (−3) se aplica sobre la existencia actual.
        var tracked = await _harness.Db.WarehouseStocks.SingleAsync(s => s.Id == cement.Id, TestHarness.Ct);
        _harness.Posting.Receive(tracked, 10m, 100m, InventoryMovementType.PurchaseReceipt, MovementReference.ForPurchase(99, "buyer", "Entrada"));
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        _harness.ActAs(AppRoles.Inventory, "supervisor-2");
        var closed = await Audits.CloseAsync(counted.Id, new CloseAuditOrderRequest { ApplyAdjustments = true, Notes = "Aprobado" }, TestHarness.Ct);
        Assert.True(closed.AdjustmentsApplied);
        Assert.Equal(-3m, closed.Lines!.Single(l => l.MaterialId == cement.MaterialId).AdjustedQuantity);

        Assert.Equal(57m, (await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(s => s.Id == cement.Id, TestHarness.Ct)).QuantityOnHand);
        var adjustment = await _harness.Db.InventoryMovements.AsNoTracking()
            .SingleAsync(m => m.ReferenceType == MovementReference.InventoryAuditType, TestHarness.Ct);
        Assert.Equal((InventoryMovementType.AdjustmentDecrease, -3m, counted.Folio), (adjustment.MovementType, adjustment.Quantity, adjustment.DocumentFolio));
    }

    [Fact]
    public async Task Office_supply_audit_adjusts_the_counted_stock_and_the_total()
    {
        await _harness.EnsureWarehouseAsync(1);
        var supplies = new OfficeSupplyService(_harness.Db, _harness.Clock, _harness.User);
        var paper = await supplies.UpsertAsync(null, new UpsertOfficeSupplyRequest { Code = "PAP-500", Name = "Hojas carta" }, TestHarness.Ct);
        await supplies.MoveAsync(paper.Id, new OfficeSupplyMovementRequest { Type = "Entry", Quantity = 12m, WarehouseId = 1 }, TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        var order = await Audits.CreateAsync(new CreateAuditOrderRequest
        {
            WarehouseId = 1, Type = AuditOrderTypes.OfficeSupply, Title = "Insumos del mes", ScheduledDate = TestHarness.NowUtc,
        }, TestHarness.Ct);
        var counting = await Audits.StartAsync(order.Id, TestHarness.Ct);
        await Audits.SaveCountsAsync(order.Id, new SaveAuditCountsRequest
        {
            Lines = [new SaveAuditCountLine { LineId = counting.Lines![0].Id, CountedQuantity = 10m }],
        }, TestHarness.Ct);
        await Audits.SubmitAsync(order.Id, TestHarness.Ct);

        _harness.ActAs(AppRoles.IT, "it-1");
        await Audits.CloseAsync(order.Id, new CloseAuditOrderRequest { ApplyAdjustments = true }, TestHarness.Ct);

        var after = Assert.Single(await supplies.ListAsync(null, false, TestHarness.Ct));
        Assert.Equal((10m, 10m), (after.Quantity, after.Stocks![0].Quantity));
        Assert.Equal("OfficeSupply", (await _harness.Db.InventoryFindings.AsNoTracking().SingleAsync(TestHarness.Ct)).Scope);
    }

    [Fact]
    public async Task Reminders_are_sent_once_before_the_date_and_daily_when_overdue()
    {
        var (cement, _) = await StockAsync();
        var upcoming = await Audits.CreateAsync(new CreateAuditOrderRequest
        {
            WarehouseId = 1, Type = AuditOrderTypes.Cycle, Title = "Mañana", MaterialIds = [cement.MaterialId], ScheduledDate = TestHarness.NowUtc.AddDays(1),
        }, TestHarness.Ct);
        var late = await CycleAsync(cement.MaterialId);
        var stored = await _harness.Db.InventoryAuditOrders.SingleAsync(item => item.Id == late.Id, TestHarness.Ct);
        stored.ScheduledDate = _harness.Clock.Today.AddDays(-2);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();
        _harness.Notifications.WarehouseNotifications.Clear();

        var first = await Audits.RunRemindersAsync(daysBefore: 1, TestHarness.Ct);
        Assert.Equal((1, 1), (first.Reminders, first.OverdueNotices));
        Assert.Contains(_harness.Notifications.WarehouseNotifications, item => item.Title.Contains(upcoming.Folio));
        Assert.Contains(_harness.Notifications.WarehouseNotifications, item => item.Title.Contains("vencida"));

        _harness.Db.ChangeTracker.Clear();
        var second = await Audits.RunRemindersAsync(daysBefore: 1, TestHarness.Ct);
        Assert.Equal((0, 0), (second.Reminders, second.OverdueNotices));
        Assert.True((await Audits.GetAsync(late.Id, TestHarness.Ct)).IsOverdue);
    }

    [Fact]
    public async Task Findings_report_groups_by_branch_and_inventory_and_resolution_needs_notes()
    {
        await _harness.EnsureWarehouseAsync(1);
        await _harness.EnsureWarehouseAsync(2);
        await Findings.CreateAsync(new CreateInventoryFindingRequest { WarehouseId = 1, Scope = "Inventory", Severity = "High", Title = "Tarima dañada", Description = "Se encontró dañada" }, TestHarness.Ct);
        await Findings.CreateAsync(new CreateInventoryFindingRequest { WarehouseId = 1, Scope = "OfficeSupply", Severity = "Low", Title = "Papel húmedo", Description = "Bodega con goteras" }, TestHarness.Ct);
        var other = await Findings.CreateAsync(new CreateInventoryFindingRequest { WarehouseId = 2, Scope = "Inventory", Severity = "Medium", Title = "Etiqueta errónea", Description = "Clave cambiada" }, TestHarness.Ct);

        await Assert.ThrowsAsync<BadRequestException>(() => Findings.UpdateAsync(other.Id, new UpdateInventoryFindingRequest { Status = "Resolved" }, TestHarness.Ct));
        var resolved = await Findings.UpdateAsync(other.Id, new UpdateInventoryFindingRequest
        {
            Status = "Resolved", ResolutionNotes = "Se reetiquetó el rack", FollowUpNote = "Revisado en piso",
        }, TestHarness.Ct);
        Assert.Equal(("Resuelto", "auditor-1"), (resolved.StatusLabel, resolved.ResolvedByUserId));
        Assert.Contains("Revisado en piso", resolved.Description);

        var report = await Findings.ReportAsync(null, new InventoryFindingFilter(), TestHarness.Ct);
        Assert.Equal((3, 2), (report.Total, report.Open));
        Assert.Equal([(1, "Inventory", 1, 1), (1, "OfficeSupply", 1, 0), (2, "Inventory", 1, 0)],
            report.Rows.OrderBy(row => row.WarehouseId).ThenBy(row => row.Scope).Select(row => (row.WarehouseId, row.Scope, row.Total, row.High)));

        var onlyBranch = await Findings.ReportAsync([2], new InventoryFindingFilter(), TestHarness.Ct);
        Assert.Equal(1, onlyBranch.Total);
        Assert.Equal("PK", System.Text.Encoding.ASCII.GetString(InventoryFindingService.ToXlsx(report), 0, 2));
    }
}
