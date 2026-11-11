using System.IO.Compression;
using System.Text;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using LOGAPI_CON.Services.Imports;
using LOGAPI_CON.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace LOGAPI_CON.Tests;

/// <summary>Material obsoleto: baja lógica reversible, bloqueada por compras abiertas.</summary>
public sealed class MaterialLifecycleTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.Inventory, "inv-1");
    private readonly MaterialLifecycleService _lifecycle;

    public MaterialLifecycleTests() =>
        _lifecycle = new MaterialLifecycleService(_harness.Db, _harness.User, _harness.Clock, NullLogger<MaterialLifecycleService>.Instance);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task Obsolete_hides_from_current_catalog_keeps_stock_and_can_be_reactivated()
    {
        var stock = await _harness.AddStockAsync(onHand: 12m);

        var obsolete = await _lifecycle.MarkObsoleteAsync(stock.MaterialId, "Proveedor descontinuó la línea", TestHarness.Ct);
        Assert.True(obsolete.IsObsolete);
        Assert.Equal("inv-1", obsolete.ObsoletedByUserId);
        Assert.Equal(TestHarness.NowUtc, obsolete.ObsoletedAtUtc);

        var current = await MaterialLifecycleService.Filter(_harness.Db.Materials, MaterialCatalogStatus.Current).CountAsync(TestHarness.Ct);
        var archived = await MaterialLifecycleService.Filter(_harness.Db.Materials, MaterialCatalogStatus.Obsolete).CountAsync(TestHarness.Ct);
        Assert.Equal(0, current);
        Assert.Equal(1, archived);
        Assert.Equal(12m, (await _harness.Db.WarehouseStocks.SingleAsync(TestHarness.Ct)).QuantityOnHand); // el historial no se toca

        var back = await _lifecycle.ReactivateAsync(stock.MaterialId, TestHarness.Ct);
        Assert.False(back.IsObsolete);
        Assert.Null(back.ObsoleteReason);
    }

    [Fact]
    public async Task Obsolete_requires_reason_and_rejects_double_marking()
    {
        var stock = await _harness.AddStockAsync(onHand: 0m);

        await Assert.ThrowsAsync<BadRequestException>(() => _lifecycle.MarkObsoleteAsync(stock.MaterialId, "  ", TestHarness.Ct));
        await _lifecycle.MarkObsoleteAsync(stock.MaterialId, "Ya no se fabrica", TestHarness.Ct);
        await Assert.ThrowsAsync<ConflictException>(() => _lifecycle.MarkObsoleteAsync(stock.MaterialId, "Ya no se fabrica", TestHarness.Ct));
        await Assert.ThrowsAsync<NotFoundException>(() => _lifecycle.ReactivateAsync(999, TestHarness.Ct));
    }

    [Fact]
    public async Task Obsolete_is_blocked_while_a_purchase_is_open()
    {
        var stock = await _harness.AddStockAsync(onHand: 0m);
        var supplier = new Supplier { SupplierCode = "PRV-1", LegalName = "Cementos del Golfo", IsActive = true };
        _harness.Db.Suppliers.Add(supplier);
        _harness.Db.PurchaseOrders.Add(new PurchaseOrder
        {
            Folio = "OC-000001", Supplier = supplier, DestinationWarehouseId = 1, Status = PurchaseOrderStatus.Approved, CreatedByUserId = "u",
            Lines = [new PurchaseOrderLine { LineNumber = 1, MaterialId = stock.MaterialId, PartNumber = "CEM-50", Description = "Cemento", Quantity = 10m }],
        });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _lifecycle.MarkObsoleteAsync(stock.MaterialId, "Se deja de manejar", TestHarness.Ct));
        Assert.Contains("OC-000001", error.Message);
    }
}

/// <summary>Lector de .csv / .xlsx.</summary>
public sealed class SpreadsheetReaderTests
{
    [Fact]
    public void Csv_detects_semicolon_quotes_bom_and_skips_blank_rows()
    {
        var csv = "﻿Clave;Descripción;Costo\r\nCEM-50;\"Cemento \"\"gris\"\"; 50 kg\";185,50\r\n;;\r\nVAR-3/8;Varilla 3/8;98.4\r\n";
        var table = SpreadsheetReader.Read(new MemoryStream(Encoding.UTF8.GetBytes(csv)), "catalogo.csv");

        Assert.Equal(["clave", "descripcion", "costo"], table.Headers);
        Assert.Equal(2, table.Rows.Count);
        Assert.Equal("Cemento \"gris\"; 50 kg", table.Rows[0].Cells[1]);
        Assert.Equal(2, table.Rows[0].RowNumber);
        Assert.Equal(4, table.Rows[1].RowNumber); // conserva el número real de fila
        Assert.Equal(1, table.Column("Descripcion", "description"));
    }

    [Fact]
    public void Xlsx_reads_shared_and_inline_strings_with_sparse_cells()
    {
        var table = SpreadsheetReader.Read(BuildXlsx(), "precios.xlsx");

        Assert.Equal(["clave", "precio"], table.Headers);
        var row = Assert.Single(table.Rows);
        Assert.Equal(3, row.RowNumber); // la fila 2 vacía se respeta
        Assert.Equal(["CEM-50", "219.5"], row.Cells);
    }

    [Theory]
    [InlineData("catalogo.xls")]
    [InlineData("catalogo.txt")]
    public void Rejects_unsupported_extensions(string name)
    {
        Assert.Throws<BadRequestException>(() => SpreadsheetReader.Read(new MemoryStream([1, 2, 3]), name));
    }

    [Fact]
    public void Rejects_corrupt_xlsx_and_header_only_files()
    {
        Assert.Throws<BadRequestException>(() => SpreadsheetReader.Read(new MemoryStream(Encoding.UTF8.GetBytes("no es zip")), "x.xlsx"));
        Assert.Throws<BadRequestException>(() => SpreadsheetReader.Read(new MemoryStream(Encoding.UTF8.GetBytes("Clave,Precio\r\n")), "x.csv"));
    }

    [Theory]
    [InlineData("1234.5", 1234.5)]
    [InlineData("1,234.5", 1234.5)]
    [InlineData("1234,5", 1234.5)]
    [InlineData("$ 99", 99)]
    [InlineData("1.234,5", 1234.5)]
    [InlineData("1,234", 1234)]
    [InlineData("185,50", 185.5)]
    public void Parses_decimals_in_both_notations(string text, double expected)
    {
        Assert.True(SpreadsheetReader.TryParseDecimal(text, out var value));
        Assert.Equal((decimal)expected, value);
    }

    private static MemoryStream BuildXlsx()
    {
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            void Entry(string name, string xml)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name).Open());
                writer.Write(xml);
            }

            Entry("xl/sharedStrings.xml",
                "<sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><si><t>Clave</t></si><si><t>Precio</t></si><si><t>CEM-50</t></si></sst>");
            Entry("xl/worksheets/sheet1.xml",
                "<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>" +
                "<row r=\"1\"><c r=\"A1\" t=\"s\"><v>0</v></c><c r=\"B1\" t=\"inlineStr\"><is><t>Precio</t></is></c></row>" +
                "<row r=\"3\"><c r=\"A3\" t=\"s\"><v>2</v></c><c r=\"B3\"><v>219.5</v></c></row>" +
                "</sheetData></worksheet>");
        }

        stream.Position = 0;
        return stream;
    }
}

/// <summary>Carga masiva de catálogo y de listas de precios.</summary>
public sealed class BulkImportTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.IT, "it-1");

    public void Dispose() => _harness.Dispose();

    private MaterialCatalogImportService Materials => new(_harness.Db, _harness.Clock, NullLogger<MaterialCatalogImportService>.Instance);
    private PriceListImportService PriceLists => new(_harness.Db, _harness.User, _harness.Clock, NullLogger<PriceListImportService>.Instance);

    private static MemoryStream Csv(string text) => new(Encoding.UTF8.GetBytes(text));

    [Fact]
    public async Task Catalog_import_creates_and_updates_only_provided_columns()
    {
        var existing = await _harness.AddStockAsync(onHand: 0m);
        var key = (await _harness.Db.Materials.SingleAsync(TestHarness.Ct)).SourceKey;

        var csv = "Clave,Descripcion,Grupo,Unidad,Costo,Minimo,Maximo,Comprable\r\n" +
                  "NUEVO-1,Block hueco 15x20x40,Blocks,PZA,12.5,100,1000,Si\r\n" +
                  $"{key},,,,111,,,\r\n";

        var report = await Materials.ImportAsync(Csv(csv), "catalogo.csv", dryRun: false, TestHarness.Ct);

        Assert.True(report.Applied);
        Assert.Equal((1, 1, 0, 0), (report.Created, report.Updated, report.Unchanged, report.ErrorCount));

        _harness.Db.ChangeTracker.Clear();
        var created = await _harness.Db.Materials.SingleAsync(item => item.SourceKey == "NUEVO-1", TestHarness.Ct);
        Assert.Equal((12.5m, 100m, 1000m, true), (created.UnitCost, created.MinimumStock, created.MaximumStock, created.IsPurchasable));

        var updated = await _harness.Db.Materials.SingleAsync(item => item.Id == existing.MaterialId, TestHarness.Ct);
        Assert.Equal(111m, updated.UnitCost);
        Assert.Equal("Cemento gris 50 kg", updated.Description); // la celda vacía conserva el dato
    }

    [Fact]
    public async Task Catalog_import_is_all_or_nothing_and_reports_each_error()
    {
        var csv = "Clave,Descripcion,Grupo,Unidad,Costo,IVA,Comprable\r\n" +
                  "OK-1,Arena,Agregados,M3,350,16,Si\r\n" +
                  "MAL-1,Grava,Agregados,M3,abc,16,Si\r\n" +
                  "MAL-2,Polvo,Agregados,M3,10,120,Quizas\r\n" +
                  "OK-1,Repetido,Agregados,M3,1,16,Si\r\n";

        var report = await Materials.ImportAsync(Csv(csv), "catalogo.csv", dryRun: false, TestHarness.Ct);

        Assert.False(report.Applied);
        Assert.Equal(0, await _harness.Db.Materials.CountAsync(TestHarness.Ct)); // nada se guardó
        Assert.Contains(report.Errors, error => error is { Row: 3, Column: "Costo" });
        Assert.Contains(report.Errors, error => error is { Row: 4, Column: "IVA" });
        Assert.Contains(report.Errors, error => error is { Row: 4, Column: "Comprable" });
        Assert.Contains(report.Errors, error => error is { Row: 5, Column: "Clave" });
    }

    [Fact]
    public async Task Catalog_import_requires_description_group_and_unit_for_new_materials()
    {
        var report = await Materials.ImportAsync(Csv("Clave,Descripcion,Grupo,Unidad\r\nX-9,,Cales,\r\n"), "c.csv", dryRun: false, TestHarness.Ct);

        Assert.False(report.Applied);
        Assert.Contains(report.Errors, error => error.Column == "Descripcion");
        Assert.Contains(report.Errors, error => error.Column == "Unidad");
    }

    [Fact]
    public async Task Catalog_dry_run_validates_without_saving()
    {
        var report = await Materials.ImportAsync(Csv("Clave,Descripcion,Grupo,Unidad\r\nX-1,Cal,Cales,BULTO\r\n"), "c.csv", dryRun: true, TestHarness.Ct);

        Assert.True(report.DryRun);
        Assert.False(report.Applied);
        Assert.Equal(1, report.Created);
        Assert.Equal(0, await _harness.Db.Materials.CountAsync(TestHarness.Ct));
    }

    [Fact]
    public async Task Catalog_import_requires_key_column()
    {
        await Assert.ThrowsAsync<BadRequestException>(() =>
            Materials.ImportAsync(Csv("Descripcion\r\nArena\r\n"), "c.csv", dryRun: false, TestHarness.Ct));
    }

    [Fact]
    public async Task Price_list_import_creates_list_with_volume_tiers_and_updates_prices()
    {
        await _harness.AddStockAsync(onHand: 0m);
        var key = (await _harness.Db.Materials.SingleAsync(TestHarness.Ct)).SourceKey;

        var first = $"ListaClave,ListaNombre,ClaveMaterial,Precio,CantidadMinima\r\nmayoreo,Lista de mayoreo,{key},219,1\r\nmayoreo,Lista de mayoreo,{key},205.5,100\r\n";
        var report = await PriceLists.ImportAsync(Csv(first), "precios.csv", dryRun: false, TestHarness.Ct);
        Assert.True(report.Applied);
        Assert.Equal(2, report.Created);

        _harness.Db.ChangeTracker.Clear();
        var list = await _harness.Db.PriceLists.Include(item => item.Items).SingleAsync(TestHarness.Ct);
        Assert.Equal("MAYOREO", list.Code);
        Assert.Equal([1m, 100m], list.Items.OrderBy(item => item.MinQuantity).Select(item => item.MinQuantity).ToArray());

        var second = $"ListaClave,ClaveMaterial,Precio,CantidadMinima\r\nMAYOREO,{key},199.9,100\r\nMAYOREO,{key},219,1\r\n";
        var update = await PriceLists.ImportAsync(Csv(second), "precios.csv", dryRun: false, TestHarness.Ct);
        Assert.Equal((0, 1, 1), (update.Created, update.Updated, update.Unchanged));
    }

    [Fact]
    public async Task Price_list_import_rejects_unknown_or_obsolete_materials_and_bad_tiers()
    {
        await _harness.AddStockAsync(onHand: 0m);
        var material = await _harness.Db.Materials.SingleAsync(TestHarness.Ct);
        material.IsObsolete = true;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var csv = "ListaClave,ListaNombre,ClaveMaterial,Precio,CantidadMinima\r\n" +
                  $"GENERAL,Lista general,{material.SourceKey},10,1\r\n" +
                  "GENERAL,Lista general,NO-EXISTE,10,1\r\n" +
                  $"SINNOMBRE,,{material.SourceKey},10,0\r\n";

        var report = await PriceLists.ImportAsync(Csv(csv), "precios.csv", dryRun: false, TestHarness.Ct);

        Assert.False(report.Applied);
        Assert.Contains(report.Errors, error => error.Row == 2 && error.Message.Contains("obsoleto"));
        Assert.Contains(report.Errors, error => error is { Row: 3, Column: "ClaveMaterial" });
        Assert.Contains(report.Errors, error => error is { Row: 4, Column: "CantidadMinima" });
        Assert.Equal(0, await _harness.Db.PriceLists.CountAsync(TestHarness.Ct));
    }
}

/// <summary>Compras: solicitud → proveedor → OC → aprobación → recepción parcial, y cancelación.</summary>
public sealed class PurchaseRequestFlowTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.Purchasing, "buyer-1");
    private readonly PurchaseOrderService _purchases;

    public PurchaseRequestFlowTests() =>
        _purchases = new PurchaseOrderService(_harness.Db, _harness.User, _harness.Posting, _harness.Reservations);

    public void Dispose() => _harness.Dispose();

    private async Task<(int MaterialId, int SupplierId)> SeedAsync(bool purchasable = true)
    {
        var stock = await _harness.AddStockAsync(onHand: 0m);
        var material = await _harness.Db.Materials.SingleAsync(item => item.Id == stock.MaterialId, TestHarness.Ct);
        material.IsPurchasable = purchasable;
        var supplier = new Supplier { SupplierCode = "PRV-1", LegalName = "Cementos del Golfo", IsActive = true };
        _harness.Db.Suppliers.Add(supplier);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();
        return (material.Id, supplier.Id);
    }

    private Task<PurchaseOrderResponse> CreateRequestAsync(int materialId, int? supplierId = null, decimal quantity = 10m) =>
        _purchases.CreateRequestAsync(new CreatePurchaseRequestRequest
        {
            DestinationWarehouseId = 1,
            SupplierId = supplierId,
            Notes = "Reposición de temporada",
            Lines = [new PurchaseRequestLineRequest { MaterialId = materialId, Quantity = quantity }],
        }, TestHarness.Ct);

    [Fact]
    public async Task Full_flow_from_request_to_partial_and_total_receipt()
    {
        var (materialId, supplierId) = await SeedAsync();

        var request = await CreateRequestAsync(materialId);
        Assert.StartsWith("SOL-", request.Folio);
        Assert.Equal("Draft", request.Status);
        Assert.Null(request.SupplierId);
        Assert.Equal(1000m, request.TotalAmount); // costo de catálogo 100 × 10
        Assert.Contains(PurchaseActions.Convert, request.AvailableActions!);

        // Sin proveedor no se convierte.
        await Assert.ThrowsAsync<BusinessRuleException>(() => _purchases.ConvertToOrderAsync(request.Id, TestHarness.Ct));
        // Una solicitud no se aprueba directamente.
        await Assert.ThrowsAsync<ConflictException>(() => _purchases.ApproveAsync(request.Id, TestHarness.Ct));

        var linked = await _purchases.LinkSupplierAsync(request.Id, supplierId, TestHarness.Ct);
        Assert.Equal("Cementos del Golfo", linked.SupplierName);

        var order = await _purchases.ConvertToOrderAsync(request.Id, TestHarness.Ct);
        Assert.StartsWith("OC-", order.Folio);
        Assert.Equal(request.Folio, order.RequestFolio);
        Assert.Equal("PendingApproval", order.Status);

        var approved = await _purchases.ApproveAsync(order.Id, TestHarness.Ct);
        Assert.Equal("Approved", approved.Status);

        var lineId = approved.Lines.Single().Id;
        var partial = await _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 4m }],
        }, TestHarness.Ct);
        Assert.Equal("PartiallyReceived", partial.Status);
        Assert.Equal(6m, partial.Lines.Single().PendingQuantity);
        Assert.DoesNotContain(PurchaseActions.Cancel, partial.AvailableActions!);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest
        {
            Lines = [new ReceivePurchaseLineRequest { LineId = lineId, Quantity = 7m }],
        }, TestHarness.Ct));

        var done = await _purchases.ReceiveAsync(order.Id, new ReceivePurchaseOrderRequest(), TestHarness.Ct);
        Assert.Equal("Received", done.Status);

        var stock = await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(item => item.MaterialId == materialId, TestHarness.Ct);
        Assert.Equal(10m, stock.QuantityOnHand);
        await Assert.ThrowsAsync<ConflictException>(() => _purchases.CancelAsync(order.Id, "Ya no se necesita", TestHarness.Ct));
    }

    [Fact]
    public async Task Requests_reject_obsolete_or_non_purchasable_materials()
    {
        var (materialId, _) = await SeedAsync(purchasable: false);
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateRequestAsync(materialId));

        var material = await _harness.Db.Materials.SingleAsync(item => item.Id == materialId, TestHarness.Ct);
        material.IsPurchasable = true;
        material.IsObsolete = true;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateRequestAsync(materialId));
        Assert.Equal("purchase.material_obsolete", error.ErrorCode);
    }

    [Fact]
    public async Task Cancel_requires_reason_and_records_it()
    {
        var (materialId, supplierId) = await SeedAsync();
        var request = await CreateRequestAsync(materialId, supplierId);

        await Assert.ThrowsAsync<BadRequestException>(() => _purchases.CancelAsync(request.Id, "no", TestHarness.Ct));

        var cancelled = await _purchases.CancelAsync(request.Id, "Se compró por otro canal", TestHarness.Ct);
        Assert.Equal("Cancelled", cancelled.Status);
        Assert.Equal("Se compró por otro canal", cancelled.CancellationReason);
        Assert.Empty(cancelled.AvailableActions!);

        await Assert.ThrowsAsync<ConflictException>(() => _purchases.LinkSupplierAsync(request.Id, supplierId, TestHarness.Ct));
    }
}
