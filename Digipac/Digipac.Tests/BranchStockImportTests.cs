using System.Text;
using Digipac.DTOs;
using Digipac.Models;
using Digipac.Services;
using Digipac.Services.Imports;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests;

/// <summary>Etapa 6: carga masiva de sucursales e inventarios de otras sucursales, todo o nada con «Validar» previo.</summary>
public sealed class BranchStockImportTests : IDisposable
{
    private readonly TestHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    private BranchImportService Branches => new(_harness.Db, _harness.User, NullLogger<BranchImportService>.Instance);
    private StockImportService Stock => new(_harness.Db, _harness.User, _harness.Posting, _harness.Clock, NullLogger<StockImportService>.Instance);

    private static MemoryStream Csv(params string[] lines) => new(Encoding.UTF8.GetBytes(string.Join("\r\n", lines)));

    private const string BranchHeader = "Clave,Nombre,Tipo,Prefijo,Direccion,Ciudad,Estado,CP,Latitud,Longitud,SerieFiscal,AlmacenPrincipal,Activo";

    [Fact]
    public async Task Branch_import_validates_first_and_links_the_main_warehouse_from_the_same_file()
    {
        string[] file =
        [
            BranchHeader,
            "SUC-NTE,Sucursal Norte,Sucursal,NTE,Calle 60 #500 Centro,Mérida,Yucatán,97000,21.0450,-89.6250,NTE,SUC-NTE-ALM,Sí",
            "SUC-NTE-ALM,Almacén Sucursal Norte,Almacén,NTEA,Calle 60 #500 Centro,Mérida,Yucatán,97000,21.0451,-89.6251,,,Sí",
        ];

        var check = await Branches.ImportAsync(Csv(file), "sucursales.csv", dryRun: true, TestHarness.Ct);
        Assert.Equal((false, 0, 2), (check.Applied, check.ErrorCount, check.Created));
        Assert.Empty(await _harness.Db.Warehouses.ToListAsync(TestHarness.Ct));

        var applied = await Branches.ImportAsync(Csv(file), "sucursales.csv", dryRun: false, TestHarness.Ct);
        Assert.True(applied.Applied);
        var branch = await _harness.Db.Warehouses.AsNoTracking().SingleAsync(item => item.Code == "SUC-NTE", TestHarness.Ct);
        var main = await _harness.Db.Warehouses.AsNoTracking().SingleAsync(item => item.Code == "SUC-NTE-ALM", TestHarness.Ct);
        Assert.Equal((WarehouseTypes.Branch, "NTE", main.Id, "NTE"), (branch.Type, branch.FolioPrefix, branch.MainWarehouseId, branch.InvoiceSerie));
        Assert.Equal((WarehouseTypes.Warehouse, "NTEA"), (main.Type, main.FolioPrefix));

        var again = await Branches.ImportAsync(Csv(file), "sucursales.csv", dryRun: false, TestHarness.Ct);
        Assert.Equal((0, 0, 2), (again.Created, again.Updated, again.Unchanged));
    }

    [Fact]
    public async Task Branch_import_rejects_duplicate_prefixes_and_missing_coordinates_without_saving()
    {
        await _harness.EnsureWarehouseAsync(1); // ALM1 → prefijo ALM
        var report = await Branches.ImportAsync(Csv(
            BranchHeader,
            "SUC-ORI,Sucursal Oriente,Sucursal,ALM,Calle 50 #100 Vergel,Mérida,Yucatán,97173,,,ORI,,Sí"), "sucursales.csv", dryRun: false, TestHarness.Ct);

        Assert.False(report.Applied);
        Assert.Contains(report.Errors, error => error.Column == "Prefijo");
        Assert.Contains(report.Errors, error => error.Column == "Latitud");
        Assert.False(await _harness.Db.Warehouses.AnyAsync(item => item.Code == "SUC-ORI", TestHarness.Ct));
    }

    [Fact]
    public async Task Stock_import_adjusts_only_the_counted_difference_for_materials_and_department_supplies()
    {
        var stock = await _harness.AddStockAsync(onHand: 50m, reservedForOrder: 5m, orderId: 77);
        var material = await _harness.Db.Materials.AsNoTracking().SingleAsync(item => item.Id == stock.MaterialId, TestHarness.Ct);
        _harness.Db.AuthUsers.Add(new AuthUser { Id = "m-1", Username = "recepcion", Role = "Sales", WarehouseId = 1, IsActive = true });
        _harness.Db.OfficeSupplies.Add(new OfficeSupply { Code = "PAP-500", Name = "Hojas carta", IsActive = true });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        var department = await new DepartmentSupplyService(_harness.Db, _harness.User, _harness.Notifications)
            .SaveAsync(null, new SaveDepartmentRequest { Code = "REC", Name = "Recepción", WarehouseId = 1, ManagerUserId = "m-1" }, TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        string[] file =
        [
            "Almacen,Tipo,Clave,Departamento,Cantidad,CostoUnitario,Notas",
            $"ALM,Material,{material.SourceKey},,42,,Conteo inicial",
            "ALM,Insumo,PAP-500,,30,,Bodega",
            "ALM,Insumo,PAP-500,REC,4,,Recepción",
        ];

        var check = await Stock.ImportAsync(Csv(file), "inventario.csv", dryRun: true, null, TestHarness.Ct);
        Assert.Equal((0, false), (check.ErrorCount, check.Applied));
        Assert.Equal(50m, (await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(TestHarness.Ct)).QuantityOnHand);

        var applied = await Stock.ImportAsync(Csv(file), "inventario.csv", dryRun: false, null, TestHarness.Ct);
        Assert.True(applied.Applied);
        Assert.Equal(42m, (await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(TestHarness.Ct)).QuantityOnHand);
        var adjustment = await _harness.Db.InventoryMovements.AsNoTracking().SingleAsync(item => item.ReferenceType == StockImportService.ReferenceType, TestHarness.Ct);
        Assert.Equal((InventoryMovementType.AdjustmentDecrease, -8m), (adjustment.MovementType, adjustment.Quantity));

        var rows = await _harness.Db.OfficeSupplyStocks.AsNoTracking().OrderBy(item => item.DepartmentId).ToListAsync(TestHarness.Ct);
        Assert.Equal([((int?)null, 30m), ((int?)department.Id, 4m)], rows.Select(item => (item.DepartmentId, item.Quantity)));
        Assert.Equal(34m, (await _harness.Db.OfficeSupplies.AsNoTracking().SingleAsync(TestHarness.Ct)).Quantity);
    }

    [Fact]
    public async Task Stock_import_refuses_below_reserved_and_foreign_branches()
    {
        var stock = await _harness.AddStockAsync(onHand: 20m, reservedForOrder: 10m, orderId: 5);
        var material = await _harness.Db.Materials.AsNoTracking().SingleAsync(item => item.Id == stock.MaterialId, TestHarness.Ct);
        await _harness.EnsureWarehouseAsync(2);
        _harness.Db.ChangeTracker.Clear();

        var below = await Stock.ImportAsync(Csv("Almacen,Clave,Cantidad", $"ALM,{material.SourceKey},6"), "inventario.csv", dryRun: false, null, TestHarness.Ct);
        Assert.False(below.Applied);
        Assert.Contains(below.Errors, error => error.Column == "Cantidad" && error.Message.Contains("apartado"));

        var foreign = await Stock.ImportAsync(Csv("Almacen,Clave,Cantidad", $"ALM2,{material.SourceKey},6"), "inventario.csv", dryRun: true, [1], TestHarness.Ct);
        Assert.Contains(foreign.Errors, error => error.Column == "Almacen");
        Assert.Equal(20m, (await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(TestHarness.Ct)).QuantityOnHand);
    }

    [Fact]
    public void Templates_are_generated_for_both_kinds()
    {
        Assert.Equal("PK", Encoding.ASCII.GetString(BranchImportService.TemplateXlsx(), 0, 2));
        Assert.Equal("PK", Encoding.ASCII.GetString(StockImportService.TemplateXlsx(), 0, 2));
        Assert.StartsWith("﻿Almacen,Tipo,Clave", StockImportService.TemplateCsv());
    }
}
