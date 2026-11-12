-- Migración 20261110180000_AddWarehouseDescription en SQL idempotente (equivale a `dotnet ef database update`).
-- Úsala si las herramientas de EF no pueden ejecutarse en el equipo. Puede correrse más de una vez sin efecto.
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.WAREHOUSES', 'Description') IS NULL
    ALTER TABLE dbo.WAREHOUSES ADD [Description] nvarchar(500) NULL;

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261110180000_AddWarehouseDescription')
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261110180000_AddWarehouseDescription', N'10.0.12');

COMMIT;
