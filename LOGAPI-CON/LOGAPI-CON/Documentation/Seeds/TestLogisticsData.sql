/* =====================================================================================
   LOGAPI-CON · Datos de PRUEBA para un flujo logístico completo (Mérida, Yucatán)
   -------------------------------------------------------------------------------------
   * NO se ejecuta automáticamente: la API no lee esta carpeta (Documentation/Seeds) y
     el proyecto solo copia Database\*.sql. Ejecútalo a mano en una base de DESARROLLO.
   * Requisito: migraciones aplicadas hasta AddPriceListsAndTelemetry.
   * Idempotente: cada registro se inserta solo si no existe su clave TEST-… / folio TEST-ORD-….
   * Usuarios: créalos desde la API (POST /api/Users) para que la contraseña quede con hash:
       Ventas (Sales), Inventario (Inventory), Logística (Logistics), Supervisión (Supervisor),
       Chofer (Driver). No se insertan aquí.

   Flujo sugerido después de ejecutarlo:
     1. Logística: POST /api/Route/plan  { "date": hoy, "returnWarehouseId": <TEST-CEDIS> }
        → crea cargas respetando prioridad, sector y distancia real (Google) o en línea recta.
     2. Logística/Supervisión/Chofer avanzan los pedidos desde el panel de órdenes.
     3. Chofer sube evidencia y registra entrega completa o parcial.
     4. Logística registra el retorno de la unidad (POST /api/Loads/{id}/return).
     5. Ventas cotiza con GET /api/price-lists/quote (con y sin cliente, dentro y fuera de El Buen Fin).
   ===================================================================================== */

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @now datetime2 = SYSUTCDATETIME();
DECLARE @today date = CAST(DATEADD(HOUR, -6, @now) AS date); -- día de negocio en Mérida (UTC-6)

/* ------------------------------------------------------------------ Almacenes y sucursales */
IF NOT EXISTS (SELECT 1 FROM dbo.WAREHOUSES WHERE Code = N'TEST-CEDIS')
    INSERT dbo.WAREHOUSES (Code, Name, Address, Type, Latitude, Longitude, IsActive)
    VALUES (N'TEST-CEDIS', N'CEDIS Mérida Poniente (prueba)', N'Periférico Poniente km 4.5, Mérida, Yucatán', N'Warehouse', 20.975000, -89.680000, 1);

IF NOT EXISTS (SELECT 1 FROM dbo.WAREHOUSES WHERE Code = N'TEST-SUC-NORTE')
    INSERT dbo.WAREHOUSES (Code, Name, Address, Type, Latitude, Longitude, IsActive)
    VALUES (N'TEST-SUC-NORTE', N'Sucursal Norte Montebello (prueba)', N'Calle 21 por 50, Montebello, Mérida, Yucatán', N'Branch', 21.026600, -89.604000, 1);

IF NOT EXISTS (SELECT 1 FROM dbo.WAREHOUSES WHERE Code = N'TEST-SUC-ORIENTE')
    INSERT dbo.WAREHOUSES (Code, Name, Address, Type, Latitude, Longitude, IsActive)
    VALUES (N'TEST-SUC-ORIENTE', N'Sucursal Oriente Kanasín (prueba)', N'Calle 20 por 25, Kanasín, Yucatán', N'Branch', 20.933300, -89.558000, 1);

IF NOT EXISTS (SELECT 1 FROM dbo.WAREHOUSES WHERE Code = N'TEST-ALM-PROGRESO')
    INSERT dbo.WAREHOUSES (Code, Name, Address, Type, Latitude, Longitude, IsActive)
    VALUES (N'TEST-ALM-PROGRESO', N'Almacén Progreso (prueba, inactivo)', N'Calle 80 por 29, Progreso, Yucatán', N'Warehouse', 21.283300, -89.665000, 0);

DECLARE @cedis int = (SELECT Id FROM dbo.WAREHOUSES WHERE Code = N'TEST-CEDIS');
DECLARE @norte int = (SELECT Id FROM dbo.WAREHOUSES WHERE Code = N'TEST-SUC-NORTE');

/* ------------------------------------------------------------------ Unidades */
IF NOT EXISTS (SELECT 1 FROM dbo.VEHICLES WHERE LicensePlate = N'TEST-001')
    INSERT dbo.VEHICLES (Name, Capacity, Brand, Model, LicensePlate, IsActive, IsAvailable, GpsDeviceId)
    VALUES (N'Camioneta 3.5 t (prueba)', 3500, N'Isuzu', N'ELF 400', N'TEST-001', 1, 1, NULL);

IF NOT EXISTS (SELECT 1 FROM dbo.VEHICLES WHERE LicensePlate = N'TEST-002')
    INSERT dbo.VEHICLES (Name, Capacity, Brand, Model, LicensePlate, IsActive, IsAvailable, GpsDeviceId)
    VALUES (N'Rabón 8 t (prueba)', 8000, N'Hino', N'500 Serie', N'TEST-002', 1, 1, N'TEST-GPS-002');

IF NOT EXISTS (SELECT 1 FROM dbo.VEHICLES WHERE LicensePlate = N'TEST-003')
    INSERT dbo.VEHICLES (Name, Capacity, Brand, Model, LicensePlate, IsActive, IsAvailable, GpsDeviceId)
    VALUES (N'Torton 15 t (prueba)', 15000, N'International', N'4400', N'TEST-003', 1, 1, NULL);

/* ------------------------------------------------------------------ Clientes */
IF NOT EXISTS (SELECT 1 FROM dbo.CUSTOMERS WHERE CustomerCode = N'TEST-CLI-001')
    INSERT dbo.CUSTOMERS (CustomerCode, LegalName, TaxId, ContactName, Phone, Email, DefaultDeliveryAddress, DefaultSector, DefaultLatitude, DefaultLongitude, IsActive, CreatedAtUtc, UpdatedAtUtc)
    VALUES (N'TEST-CLI-001', N'Constructora Peninsular de Prueba SA de CV', N'CPP010101AAA', N'Ing. Laura Canché', N'9991000001', N'compras@prueba-peninsular.mx',
            N'Calle 60 Norte #300, Mérida, Yucatán', N'Norte', 21.035000, -89.615000, 1, @now, @now);

IF NOT EXISTS (SELECT 1 FROM dbo.CUSTOMERS WHERE CustomerCode = N'TEST-CLI-002')
    INSERT dbo.CUSTOMERS (CustomerCode, LegalName, TaxId, ContactName, Phone, Email, DefaultDeliveryAddress, DefaultSector, DefaultLatitude, DefaultLongitude, IsActive, CreatedAtUtc, UpdatedAtUtc)
    VALUES (N'TEST-CLI-002', N'Ferretería El Centro de Prueba', N'FCP020202BBB', N'Sr. Jorge Pech', N'9991000002', N'pedidos@prueba-ferrecentro.mx',
            N'Calle 62 #500 Centro, Mérida, Yucatán', N'Centro', 20.967000, -89.623000, 1, @now, @now);

IF NOT EXISTS (SELECT 1 FROM dbo.CUSTOMERS WHERE CustomerCode = N'TEST-CLI-003')
    INSERT dbo.CUSTOMERS (CustomerCode, LegalName, TaxId, ContactName, Phone, Email, DefaultDeliveryAddress, DefaultSector, DefaultLatitude, DefaultLongitude, IsActive, CreatedAtUtc, UpdatedAtUtc)
    VALUES (N'TEST-CLI-003', N'Desarrollos del Oriente de Prueba', NULL, N'Arq. Mario Uc', N'9991000003', N'obra@prueba-oriente.mx',
            N'Calle 25 #120, Kanasín, Yucatán', N'Oriente', 20.950000, -89.570000, 1, @now, @now);

DECLARE @cli1 int = (SELECT Id FROM dbo.CUSTOMERS WHERE CustomerCode = N'TEST-CLI-001');
DECLARE @cli2 int = (SELECT Id FROM dbo.CUSTOMERS WHERE CustomerCode = N'TEST-CLI-002');
DECLARE @cli3 int = (SELECT Id FROM dbo.CUSTOMERS WHERE CustomerCode = N'TEST-CLI-003');

/* ------------------------------------------------------------------ Proveedores */
IF NOT EXISTS (SELECT 1 FROM dbo.SUPPLIERS WHERE SupplierCode = N'TEST-PROV-001')
    INSERT dbo.SUPPLIERS (SupplierCode, LegalName, TaxId, ContactName, Phone, Email, IsActive, CreatedAtUtc)
    VALUES (N'TEST-PROV-001', N'Cementos del Golfo de Prueba', N'CGP030303CCC', N'Lic. Ana May', N'9992000001', N'ventas@prueba-cementos.mx', 1, @now);

IF NOT EXISTS (SELECT 1 FROM dbo.SUPPLIERS WHERE SupplierCode = N'TEST-PROV-002')
    INSERT dbo.SUPPLIERS (SupplierCode, LegalName, TaxId, ContactName, Phone, Email, IsActive, CreatedAtUtc)
    VALUES (N'TEST-PROV-002', N'Aceros Yucatán de Prueba', N'AYP040404DDD', N'Ing. Raúl Dzib', N'9992000002', N'contacto@prueba-aceros.mx', 1, @now);

/* ------------------------------------------------------------------ Materiales y existencias (CEDIS) */
IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey = N'TEST-CEM-50')
    INSERT dbo.MATERIALS (SourceKey, PartNumber, [Group], Brand, Description, UnitOfMeasure, Currency, UnitCost, SuggestedPrice, TaxRate, WeightKg,
                          IsActive, IsService, IsFinishedProduct, IsPurchasable, IsSellable, IsInventoryTracked, MinimumStock, ReorderPoint, MaximumStock)
    VALUES (N'TEST-CEM-50', N'TEST-CEM-50', N'Cementos', N'Prueba', N'Cemento gris 50 kg (prueba)', N'SACO', N'MXN', 180, 245, 16, 50, 1, 0, 0, 1, 1, 1, 100, 200, 2000);

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey = N'TEST-VAR-38')
    INSERT dbo.MATERIALS (SourceKey, PartNumber, [Group], Brand, Description, UnitOfMeasure, Currency, UnitCost, SuggestedPrice, TaxRate, WeightKg,
                          IsActive, IsService, IsFinishedProduct, IsPurchasable, IsSellable, IsInventoryTracked, MinimumStock, ReorderPoint, MaximumStock)
    VALUES (N'TEST-VAR-38', N'TEST-VAR-38', N'Acero', N'Prueba', N'Varilla corrugada 3/8" 12 m (prueba)', N'PIEZA', N'MXN', 95, 132, 16, 6.7, 1, 0, 0, 1, 1, 1, 200, 400, 5000);

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey = N'TEST-BLK-15')
    INSERT dbo.MATERIALS (SourceKey, PartNumber, [Group], Brand, Description, UnitOfMeasure, Currency, UnitCost, SuggestedPrice, TaxRate, WeightKg,
                          IsActive, IsService, IsFinishedProduct, IsPurchasable, IsSellable, IsInventoryTracked, MinimumStock, ReorderPoint, MaximumStock)
    VALUES (N'TEST-BLK-15', N'TEST-BLK-15', N'Block', N'Prueba', N'Block de concreto 15x20x40 (prueba)', N'PIEZA', N'MXN', 11, 16.5, 16, 12, 1, 0, 0, 1, 1, 1, 1000, 2000, 20000);

DECLARE @cem int = (SELECT Id FROM dbo.MATERIALS WHERE SourceKey = N'TEST-CEM-50');
DECLARE @var int = (SELECT Id FROM dbo.MATERIALS WHERE SourceKey = N'TEST-VAR-38');
DECLARE @blk int = (SELECT Id FROM dbo.MATERIALS WHERE SourceKey = N'TEST-BLK-15');

INSERT dbo.WAREHOUSESTOCKS (WarehouseId, MaterialId, QuantityOnHand, QuantityReserved, AverageUnitCost, UpdatedAtUtc)
SELECT @cedis, m.Id, m.Qty, 0, m.Cost, @now
FROM (VALUES (@cem, 1500, 180), (@var, 3000, 95), (@blk, 12000, 11)) AS m(Id, Qty, Cost)
WHERE NOT EXISTS (SELECT 1 FROM dbo.WAREHOUSESTOCKS s WHERE s.WarehouseId = @cedis AND s.MaterialId = m.Id);

/* ------------------------------------------------------------------ Pedidos pendientes de ruteo
   Mezcla de prioridades (IsPriority / PriorityLevel 1-5), sectores y coordenadas reales para que
   el ruteo automático muestre la agrupación por sector y el orden por prioridad + distancia. */
DECLARE @orders TABLE (Folio nvarchar(100), CustomerId int, Customer nvarchar(200), Address nvarchar(500), Sector nvarchar(100),
                       Weight decimal(12,2), IsPriority bit, PriorityLevel int, PriorityReason nvarchar(500) NULL, Lat decimal(9,6), Lng decimal(9,6));

INSERT @orders VALUES
 (N'TEST-ORD-001', @cli1, N'Constructora Peninsular de Prueba SA de CV', N'Calle 60 Norte #300, Mérida', N'Norte', 1800, 1, 1, N'Colado programado a primera hora', 21.035000, -89.615000),
 (N'TEST-ORD-002', @cli1, N'Constructora Peninsular de Prueba SA de CV', N'Calle 41 #210 Benito Juárez Nte, Mérida', N'Norte', 950, 0, 2, NULL, 21.041000, -89.622000),
 (N'TEST-ORD-003', @cli2, N'Ferretería El Centro de Prueba', N'Calle 62 #500 Centro, Mérida', N'Centro', 600, 0, 3, NULL, 20.967000, -89.623000),
 (N'TEST-ORD-004', @cli2, N'Ferretería El Centro de Prueba', N'Calle 57 #480 Centro, Mérida', N'Centro', 420, 0, 3, NULL, 20.972000, -89.618000),
 (N'TEST-ORD-005', @cli3, N'Desarrollos del Oriente de Prueba', N'Calle 25 #120, Kanasín', N'Oriente', 3200, 0, 2, NULL, 20.950000, -89.570000),
 (N'TEST-ORD-006', @cli3, N'Desarrollos del Oriente de Prueba', N'Calle 19 #45, Kanasín', N'Oriente', 2100, 1, 1, N'Obra detenida por falta de material', 20.938000, -89.561000),
 (N'TEST-ORD-007', NULL,  N'Cliente mostrador Poniente (prueba)', N'Calle 4 #210 Ciudad Caucel, Mérida', N'Poniente', 780, 0, 4, NULL, 20.995000, -89.705000),
 (N'TEST-ORD-008', NULL,  N'Cliente mostrador Sur (prueba)', N'Calle 50 Sur #820 San José Tecoh, Mérida', N'Sur', 1350, 0, 5, NULL, 20.918000, -89.630000);

INSERT dbo.DELIVERYORDER (ExternalFolio, CustomerId, Customer, DeliveryAddress, Sector, Weight, IsPriority, PriorityLevel, PriorityReason,
                          DeliveryLatitude, DeliveryLongitude, Status, CreatedAt, ScheduledDate, StageEnteredAtUtc)
SELECT o.Folio, o.CustomerId, o.Customer, o.Address, o.Sector, o.Weight, o.IsPriority, o.PriorityLevel, o.PriorityReason,
       o.Lat, o.Lng, N'PendingRouting', @now, @today, @now
FROM @orders o
WHERE NOT EXISTS (SELECT 1 FROM dbo.DELIVERYORDER d WHERE d.ExternalFolio = o.Folio);

INSERT dbo.ORDERSTATUSHISTORIES (OrderId, PreviousStatus, NewStatus, ChangedByUserId, ChangedAt, Reason)
SELECT d.Id, N'Created', N'PendingRouting', N'seed-script', @now, N'Pedido de prueba cargado por script (Documentation/Seeds).'
FROM dbo.DELIVERYORDER d
JOIN @orders o ON o.Folio = d.ExternalFolio
WHERE NOT EXISTS (SELECT 1 FROM dbo.ORDERSTATUSHISTORIES h WHERE h.OrderId = d.Id AND h.ChangedByUserId = N'seed-script');

/* ------------------------------------------------------------------ Listas de precios */
IF NOT EXISTS (SELECT 1 FROM dbo.PRICELISTS WHERE Code = N'TEST-LP-GENERAL')
    INSERT dbo.PRICELISTS (Code, Name, Description, Currency, WarehouseId, CustomerId, SeasonName, ValidFrom, ValidTo, Priority, IsActive, CreatedByUserId, CreatedAtUtc, UpdatedAtUtc)
    VALUES (N'TEST-LP-GENERAL', N'Lista general (prueba)', N'Precios base para todas las sucursales.', N'MXN', NULL, NULL, NULL, NULL, NULL, 0, 1, N'seed-script', @now, @now);

IF NOT EXISTS (SELECT 1 FROM dbo.PRICELISTS WHERE Code = N'TEST-LP-NORTE')
    INSERT dbo.PRICELISTS (Code, Name, Description, Currency, WarehouseId, CustomerId, SeasonName, ValidFrom, ValidTo, Priority, IsActive, CreatedByUserId, CreatedAtUtc, UpdatedAtUtc)
    VALUES (N'TEST-LP-NORTE', N'Sucursal Norte (prueba)', N'Precio de sucursal.', N'MXN', @norte, NULL, NULL, NULL, NULL, 0, 1, N'seed-script', @now, @now);

IF NOT EXISTS (SELECT 1 FROM dbo.PRICELISTS WHERE Code = N'TEST-LP-CLI001')
    INSERT dbo.PRICELISTS (Code, Name, Description, Currency, WarehouseId, CustomerId, SeasonName, ValidFrom, ValidTo, Priority, IsActive, CreatedByUserId, CreatedAtUtc, UpdatedAtUtc)
    VALUES (N'TEST-LP-CLI001', N'Constructora Peninsular (prueba)', N'Precio especial pactado con el cliente.', N'MXN', NULL, @cli1, NULL, NULL, NULL, 0, 1, N'seed-script', @now, @now);

-- Ajusta las fechas a las del evento real del año en curso.
IF NOT EXISTS (SELECT 1 FROM dbo.PRICELISTS WHERE Code = N'TEST-LP-BUENFIN')
    INSERT dbo.PRICELISTS (Code, Name, Description, Currency, WarehouseId, CustomerId, SeasonName, ValidFrom, ValidTo, Priority, IsActive, CreatedByUserId, CreatedAtUtc, UpdatedAtUtc)
    VALUES (N'TEST-LP-BUENFIN', N'El Buen Fin (prueba)', N'Promoción de temporada.', N'MXN', NULL, NULL, N'El Buen Fin 2026', '2026-11-13', '2026-11-16', 10, 1, N'seed-script', @now, @now);

DECLARE @lpGeneral int = (SELECT Id FROM dbo.PRICELISTS WHERE Code = N'TEST-LP-GENERAL');
DECLARE @lpNorte int   = (SELECT Id FROM dbo.PRICELISTS WHERE Code = N'TEST-LP-NORTE');
DECLARE @lpCli int     = (SELECT Id FROM dbo.PRICELISTS WHERE Code = N'TEST-LP-CLI001');
DECLARE @lpBuenFin int = (SELECT Id FROM dbo.PRICELISTS WHERE Code = N'TEST-LP-BUENFIN');

INSERT dbo.PRICELISTITEMS (PriceListId, MaterialId, UnitPrice, MinQuantity)
SELECT i.ListId, i.MaterialId, i.Price, i.MinQty
FROM (VALUES
    (@lpGeneral, @cem, 245.00, 1), (@lpGeneral, @cem, 235.00, 100),   -- escala por volumen
    (@lpGeneral, @var, 132.00, 1), (@lpGeneral, @blk, 16.50, 1),
    (@lpNorte,   @cem, 240.00, 1),
    (@lpCli,     @cem, 228.00, 1), (@lpCli, @var, 125.00, 1),
    (@lpBuenFin, @cem, 219.00, 1), (@lpBuenFin, @blk, 14.90, 1)
) AS i(ListId, MaterialId, Price, MinQty)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PRICELISTITEMS p
                  WHERE p.PriceListId = i.ListId AND p.MaterialId = i.MaterialId AND p.MinQuantity = i.MinQty);

COMMIT TRANSACTION;
PRINT N'Datos de prueba de LOGAPI-CON cargados (claves TEST-…).';

/* ------------------------------------------------------------------ Limpieza (OPCIONAL, manual)
   Descomenta solo en una base de desarrollo. Borra únicamente lo creado por este script y
   fallará si los pedidos ya forman parte de cargas (en ese caso, cancélalos desde la API).

BEGIN TRANSACTION;
DELETE i FROM dbo.PRICELISTITEMS i JOIN dbo.PRICELISTS l ON l.Id = i.PriceListId WHERE l.Code LIKE N'TEST-LP-%';
DELETE FROM dbo.PRICELISTS WHERE Code LIKE N'TEST-LP-%';
DELETE h FROM dbo.ORDERSTATUSHISTORIES h JOIN dbo.DELIVERYORDER d ON d.Id = h.OrderId WHERE d.ExternalFolio LIKE N'TEST-ORD-%';
DELETE FROM dbo.DELIVERYORDER WHERE ExternalFolio LIKE N'TEST-ORD-%';
DELETE s FROM dbo.WAREHOUSESTOCKS s JOIN dbo.MATERIALS m ON m.Id = s.MaterialId WHERE m.SourceKey LIKE N'TEST-%';
DELETE FROM dbo.MATERIALS WHERE SourceKey LIKE N'TEST-%';
DELETE FROM dbo.SUPPLIERS WHERE SupplierCode LIKE N'TEST-PROV-%';
DELETE FROM dbo.CUSTOMERS WHERE CustomerCode LIKE N'TEST-CLI-%';
DELETE FROM dbo.VEHICLES WHERE LicensePlate LIKE N'TEST-%';
DELETE FROM dbo.WAREHOUSES WHERE Code LIKE N'TEST-%';
COMMIT TRANSACTION;
*/
