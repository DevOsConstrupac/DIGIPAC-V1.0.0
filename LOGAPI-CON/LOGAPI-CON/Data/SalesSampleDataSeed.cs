using LOGAPI_CON.Models;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Data;

/// <summary>
/// Datos iniciales para operar Ventas de principio a fin: almacenes, materiales vendibles con existencia
/// suficiente, clientes con celular, proveedores y una lista de precios general con escalas por volumen.
/// <para>
/// Es idempotente: identifica cada registro por su clave de negocio (código, SourceKey, RFC) y solo crea lo
/// que falta o corrige lo que impediría vender (material inactivo/obsoleto/no vendible, almacén inactivo,
/// existencia por debajo del mínimo de demostración). Nunca borra ni reduce datos existentes.
/// Se ejecuta al arrancar cuando <c>Database:SeedSampleData = true</c> (activado en Development).
/// </para>
/// </summary>
public static class SalesSampleDataSeed
{
    public const string SeedUserId = "system-seed";
    public const string PriceListCode = "LP-GENERAL";
    public const string MainWarehouseCode = "MTZ";
    public const string BranchWarehouseCode = "SUC-NTE";

    /// <summary>Cantidad desde la que aplica el precio por volumen.</summary>
    public const decimal VolumeFrom = 50m;

    private sealed record WarehouseSeed(string Code, string Name, string Address, string Type, decimal Lat, decimal Lng);

    private sealed record MaterialSeed(
        string SourceKey, string Description, string Group, string Brand, string Unit,
        decimal Cost, decimal Price, decimal WeightKg, decimal MainStock, decimal BranchStock, decimal VolumePrice);

    private sealed record PartySeed(string Code, string LegalName, string TaxId, string Contact, string Phone, string Email, string Address, string Sector);

    private static readonly WarehouseSeed[] Warehouses =
    [
        new(MainWarehouseCode, "Matriz Mérida", "Periférico Norte km 10, Mérida, Yucatán", WarehouseTypes.Warehouse, 21.043100m, -89.632400m),
        new(BranchWarehouseCode, "Sucursal Norte", "Calle 60 Norte #320, Mérida, Yucatán", WarehouseTypes.Branch, 21.010800m, -89.614500m),
    ];

    /// <summary>Precios sin IVA (16 %); existencia objetivo en Matriz y en Sucursal Norte.</summary>
    private static readonly MaterialSeed[] Materials =
    [
        new("SEED-CEM-GRIS-50", "Cemento gris CPC 30R bulto 50 kg", "Cementos", "Cemex", "BULTO", 185m, 245m, 50m, 400m, 150m, 232m),
        new("SEED-MORT-50", "Mortero bulto 50 kg", "Cementos", "Cemex", "BULTO", 140m, 189m, 50m, 300m, 100m, 179m),
        new("SEED-CAL-25", "Cal hidratada bulto 25 kg", "Cementos", "Calidra", "BULTO", 62m, 89m, 25m, 300m, 120m, 84m),
        new("SEED-VAR-38", "Varilla corrugada 3/8\" x 12 m", "Aceros", "DeAcero", "PZA", 128m, 168m, 6.7m, 800m, 250m, 160m),
        new("SEED-VAR-12", "Varilla corrugada 1/2\" x 12 m", "Aceros", "DeAcero", "PZA", 225m, 289m, 11.9m, 500m, 150m, 275m),
        new("SEED-ALAM-REC", "Alambre recocido calibre 16 (kg)", "Aceros", "DeAcero", "KG", 34m, 48m, 1m, 600m, 200m, 45m),
        new("SEED-BLOCK-15", "Block de concreto 15x20x40", "Blocks", "Construpac", "PZA", 11m, 16.5m, 12m, 5000m, 2000m, 15.5m),
        new("SEED-ARENA-M3", "Arena de río (m³)", "Agregados", "Construpac", "M3", 380m, 520m, 1500m, 80m, 30m, 495m),
        new("SEED-GRAVA-M3", "Grava 3/4\" (m³)", "Agregados", "Construpac", "M3", 410m, 560m, 1600m, 80m, 30m, 535m),
        new("SEED-PVC-4", "Tubo PVC sanitario 4\" x 6 m", "Plomería", "Amanco", "PZA", 210m, 285m, 5.4m, 200m, 60m, 270m),
    ];

    private static readonly PartySeed[] Customers =
    [
        new("CLI-0001", "Constructora del Sureste SA de CV", "CSU010101AB1", "Ing. Laura Pech", "9991234567", "compras@consureste.mx", "Calle 60 #500, Centro, Mérida", "Centro"),
        new("CLI-0002", "Edificaciones Yucatán SA de CV", "EYU020202CD2", "Arq. Mario Canché", "9997654321", "obra@edificayuc.mx", "Calle 21 #110, Col. Itzimná, Mérida", "Norte"),
        new("CLI-0003", "Público en general", "XAXX010101000", "Mostrador", "9990000000", "mostrador@construpac.mx", "Mostrador Matriz, Periférico Norte km 10", "Centro"),
    ];

    private static readonly PartySeed[] Suppliers =
    [
        new("PRV-0001", "Cementos y Agregados del Golfo SA de CV", "CAG030303EF3", "Ventas mayoreo", "9993001122", "ventas@cagolfo.mx", "", ""),
        new("PRV-0002", "Aceros Peninsulares SA de CV", "APE040404GH4", "Atención a distribuidores", "9993003344", "pedidos@acerospen.mx", "", ""),
    ];

    public static IReadOnlyList<string> MaterialKeys { get; } = Materials.Select(item => item.SourceKey).ToList();

    public static async Task ApplyAsync(AppDbContext db, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var warehouses = await SeedWarehousesAsync(db, cancellationToken);
        var materials = await SeedMaterialsAsync(db, nowUtc, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        await SeedStockAsync(db, warehouses, materials, nowUtc, cancellationToken);
        await SeedCustomersAsync(db, nowUtc, cancellationToken);
        await SeedSuppliersAsync(db, nowUtc, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        await SeedPriceListAsync(db, materials, nowUtc, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<Dictionary<string, Warehouse>> SeedWarehousesAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var codes = Warehouses.Select(item => item.Code).ToList();
        var existing = await db.Warehouses.Where(item => codes.Contains(item.Code)).ToDictionaryAsync(item => item.Code, cancellationToken);

        foreach (var seed in Warehouses)
        {
            if (existing.TryGetValue(seed.Code, out var warehouse))
            {
                warehouse.IsActive = true; // un almacén inactivo rechaza la venta (warehouse.invalid)
                continue;
            }

            warehouse = new Warehouse
            {
                Code = seed.Code, Name = seed.Name, Address = seed.Address, Type = seed.Type,
                Latitude = seed.Lat, Longitude = seed.Lng, IsActive = true,
            };
            db.Warehouses.Add(warehouse);
            existing[seed.Code] = warehouse;
        }

        return existing;
    }

    private static async Task<Dictionary<string, Material>> SeedMaterialsAsync(AppDbContext db, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var keys = MaterialKeys.ToList();
        var existing = await db.Materials.Where(item => keys.Contains(item.SourceKey)).ToDictionaryAsync(item => item.SourceKey, cancellationToken);

        foreach (var seed in Materials)
        {
            if (!existing.TryGetValue(seed.SourceKey, out var material))
            {
                material = new Material
                {
                    SourceKey = seed.SourceKey,
                    PartNumber = seed.SourceKey,
                    Group = seed.Group,
                    Brand = seed.Brand,
                    Description = seed.Description,
                    UnitOfMeasure = seed.Unit,
                    Currency = "MXN",
                    UnitCost = seed.Cost,
                    SuggestedPrice = seed.Price,
                    TaxRate = 16m,
                    WeightKg = seed.WeightKg,
                    MinimumStock = Math.Round(seed.MainStock * 0.1m, 0),
                    ReorderPoint = Math.Round(seed.MainStock * 0.2m, 0),
                    MaximumStock = seed.MainStock * 2,
                    CreatedAtUtc = nowUtc,
                };
                db.Materials.Add(material);
                existing[seed.SourceKey] = material;
            }

            // Banderas que exige la venta (SalesOrderService.PlanLineAsync): se corrigen aunque el material ya exista.
            material.IsActive = true;
            material.IsSellable = true;
            material.IsPurchasable = true;
            material.IsInventoryTracked = true;
            material.IsService = false;
            material.IsObsolete = false;
            material.ObsoletedAtUtc = null;
            material.ObsoletedByUserId = null;
            material.ObsoleteReason = null;
            if (material.SuggestedPrice <= 0) material.SuggestedPrice = seed.Price;
            if (material.WeightKg is null or <= 0) material.WeightKg = seed.WeightKg;
            material.UpdatedAtUtc = nowUtc;
        }

        return existing;
    }

    /// <summary>Completa lo disponible hasta el objetivo con un ajuste de entrada registrado en el kardex.</summary>
    private static async Task SeedStockAsync(
        AppDbContext db, Dictionary<string, Warehouse> warehouses, Dictionary<string, Material> materials, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var warehouseIds = warehouses.Values.Select(item => item.Id).ToList();
        var materialIds = materials.Values.Select(item => item.Id).ToList();
        var stocks = await db.WarehouseStocks
            .Where(item => warehouseIds.Contains(item.WarehouseId) && materialIds.Contains(item.MaterialId))
            .ToListAsync(cancellationToken);

        foreach (var seed in Materials)
        {
            var material = materials[seed.SourceKey];
            foreach (var (code, target) in new[] { (MainWarehouseCode, seed.MainStock), (BranchWarehouseCode, seed.BranchStock) })
            {
                var warehouseId = warehouses[code].Id;
                var stock = stocks.FirstOrDefault(item => item.WarehouseId == warehouseId && item.MaterialId == material.Id);
                if (stock is null)
                {
                    stock = new WarehouseStock
                    {
                        WarehouseId = warehouseId, MaterialId = material.Id, AverageUnitCost = seed.Cost,
                        UpdatedAtUtc = nowUtc, RowVersion = Guid.NewGuid().ToByteArray()[..8],
                    };
                    db.WarehouseStocks.Add(stock);
                    stocks.Add(stock);
                }

                var missing = target - stock.AvailableQuantity;
                if (missing <= 0) continue;

                var previous = stock.QuantityOnHand;
                stock.QuantityOnHand += missing;
                if (stock.AverageUnitCost <= 0) stock.AverageUnitCost = seed.Cost;
                stock.UpdatedAtUtc = nowUtc;

                db.InventoryMovements.Add(new InventoryMovement
                {
                    WarehouseId = warehouseId,
                    MaterialId = material.Id,
                    MovementType = InventoryMovementType.AdjustmentIncrease,
                    Quantity = missing,
                    UnitCost = stock.AverageUnitCost,
                    PreviousBalance = previous,
                    NewBalance = stock.QuantityOnHand,
                    ReferenceType = "Seed",
                    ReferenceId = "SalesSampleData",
                    UserId = SeedUserId,
                    Notes = "Existencia inicial de demostración para el flujo de ventas.",
                    CreatedAtUtc = nowUtc,
                });
            }
        }
    }

    private static async Task SeedCustomersAsync(AppDbContext db, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var codes = Customers.Select(item => item.Code).ToList();
        var existing = await db.Customers.Where(item => codes.Contains(item.CustomerCode)).ToDictionaryAsync(item => item.CustomerCode, cancellationToken);

        foreach (var seed in Customers)
        {
            if (existing.TryGetValue(seed.Code, out var customer))
            {
                customer.IsActive = true;
                if (string.IsNullOrWhiteSpace(customer.Phone)) customer.Phone = seed.Phone;
                continue;
            }

            db.Customers.Add(new Customer
            {
                CustomerCode = seed.Code, LegalName = seed.LegalName, TaxId = seed.TaxId, ContactName = seed.Contact,
                Phone = seed.Phone, Email = seed.Email, DefaultDeliveryAddress = seed.Address, DefaultSector = seed.Sector,
                IsActive = true, CreatedAtUtc = nowUtc, UpdatedAtUtc = nowUtc,
            });
        }
    }

    private static async Task SeedSuppliersAsync(AppDbContext db, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var codes = Suppliers.Select(item => item.Code).ToList();
        var taxIds = Suppliers.Select(item => item.TaxId).ToList();
        var existing = await db.Suppliers
            .Where(item => codes.Contains(item.SupplierCode) || taxIds.Contains(item.TaxId))
            .ToListAsync(cancellationToken);

        foreach (var seed in Suppliers)
        {
            var supplier = existing.FirstOrDefault(item => item.SupplierCode == seed.Code || item.TaxId == seed.TaxId);
            if (supplier is not null)
            {
                supplier.IsActive = true;
                continue;
            }

            db.Suppliers.Add(new Supplier
            {
                SupplierCode = seed.Code, LegalName = seed.LegalName, TaxId = seed.TaxId, ContactName = seed.Contact,
                Phone = seed.Phone, Email = seed.Email, IsActive = true, CreatedAtUtc = nowUtc,
            });
        }
    }

    /// <summary>Lista general (sin sucursal, cliente ni vigencia): precio base y escala por volumen.</summary>
    private static async Task SeedPriceListAsync(AppDbContext db, Dictionary<string, Material> materials, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var list = await db.PriceLists.Include(item => item.Items).FirstOrDefaultAsync(item => item.Code == PriceListCode, cancellationToken);
        if (list is null)
        {
            list = new PriceList
            {
                Code = PriceListCode,
                Name = "Lista general de mostrador",
                Description = "Precios base sin IVA para todas las sucursales, con descuento por volumen.",
                Currency = "MXN",
                Priority = 0,
                IsActive = true,
                CreatedByUserId = SeedUserId,
                CreatedAtUtc = nowUtc,
                UpdatedAtUtc = nowUtc,
                RowVersion = Guid.NewGuid().ToByteArray()[..8],
            };
            db.PriceLists.Add(list);
        }

        list.IsActive = true;
        foreach (var seed in Materials)
        {
            var materialId = materials[seed.SourceKey].Id;
            foreach (var (minQuantity, price) in new[] { (1m, seed.Price), (VolumeFrom, seed.VolumePrice) })
            {
                if (list.Items.Any(item => item.MaterialId == materialId && item.MinQuantity == minQuantity)) continue;
                list.Items.Add(new PriceListItem { MaterialId = materialId, MinQuantity = minQuantity, UnitPrice = price });
            }
        }
    }
}
