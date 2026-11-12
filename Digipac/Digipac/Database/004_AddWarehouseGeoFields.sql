-- Migración 20261111120000_AddWarehouseGeoFields en SQL idempotente (equivale a `dotnet ef database update`).
-- Agrega ciudad, estado y código postal a WAREHOUSES y amplía las coordenadas a decimal(11,8) (≈ 1.1 mm).
-- Requiere haber aplicado antes 003_AddWarehouseDescription.sql. Puede correrse más de una vez sin efecto.
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.WAREHOUSES', 'City') IS NULL
    ALTER TABLE dbo.WAREHOUSES ADD [City] nvarchar(100) NULL;

IF COL_LENGTH('dbo.WAREHOUSES', 'State') IS NULL
    ALTER TABLE dbo.WAREHOUSES ADD [State] nvarchar(100) NULL;

IF COL_LENGTH('dbo.WAREHOUSES', 'PostalCode') IS NULL
    ALTER TABLE dbo.WAREHOUSES ADD [PostalCode] nvarchar(10) NULL;

-- Ampliar precisión: decimal(9,6) → decimal(11,8). No pierde datos (solo agrega decimales).
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.WAREHOUSES') AND name = 'Latitude' AND scale <> 8)
    ALTER TABLE dbo.WAREHOUSES ALTER COLUMN [Latitude] decimal(11,8) NULL;

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.WAREHOUSES') AND name = 'Longitude' AND scale <> 8)
    ALTER TABLE dbo.WAREHOUSES ALTER COLUMN [Longitude] decimal(11,8) NULL;

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261111120000_AddWarehouseGeoFields')
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261111120000_AddWarehouseGeoFields', N'10.0.12');

COMMIT;
