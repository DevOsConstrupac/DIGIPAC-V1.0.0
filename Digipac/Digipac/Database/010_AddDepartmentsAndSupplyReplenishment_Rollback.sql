-- REVERSIÓN de 20261124225357_AddDepartmentsAndSupplyReplenishment (vuelve a 20261124221303).
-- DESTRUCTIVO para lo nuevo de la Etapa 4: elimina DEPARTAMENTOS, SOLICITUDESINSUMOS y sus partidas, y las columnas de
-- departamento / punto de reorden / objetivo. Para no perder insumos, lo que tengan los departamentos REGRESA a la
-- existencia general de su sucursal (el total del insumo no cambia) antes de borrar sus filas.
-- Respaldar la base antes (COPY_ONLY). Idempotente: solo actúa si la migración está registrada.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 010_AddDepartmentsAndSupplyReplenishment_Rollback.sql
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124225357_AddDepartmentsAndSupplyReplenishment')
BEGIN
    -- 1) Existencia de departamentos → existencia general de la sucursal.
    INSERT INTO [EXISTENCIASINSUMOS] ([OfficeSupplyId], [WarehouseId], [DepartmentId], [Quantity], [QuantityInTransit], [MinimumQuantity], [ReorderPoint], [TargetQuantity], [Location], [UpdatedAtUtc])
    SELECT DISTINCT d.[OfficeSupplyId], d.[WarehouseId], NULL, 0, 0, 0, 0, 0, NULL, SYSUTCDATETIME()
    FROM [EXISTENCIASINSUMOS] d
    WHERE d.[DepartmentId] IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM [EXISTENCIASINSUMOS] g WHERE g.[DepartmentId] IS NULL AND g.[OfficeSupplyId] = d.[OfficeSupplyId] AND g.[WarehouseId] = d.[WarehouseId]);

    UPDATE g SET [Quantity] = g.[Quantity] + t.[Quantity], [UpdatedAtUtc] = SYSUTCDATETIME()
    FROM [EXISTENCIASINSUMOS] g
    INNER JOIN (SELECT [OfficeSupplyId], [WarehouseId], SUM([Quantity]) AS [Quantity] FROM [EXISTENCIASINSUMOS]
                WHERE [DepartmentId] IS NOT NULL GROUP BY [OfficeSupplyId], [WarehouseId]) t
        ON t.[OfficeSupplyId] = g.[OfficeSupplyId] AND t.[WarehouseId] = g.[WarehouseId]
    WHERE g.[DepartmentId] IS NULL;

    DELETE FROM [EXISTENCIASINSUMOS] WHERE [DepartmentId] IS NOT NULL;
END;
GO

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124225357_AddDepartmentsAndSupplyReplenishment')
BEGIN
    ALTER TABLE [EXISTENCIASINSUMOS] DROP CONSTRAINT [FK_EXISTENCIASINSUMOS_DEPARTAMENTOS_DepartmentId];
    ALTER TABLE [MOVIMIENTOSINSUMOS] DROP CONSTRAINT [FK_MOVIMIENTOSINSUMOS_DEPARTAMENTOS_DepartmentId];
    DROP TABLE [PARTIDASSOLICITUDINSUMOS];
    DROP TABLE [SOLICITUDESINSUMOS];
    DROP TABLE [DEPARTAMENTOS];

    DROP INDEX [IX_MOVIMIENTOSINSUMOS_DepartmentId_CreatedAtUtc] ON [MOVIMIENTOSINSUMOS];
    DROP INDEX [IX_EXISTENCIASINSUMOS_DepartmentId] ON [EXISTENCIASINSUMOS];
    DROP INDEX [IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId_DepartmentId] ON [EXISTENCIASINSUMOS];
    DROP INDEX [IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId] ON [EXISTENCIASINSUMOS];

    DECLARE @sql nvarchar(max) = N'';
    SELECT @sql += N'ALTER TABLE [EXISTENCIASINSUMOS] DROP CONSTRAINT ' + QUOTENAME(d.[name]) + N';'
    FROM [sys].[default_constraints] d
    INNER JOIN [sys].[columns] c ON c.[object_id] = d.[parent_object_id] AND c.[column_id] = d.[parent_column_id]
    WHERE d.[parent_object_id] = OBJECT_ID(N'[EXISTENCIASINSUMOS]') AND c.[name] IN (N'ReorderPoint', N'TargetQuantity');
    EXEC (@sql);

    ALTER TABLE [EXISTENCIASINSUMOS] DROP COLUMN [DepartmentId], [ReorderPoint], [TargetQuantity];
    ALTER TABLE [MOVIMIENTOSINSUMOS] DROP COLUMN [DepartmentId], [OfficeSupplyRequestId];
END;
GO

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124225357_AddDepartmentsAndSupplyReplenishment')
BEGIN
    CREATE UNIQUE INDEX [IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId] ON [EXISTENCIASINSUMOS] ([OfficeSupplyId], [WarehouseId]);
    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124225357_AddDepartmentsAndSupplyReplenishment';
END;
GO

COMMIT;
GO
