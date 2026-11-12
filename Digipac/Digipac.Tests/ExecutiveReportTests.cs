using System.ComponentModel.DataAnnotations;
using Digipac.Controllers;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Reports;
using Digipac.Tests.TestSupport;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Tests;

public sealed class ExecutiveReportTests : IDisposable
{
    private readonly TestHarness _h = new(AppRoles.IT, "it-admin");
    private static readonly DateTime InPeriod = TestHarness.NowUtc.AddDays(-5);
    private static readonly DateTime InPrevious = TestHarness.NowUtc.AddDays(-40);

    public void Dispose() => _h.Dispose();

    private ExecutiveReportService Service => new(_h.Db, _h.Clock, _h.User);

    private static ReportKpi Kpi(ExecutiveReport report, string key) => report.Kpis.Single(k => k.Key == key);

    [Fact]
    public async Task Periodo_por_omision_son_30_dias_y_compara_contra_el_anterior_de_igual_duracion()
    {
        var report = await Service.BuildAsync(ReportAreas.It, null, null, TestHarness.Ct);

        Assert.Equal(new DateTime(2026, 10, 10), report.Header.PeriodStart);
        Assert.Equal(new DateTime(2026, 11, 8), report.Header.PeriodEnd);
        Assert.Equal(new DateTime(2026, 9, 10), report.Header.PreviousStart);
        Assert.Equal(new DateTime(2026, 10, 9), report.Header.PreviousEnd);
        Assert.StartsWith("RPT-IT-", report.Header.ReportId);
        Assert.Equal("it-admin", report.Header.GeneratedBy);
    }

    [Fact]
    public async Task Reporte_de_IT_calcula_volumen_resolucion_tiempo_y_carga_por_tecnico()
    {
        _h.Db.AuthUsers.Add(new AuthUser { Id = "u-tech", Username = "tecnico1", PasswordHash = "x", Role = AppRoles.IT });
        _h.Db.Tickets.AddRange(
            new Ticket { TicketCode = "TCK-1", Title = "Impresora", Description = "d", Status = TicketStatus.Resolved,
                         CreatedAtUtc = InPeriod, ResolvedAtUtc = InPeriod.AddHours(4) },
            new Ticket { TicketCode = "TCK-2", Title = "Caída de red", Description = "d", Status = TicketStatus.InProgress,
                         Priority = TicketPriority.Critical, AssignedToUserId = "u-tech", CreatedAtUtc = InPeriod },
            new Ticket { TicketCode = "TCK-3", Title = "Acceso", Description = "d", Status = TicketStatus.New, CreatedAtUtc = InPeriod },
            new Ticket { TicketCode = "TCK-0", Title = "Anterior", Description = "d", Status = TicketStatus.Closed,
                         CreatedAtUtc = InPrevious, ResolvedAtUtc = InPrevious.AddHours(10) });
        await _h.Db.SaveChangesAsync(TestHarness.Ct);

        var report = await Service.BuildAsync(ReportAreas.It, null, null, TestHarness.Ct);

        var total = Kpi(report, "tickets_total");
        Assert.Equal(3, total.Value);
        Assert.Equal(1, total.Previous);
        Assert.Equal(200m, total.ChangePercent);
        Assert.Equal(2, Kpi(report, "tickets_active").Value);
        Assert.Equal(33.3m, Kpi(report, "resolution_rate").Value);
        Assert.Equal(4m, Kpi(report, "mttr_hours").Value);
        Assert.Equal(10m, Kpi(report, "mttr_hours").Previous);
        Assert.Equal(1, Kpi(report, "critical_open").Value);

        var workload = report.Tables.Single(t => t.Title == "Carga de trabajo por técnico");
        Assert.Contains(workload.Rows, row => row[0] == "tecnico1" && row[2] == "1");
        var pending = report.Tables.Single(t => t.Title.StartsWith("Incidencias pendientes"));
        Assert.Equal("TCK-2", pending.Rows[0][0]);
    }

    [Fact]
    public async Task Reporte_de_ventas_calcula_ingresos_crecimiento_ticket_cobranza_y_no_inventa_prospectos()
    {
        await _h.EnsureWarehouseAsync();
        _h.Db.DeliveryOrders.AddRange(
            Sale(1000m, 1000m, SalesPaymentStatus.Paid, InPeriod),
            Sale(500m, 200m, SalesPaymentStatus.Partial, InPeriod),
            Sale(300m, 0m, SalesPaymentStatus.Pending, InPeriod, OrderStatus.Cancelled),
            Sale(750m, 750m, SalesPaymentStatus.Paid, InPrevious));
        await _h.Db.SaveChangesAsync(TestHarness.Ct);

        var report = await Service.BuildAsync(ReportAreas.Sales, null, null, TestHarness.Ct);

        var revenue = Kpi(report, "revenue");
        Assert.Equal(1500m, revenue.Value);
        Assert.Equal(750m, revenue.Previous);
        Assert.Equal(100m, revenue.ChangePercent);
        Assert.Equal(750m, Kpi(report, "avg_ticket").Value);
        Assert.Equal(66.7m, Kpi(report, "close_rate").Value);
        Assert.Equal(300m, Kpi(report, "receivable").Value);
        Assert.Null(Kpi(report, "lead_conversion").Value);
        Assert.Contains("No disponible", Kpi(report, "lead_conversion").Note);

        var branches = report.Tables.Single(t => t.Title == "Ventas por sucursal");
        Assert.Equal("Almacén 1", branches.Rows.Single()[0]);
    }

    [Fact]
    public async Task Reporte_de_logistica_valora_inventario_alerta_stock_bajo_y_traza_traspasos()
    {
        var stock = await _h.AddStockAsync(onHand: 10m);
        var material = await _h.Db.Materials.SingleAsync(m => m.Id == stock.MaterialId, TestHarness.Ct);
        material.ReorderPoint = 20m;
        _h.Db.WarehouseTransfers.Add(new WarehouseTransfer
        {
            Folio = "TR-000001", SourceWarehouseId = 1, DestinationWarehouseId = 1, RequestedByUserId = "u",
            Status = WarehouseTransferStatus.Requested, CreatedAtUtc = InPeriod,
        });
        await _h.Db.SaveChangesAsync(TestHarness.Ct);

        var report = await Service.BuildAsync(ReportAreas.Logistics, null, null, TestHarness.Ct);

        Assert.Equal(1000m, Kpi(report, "inventory_value").Value); // 10 × 100
        Assert.Equal(1, Kpi(report, "low_stock").Value);
        Assert.Equal(1, Kpi(report, "transfers").Value);
        Assert.Null(Kpi(report, "delivery_effectiveness").Value);
        var trace = report.Tables.Single(t => t.Title == "Trazabilidad de traspasos");
        Assert.Contains(trace.Rows, row => row[0] == "Solicitados" && row[1] == "1");
    }

    [Fact]
    public async Task Reporte_de_compras_mide_emision_surtido_pendientes_y_variacion_de_costos()
    {
        await _h.EnsureWarehouseAsync();
        _h.Db.PurchaseOrders.AddRange(
            Purchase("OC-1", PurchaseOrderStatus.Received, InPeriod, 10m, 10m, 12m),
            Purchase("OC-2", PurchaseOrderStatus.PendingApproval, InPeriod, 25m, 0m, 12m),
            Purchase("OC-0", PurchaseOrderStatus.Received, InPrevious, 10m, 10m, 10m));
        await _h.Db.SaveChangesAsync(TestHarness.Ct);

        var report = await Service.BuildAsync(ReportAreas.Purchasing, null, null, TestHarness.Ct);

        Assert.Equal(1, Kpi(report, "po_issued").Value);
        Assert.Equal(1, Kpi(report, "po_received").Value);
        Assert.Equal(100m, Kpi(report, "fill_rate").Value);
        Assert.Equal(1, Kpi(report, "pending_approval").Value);
        Assert.Equal(300m, Kpi(report, "pending_amount").Value);

        var costs = report.Tables.Single(t => t.Title == "Fluctuación de costos de materiales");
        Assert.Contains(costs.Rows, row => row[0] == "VAR-38" && row[^1] == "+20.0 %"); // 10 → 12
    }

    [Fact]
    public async Task Rango_invalido_o_area_desconocida_se_rechazan()
    {
        await Assert.ThrowsAsync<BadRequestException>(() =>
            Service.BuildAsync(ReportAreas.Sales, new DateTime(2026, 11, 8), new DateTime(2026, 11, 1), TestHarness.Ct));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            Service.BuildAsync(ReportAreas.Sales, new DateTime(2025, 1, 1), new DateTime(2026, 11, 1), TestHarness.Ct));
        await Assert.ThrowsAsync<NotFoundException>(() => Service.BuildAsync("finanzas", null, null, TestHarness.Ct));
    }

    [Fact]
    public void Variacion_sin_base_anterior_es_nula()
    {
        Assert.Null(ExecutiveReportService.Change(100m, 0m));
        Assert.Equal(-50m, ExecutiveReportService.Change(50m, 100m));
    }

    // ---- Almacenes georreferenciados
    [Fact]
    public async Task Almacen_guarda_ciudad_estado_cp_y_coordenadas_con_8_decimales()
    {
        var controller = new WarehousesController(_h.Db);
        var result = await controller.Create(new SaveWarehouseRequest
        {
            Code = "suc-cen", Name = "Sucursal Centro", Address = "Calle 60 502, Centro, 97000 Mérida, Yuc., México",
            City = " Mérida ", State = "Yucatán", PostalCode = "97000", Type = WarehouseTypes.Branch,
            Latitude = 20.9673701234m, Longitude = -89.5925863499m,
        }, TestHarness.Ct);

        var detail = Assert.IsType<WarehouseDetail>(Assert.IsType<CreatedAtActionResult>(result.Result).Value);
        Assert.Equal("SUC-CEN", detail.Code);
        Assert.Equal("Mérida", detail.City);
        Assert.Equal("Yucatán", detail.State);
        Assert.Equal("97000", detail.PostalCode);
        Assert.Equal(20.96737012m, detail.Latitude);
        Assert.Equal(-89.59258635m, detail.Longitude);
    }

    [Theory]
    [InlineData("97000", true)]
    [InlineData(null, true)]
    [InlineData("9700", false)]
    [InlineData("ABCDE", false)]
    public void Codigo_postal_debe_tener_5_digitos(string? postalCode, bool valid)
    {
        var request = new SaveWarehouseRequest { Code = "ALM", Name = "Almacén", Address = "Dirección larga", PostalCode = postalCode };
        var results = new List<ValidationResult>();
        Assert.Equal(valid, Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true));
    }

    private static DeliveryOrder Sale(decimal total, decimal paid, SalesPaymentStatus status, DateTime createdUtc, OrderStatus orderStatus = OrderStatus.Created) => new()
    {
        Customer = "Cliente", DeliveryAddress = "Dirección", Sector = "Centro", Status = orderStatus, CreatedAt = createdUtc,
        PaymentMethod = SalesPaymentMethod.Cash, PaymentStatus = status, Total = total, AmountPaid = paid, SalesWarehouseId = 1,
        RowVersion = TestHarness.NewVersion(),
    };

    private static PurchaseOrder Purchase(string folio, PurchaseOrderStatus status, DateTime createdUtc, decimal qty, decimal received, decimal unitCost) => new()
    {
        Folio = folio, Status = status, CreatedAtUtc = createdUtc, ApprovedAtUtc = status == PurchaseOrderStatus.PendingApproval ? null : createdUtc,
        CreatedByUserId = "u", DestinationWarehouseId = 1, TotalAmount = qty * unitCost,
        Lines = [new PurchaseOrderLine { LineNumber = 1, PartNumber = "VAR-38", Description = "Varilla 3/8", Quantity = qty, ReceivedQuantity = received, UnitCost = unitCost, TotalCost = qty * unitCost }],
    };
}
