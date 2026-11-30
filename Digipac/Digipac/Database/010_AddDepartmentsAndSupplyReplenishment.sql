-- Migración 20261124225357_AddDepartmentsAndSupplyReplenishment (Etapa 4 · insumos por departamento y resurtimiento).
-- * DEPARTAMENTOS: áreas propias por sucursal (clave única por sucursal) con encargado (ManagerUserId, cualquier rol).
-- * EXISTENCIASINSUMOS: DepartmentId (NULL = existencia general de la sucursal), ReorderPoint («por agotarse») y
--   TargetQuantity (nivel de resurtido). El índice único (insumo, almacén) pasa a filtrarse a la existencia general y se
--   agrega uno único (insumo, almacén, departamento) para la de cada departamento.
-- * MOVIMIENTOSINSUMOS: DepartmentId y OfficeSupplyRequestId.
-- * SOLICITUDESINSUMOS / PARTIDASSOLICITUDINSUMOS: resurtimiento a departamentos desde la existencia general (manual o
--   generado por la revisión diaria que avisa al encargado).
--
-- SOLO ADITIVA salvo el cambio de índice (se elimina y se recrea filtrado; no toca datos). Sin relleno: las existencias
-- actuales quedan como existencia general (DepartmentId NULL) con punto de reorden y objetivo en 0. Los departamentos se
-- dan de alta desde la aplicación.
--
-- Estado (24/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre010.bak' WITH COPY_ONLY, INIT, CHECKSUM;
-- NO aplicar en LOGAPI_CON.
-- La migración EF hace lo mismo y la API la aplica al arrancar: en una base donde ya se corrió este script queda
-- registrada y EF no la repite.
-- Ejecución manual (QUOTED_IDENTIFIER ON, sqlcmd -I; -b detiene en el primer error y la transacción se revierte):
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/010_AddDepartmentsAndSupplyReplenishment.sql
-- Lotes separados con GO. Idempotente. Requiere 009. Reversión: 010_AddDepartmentsAndSupplyReplenishment_Rollback.sql.
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRANSACTION;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124221303_AddTransfersInTransitSuppliesAndFindings')
    THROW 50010, N'Falta la migración 009 (traspasos e insumos por almacén): aplica 009 primero.', 1;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124225357_AddDepartmentsAndSupplyReplenishment')
BEGIN
    DROP INDEX [IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId] ON [EXISTENCIASINSUMOS];
    ALTER TABLE [MOVIMIENTOSINSUMOS] ADD [DepartmentId] int NULL;
    ALTER TABLE [MOVIMIENTOSINSUMOS] ADD [OfficeSupplyRequestId] int NULL;
    ALTER TABLE [EXISTENCIASINSUMOS] ADD [DepartmentId] int NULL;
    ALTER TABLE [EXISTENCIASINSUMOS] ADD [ReorderPoint] decimal(18,3) NOT NULL DEFAULT 0.0;
    ALTER TABLE [EXISTENCIASINSUMOS] ADD [TargetQuantity] decimal(18,3) NOT NULL DEFAULT 0.0;

    CREATE TABLE [DEPARTAMENTOS] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(30) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [WarehouseId] int NOT NULL,
        [ManagerUserId] nvarchar(100) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_DEPARTAMENTOS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DEPARTAMENTOS_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );

    CREATE TABLE [SOLICITUDESINSUMOS] (
        [Id] int NOT NULL IDENTITY,
        [DepartmentId] int NOT NULL,
        [WarehouseId] int NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Source] nvarchar(20) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [RequestedByUserId] nvarchar(100) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [DecidedByUserId] nvarchar(100) NULL,
        [DecidedAtUtc] datetime2 NULL,
        [DecisionNotes] nvarchar(500) NULL,
        [FulfilledAtUtc] datetime2 NULL,
        [FolioPrefix] nvarchar(5) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SOLICITUDESINSUMOS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SOLICITUDESINSUMOS_DEPARTAMENTOS_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [DEPARTAMENTOS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SOLICITUDESINSUMOS_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );

    CREATE TABLE [PARTIDASSOLICITUDINSUMOS] (
        [Id] int NOT NULL IDENTITY,
        [OfficeSupplyRequestId] int NOT NULL,
        [OfficeSupplyId] int NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [FulfilledQuantity] decimal(18,3) NOT NULL,
        CONSTRAINT [PK_PARTIDASSOLICITUDINSUMOS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PARTIDASSOLICITUDINSUMOS_INSUMOSOFICINA_OfficeSupplyId] FOREIGN KEY ([OfficeSupplyId]) REFERENCES [INSUMOSOFICINA] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PARTIDASSOLICITUDINSUMOS_SOLICITUDESINSUMOS_OfficeSupplyRequestId] FOREIGN KEY ([OfficeSupplyRequestId]) REFERENCES [SOLICITUDESINSUMOS] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124225357_AddDepartmentsAndSupplyReplenishment')
BEGIN
    CREATE INDEX [IX_MOVIMIENTOSINSUMOS_DepartmentId_CreatedAtUtc] ON [MOVIMIENTOSINSUMOS] ([DepartmentId], [CreatedAtUtc]);
    CREATE INDEX [IX_EXISTENCIASINSUMOS_DepartmentId] ON [EXISTENCIASINSUMOS] ([DepartmentId]);
    EXEC(N'CREATE UNIQUE INDEX [IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId] ON [EXISTENCIASINSUMOS] ([OfficeSupplyId], [WarehouseId]) WHERE [DepartmentId] IS NULL');
    EXEC(N'CREATE UNIQUE INDEX [IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId_DepartmentId] ON [EXISTENCIASINSUMOS] ([OfficeSupplyId], [WarehouseId], [DepartmentId]) WHERE [DepartmentId] IS NOT NULL');
    CREATE INDEX [IX_DEPARTAMENTOS_ManagerUserId] ON [DEPARTAMENTOS] ([ManagerUserId]);
    CREATE UNIQUE INDEX [IX_DEPARTAMENTOS_WarehouseId_Code] ON [DEPARTAMENTOS] ([WarehouseId], [Code]);
    CREATE INDEX [IX_PARTIDASSOLICITUDINSUMOS_OfficeSupplyId] ON [PARTIDASSOLICITUDINSUMOS] ([OfficeSupplyId]);
    CREATE INDEX [IX_PARTIDASSOLICITUDINSUMOS_OfficeSupplyRequestId] ON [PARTIDASSOLICITUDINSUMOS] ([OfficeSupplyRequestId]);
    CREATE INDEX [IX_SOLICITUDESINSUMOS_DepartmentId_Status] ON [SOLICITUDESINSUMOS] ([DepartmentId], [Status]);
    CREATE INDEX [IX_SOLICITUDESINSUMOS_WarehouseId_Status] ON [SOLICITUDESINSUMOS] ([WarehouseId], [Status]);
    ALTER TABLE [EXISTENCIASINSUMOS] ADD CONSTRAINT [FK_EXISTENCIASINSUMOS_DEPARTAMENTOS_DepartmentId]
        FOREIGN KEY ([DepartmentId]) REFERENCES [DEPARTAMENTOS] ([Id]) ON DELETE NO ACTION;
    ALTER TABLE [MOVIMIENTOSINSUMOS] ADD CONSTRAINT [FK_MOVIMIENTOSINSUMOS_DEPARTAMENTOS_DepartmentId]
        FOREIGN KEY ([DepartmentId]) REFERENCES [DEPARTAMENTOS] ([Id]) ON DELETE NO ACTION;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261124225357_AddDepartmentsAndSupplyReplenishment', N'10.0.12');
END;
GO

COMMIT;
GO

-- Revisión (solo lectura): existencias de insumos (todas generales tras aplicar) y totales.
SELECT s.[Code], s.[Quantity] AS [Total], w.[FolioPrefix] AS [Almacen], e.[DepartmentId], e.[Quantity], e.[MinimumQuantity], e.[ReorderPoint], e.[TargetQuantity]
FROM [EXISTENCIASINSUMOS] e INNER JOIN [INSUMOSOFICINA] s ON s.[Id] = e.[OfficeSupplyId] INNER JOIN [WAREHOUSES] w ON w.[Id] = e.[WarehouseId]
ORDER BY s.[Code];
GO
