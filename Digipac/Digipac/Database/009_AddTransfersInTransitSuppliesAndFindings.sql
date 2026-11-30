-- Migración 20261124221303_AddTransfersInTransitSuppliesAndFindings (Etapa 3 · traspasos completos de inventario e insumos).
-- * WarehouseTransfers: Kind (Inventory | OfficeSupply), Notes, salida (ShippedBy/At), cancelación y HasDiscrepancies.
-- * WarehouseTransferLines: OfficeSupplyId, ShippedQuantity, ReceivedQuantity, UnitCost y DiscrepancyNotes.
-- * WAREHOUSESTOCKS.QuantityInTransit: lo despachado hacia el almacén y aún sin confirmar (ya es inventario del destino,
--   no se vende). El kárdex lo registra con TransferInTransit / TransferInTransitClose (enums nuevos, sin cambio de esquema).
-- * EXISTENCIASINSUMOS: existencia de insumos por almacén (la Etapa 4 agrega el departamento).
-- * MOVIMIENTOSINSUMOS: WarehouseId y WarehouseTransferId.
-- * HALLAZGOS: diferencias para investigación (la recepción con diferencias crea uno ligado al traspaso).
--
-- SOLO ADITIVA: columnas nuevas (NULL o con valor por omisión) y dos tablas nuevas. Relleno:
--   * Cada insumo de INSUMOSOFICINA → una fila en EXISTENCIASINSUMOS con su cantidad, mínimo y ubicación actuales, en el
--     almacén @Target: clave OF-CE (Construpac Oficinas) si existe; si no, la primera sucursal activa. El total del insumo
--     no cambia. Sus movimientos históricos quedan ligados a ese almacén.
--   No modifica cantidades del kárdex, existencias de mercancía ni folios.
--
-- Estado (24/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre009.bak' WITH COPY_ONLY, INIT, CHECKSUM;
-- NO aplicar en LOGAPI_CON.
-- La migración EF hace lo mismo y la API la aplica al arrancar: en una base donde ya se corrió este script queda
-- registrada y EF no la repite.
-- Ejecución manual (QUOTED_IDENTIFIER ON, sqlcmd -I; -b detiene en el primer error y la transacción se revierte):
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/009_AddTransfersInTransitSuppliesAndFindings.sql
-- Lotes separados con GO (el relleno y los índices se compilan cuando las columnas ya existen). Idempotente.
-- Requiere 20261124212300_AddMaterialHolds (008). Reversión: 009_AddTransfersInTransitSuppliesAndFindings_Rollback.sql.
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRANSACTION;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124212300_AddMaterialHolds')
    THROW 50009, N'Falta la migración 008 (apartados): aplica 008_AddMaterialHolds.sql primero.', 1;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124221303_AddTransfersInTransitSuppliesAndFindings')
BEGIN
    ALTER TABLE [WarehouseTransfers] ADD [CancellationReason] nvarchar(500) NULL;
    ALTER TABLE [WarehouseTransfers] ADD [CancelledAtUtc] datetime2 NULL;
    ALTER TABLE [WarehouseTransfers] ADD [CancelledByUserId] nvarchar(100) NULL;
    ALTER TABLE [WarehouseTransfers] ADD [HasDiscrepancies] bit NOT NULL DEFAULT CAST(0 AS bit);
    ALTER TABLE [WarehouseTransfers] ADD [Kind] nvarchar(20) NOT NULL DEFAULT N'Inventory';
    ALTER TABLE [WarehouseTransfers] ADD [Notes] nvarchar(500) NULL;
    ALTER TABLE [WarehouseTransfers] ADD [ShippedAtUtc] datetime2 NULL;
    ALTER TABLE [WarehouseTransfers] ADD [ShippedByUserId] nvarchar(100) NULL;
    ALTER TABLE [WarehouseTransferLines] ADD [DiscrepancyNotes] nvarchar(500) NULL;
    ALTER TABLE [WarehouseTransferLines] ADD [OfficeSupplyId] int NULL;
    ALTER TABLE [WarehouseTransferLines] ADD [ReceivedQuantity] decimal(18,3) NULL;
    ALTER TABLE [WarehouseTransferLines] ADD [ShippedQuantity] decimal(18,3) NULL;
    ALTER TABLE [WarehouseTransferLines] ADD [UnitCost] decimal(18,4) NULL;
    ALTER TABLE [WAREHOUSESTOCKS] ADD [QuantityInTransit] decimal(18,3) NOT NULL DEFAULT 0.0;
    ALTER TABLE [MOVIMIENTOSINSUMOS] ADD [WarehouseId] int NULL;
    ALTER TABLE [MOVIMIENTOSINSUMOS] ADD [WarehouseTransferId] int NULL;

    CREATE TABLE [EXISTENCIASINSUMOS] (
        [Id] int NOT NULL IDENTITY,
        [OfficeSupplyId] int NOT NULL,
        [WarehouseId] int NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [QuantityInTransit] decimal(18,3) NOT NULL,
        [MinimumQuantity] decimal(18,3) NOT NULL,
        [Location] nvarchar(150) NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_EXISTENCIASINSUMOS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_EXISTENCIASINSUMOS_INSUMOSOFICINA_OfficeSupplyId] FOREIGN KEY ([OfficeSupplyId]) REFERENCES [INSUMOSOFICINA] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EXISTENCIASINSUMOS_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );

    CREATE TABLE [HALLAZGOS] (
        [Id] int NOT NULL IDENTITY,
        [WarehouseId] int NOT NULL,
        [Scope] nvarchar(20) NOT NULL,
        [Source] nvarchar(20) NOT NULL,
        [SourceId] int NULL,
        [SourceFolio] nvarchar(100) NULL,
        [MaterialId] int NULL,
        [OfficeSupplyId] int NULL,
        [ExpectedQuantity] decimal(18,3) NULL,
        [ActualQuantity] decimal(18,3) NULL,
        [Difference] decimal(18,3) NULL,
        [Severity] nvarchar(10) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [AssignedUserId] nvarchar(100) NULL,
        [CreatedByUserId] nvarchar(100) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ResolvedByUserId] nvarchar(100) NULL,
        [ResolvedAtUtc] datetime2 NULL,
        [ResolutionNotes] nvarchar(2000) NULL,
        [FolioPrefix] nvarchar(5) NULL,
        CONSTRAINT [PK_HALLAZGOS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HALLAZGOS_INSUMOSOFICINA_OfficeSupplyId] FOREIGN KEY ([OfficeSupplyId]) REFERENCES [INSUMOSOFICINA] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HALLAZGOS_MATERIALS_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [MATERIALS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HALLAZGOS_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124221303_AddTransfersInTransitSuppliesAndFindings')
BEGIN
    CREATE INDEX [IX_WarehouseTransfers_DestinationWarehouseId_Status] ON [WarehouseTransfers] ([DestinationWarehouseId], [Status]);
    CREATE INDEX [IX_WarehouseTransfers_SourceWarehouseId_Status] ON [WarehouseTransfers] ([SourceWarehouseId], [Status]);
    CREATE INDEX [IX_WarehouseTransferLines_OfficeSupplyId] ON [WarehouseTransferLines] ([OfficeSupplyId]);
    CREATE INDEX [IX_MOVIMIENTOSINSUMOS_WarehouseId_CreatedAtUtc] ON [MOVIMIENTOSINSUMOS] ([WarehouseId], [CreatedAtUtc]);
    CREATE INDEX [IX_MOVIMIENTOSINSUMOS_WarehouseTransferId] ON [MOVIMIENTOSINSUMOS] ([WarehouseTransferId]);
    CREATE UNIQUE INDEX [IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId] ON [EXISTENCIASINSUMOS] ([OfficeSupplyId], [WarehouseId]);
    CREATE INDEX [IX_EXISTENCIASINSUMOS_WarehouseId] ON [EXISTENCIASINSUMOS] ([WarehouseId]);
    CREATE INDEX [IX_HALLAZGOS_MaterialId] ON [HALLAZGOS] ([MaterialId]);
    CREATE INDEX [IX_HALLAZGOS_OfficeSupplyId] ON [HALLAZGOS] ([OfficeSupplyId]);
    CREATE INDEX [IX_HALLAZGOS_Source_SourceId] ON [HALLAZGOS] ([Source], [SourceId]);
    CREATE INDEX [IX_HALLAZGOS_WarehouseId_Status] ON [HALLAZGOS] ([WarehouseId], [Status]);
    ALTER TABLE [MOVIMIENTOSINSUMOS] ADD CONSTRAINT [FK_MOVIMIENTOSINSUMOS_WAREHOUSES_WarehouseId]
        FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION;
    ALTER TABLE [WarehouseTransferLines] ADD CONSTRAINT [FK_WarehouseTransferLines_INSUMOSOFICINA_OfficeSupplyId]
        FOREIGN KEY ([OfficeSupplyId]) REFERENCES [INSUMOSOFICINA] ([Id]) ON DELETE NO ACTION;
END;
GO

-- Relleno: insumos globales → existencia del almacén de oficinas (misma regla que la migración EF).
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124221303_AddTransfersInTransitSuppliesAndFindings')
BEGIN
    DECLARE @Target int = (SELECT TOP (1) [Id] FROM [WAREHOUSES] WHERE [Code] = N'OF-CE');
    IF @Target IS NULL SET @Target = (SELECT TOP (1) [Id] FROM [WAREHOUSES] WHERE [IsActive] = 1 AND [Type] = N'Branch' ORDER BY [Id]);
    IF @Target IS NULL SET @Target = (SELECT TOP (1) [Id] FROM [WAREHOUSES] WHERE [IsActive] = 1 ORDER BY [Id]);

    IF @Target IS NOT NULL
    BEGIN
        INSERT INTO [EXISTENCIASINSUMOS] ([OfficeSupplyId], [WarehouseId], [Quantity], [QuantityInTransit], [MinimumQuantity], [Location], [UpdatedAtUtc])
        SELECT s.[Id], @Target, s.[Quantity], 0, s.[MinimumQuantity], s.[Location], SYSUTCDATETIME()
        FROM [INSUMOSOFICINA] s
        WHERE NOT EXISTS (SELECT 1 FROM [EXISTENCIASINSUMOS] e WHERE e.[OfficeSupplyId] = s.[Id]);

        UPDATE [MOVIMIENTOSINSUMOS] SET [WarehouseId] = @Target WHERE [WarehouseId] IS NULL;
    END;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261124221303_AddTransfersInTransitSuppliesAndFindings', N'10.0.12');
END;
GO

COMMIT;
GO

-- Revisión (solo lectura): insumos por almacén vs. total, y traspasos existentes con su tipo.
SELECT s.[Code], s.[Name], s.[Quantity] AS [Total], w.[FolioPrefix] AS [Almacen], e.[Quantity] AS [EnAlmacen], e.[QuantityInTransit] AS [EnTransito]
FROM [INSUMOSOFICINA] s LEFT JOIN [EXISTENCIASINSUMOS] e ON e.[OfficeSupplyId] = s.[Id] LEFT JOIN [WAREHOUSES] w ON w.[Id] = e.[WarehouseId]
ORDER BY s.[Code];
SELECT [Id], [Folio], [Kind], [Status], [HasDiscrepancies] FROM [WarehouseTransfers] ORDER BY [Id];
GO
