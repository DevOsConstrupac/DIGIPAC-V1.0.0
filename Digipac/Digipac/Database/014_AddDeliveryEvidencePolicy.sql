-- Migración 20261125220116_AddDeliveryEvidencePolicy (Logística avanzada · Etapa 3 · evidencia fotográfica obligatoria).
-- * DELIVERYORDER.DeliveryMethod: Delivery (por omisión: todos los pedidos existentes, exige foto de entrega) o Pickup
--   (recoge en sucursal, exento).
-- * DELIVERYEVIDENCES: huella SHA-256, posición y precisión de captura, hora del dispositivo, carga, parada,
--   consolidado y estatus del pedido al subir la foto. Todas NULL: las evidencias anteriores no se tocan.
-- * INCIDENCIASLOGISTICA: excepciones autorizadas para revisión ({PREFIJO}-INC-000001); en esta etapa, entrega
--   cerrada sin foto con autorización del supervisor.
--
-- SOLO ADITIVA: columnas nuevas (NULL o con valor por omisión), una tabla nueva, índices y llaves foráneas. Sin relleno.
--
-- Estado (25/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre014.bak' WITH COPY_ONLY, INIT, CHECKSUM;
--   RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre014.bak' WITH CHECKSUM;
-- NO aplicar en LOGAPI_CON.
-- La migración EF hace lo mismo y la API la aplica al arrancar: en una base donde ya se corrió este script queda
-- registrada y EF no la repite.
-- Una sola transacción repartida en lotes (GO): SQL Server no compila un índice sobre una columna agregada en el mismo
-- lote. Con -b, cualquier error termina sqlcmd y la transacción abierta se revierte al cerrar la conexión.
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/014_AddDeliveryEvidencePolicy.sql
-- Idempotente. Requiere 013. Reversión: 014_AddDeliveryEvidencePolicy_Rollback.sql.
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261125205301_AddExtraordinaryRoutes')
    THROW 50014, N'Falta la migración 013 (rutas extraordinarias): aplica 013 primero.', 1;
GO

BEGIN TRANSACTION;
GO

-- 1) Columnas.
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261125220116_AddDeliveryEvidencePolicy')
BEGIN
    IF COL_LENGTH(N'DELIVERYORDER', N'DeliveryMethod') IS NULL
        ALTER TABLE [DELIVERYORDER] ADD [DeliveryMethod] nvarchar(20) NOT NULL CONSTRAINT [DF_DELIVERYORDER_DeliveryMethod] DEFAULT N'Delivery';
    IF COL_LENGTH(N'DELIVERYEVIDENCES', N'AccuracyMeters') IS NULL ALTER TABLE [DELIVERYEVIDENCES] ADD [AccuracyMeters] decimal(9,2) NULL;
    IF COL_LENGTH(N'DELIVERYEVIDENCES', N'ConsolidationId') IS NULL ALTER TABLE [DELIVERYEVIDENCES] ADD [ConsolidationId] int NULL;
    IF COL_LENGTH(N'DELIVERYEVIDENCES', N'DeviceCapturedAtUtc') IS NULL ALTER TABLE [DELIVERYEVIDENCES] ADD [DeviceCapturedAtUtc] datetime2 NULL;
    IF COL_LENGTH(N'DELIVERYEVIDENCES', N'Latitude') IS NULL ALTER TABLE [DELIVERYEVIDENCES] ADD [Latitude] decimal(9,6) NULL;
    IF COL_LENGTH(N'DELIVERYEVIDENCES', N'LoadId') IS NULL ALTER TABLE [DELIVERYEVIDENCES] ADD [LoadId] int NULL;
    IF COL_LENGTH(N'DELIVERYEVIDENCES', N'Longitude') IS NULL ALTER TABLE [DELIVERYEVIDENCES] ADD [Longitude] decimal(9,6) NULL;
    IF COL_LENGTH(N'DELIVERYEVIDENCES', N'OrderStatusAtUpload') IS NULL ALTER TABLE [DELIVERYEVIDENCES] ADD [OrderStatusAtUpload] nvarchar(30) NULL;
    IF COL_LENGTH(N'DELIVERYEVIDENCES', N'Sha256') IS NULL ALTER TABLE [DELIVERYEVIDENCES] ADD [Sha256] nvarchar(64) NULL;
    IF COL_LENGTH(N'DELIVERYEVIDENCES', N'StopSequence') IS NULL ALTER TABLE [DELIVERYEVIDENCES] ADD [StopSequence] int NULL;
END;
GO

-- 2) Tabla de incidencias.
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261125220116_AddDeliveryEvidencePolicy')
   AND OBJECT_ID(N'INCIDENCIASLOGISTICA', N'U') IS NULL
BEGIN
    CREATE TABLE [INCIDENCIASLOGISTICA] (
        [Id] int NOT NULL IDENTITY,
        [Type] nvarchar(30) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [OrderId] int NULL,
        [LoadId] int NULL,
        [WarehouseId] int NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [RaisedByUserId] nvarchar(100) NOT NULL,
        [RaisedAtUtc] datetime2 NOT NULL,
        [ResolvedByUserId] nvarchar(100) NULL,
        [ResolvedAtUtc] datetime2 NULL,
        [ResolutionNotes] nvarchar(1000) NULL,
        [FolioPrefix] nvarchar(5) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_INCIDENCIASLOGISTICA] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_INCIDENCIASLOGISTICA_DELIVERYORDER_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_INCIDENCIASLOGISTICA_LOADS_LoadId] FOREIGN KEY ([LoadId]) REFERENCES [LOADS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_INCIDENCIASLOGISTICA_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

-- 3) Índices y llaves foráneas (sobre las columnas del lote 1).
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261125220116_AddDeliveryEvidencePolicy')
BEGIN
    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'IX_DELIVERYEVIDENCES_ConsolidationId' AND [object_id] = OBJECT_ID(N'DELIVERYEVIDENCES'))
        CREATE INDEX [IX_DELIVERYEVIDENCES_ConsolidationId] ON [DELIVERYEVIDENCES] ([ConsolidationId]);
    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'IX_DELIVERYEVIDENCES_LoadId' AND [object_id] = OBJECT_ID(N'DELIVERYEVIDENCES'))
        CREATE INDEX [IX_DELIVERYEVIDENCES_LoadId] ON [DELIVERYEVIDENCES] ([LoadId]);
    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'IX_DELIVERYEVIDENCES_OrderId_UploadedAtUtc' AND [object_id] = OBJECT_ID(N'DELIVERYEVIDENCES'))
        CREATE INDEX [IX_DELIVERYEVIDENCES_OrderId_UploadedAtUtc] ON [DELIVERYEVIDENCES] ([OrderId], [UploadedAtUtc]);
    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'IX_DELIVERYEVIDENCES_Sha256' AND [object_id] = OBJECT_ID(N'DELIVERYEVIDENCES'))
        CREATE INDEX [IX_DELIVERYEVIDENCES_Sha256] ON [DELIVERYEVIDENCES] ([Sha256]);
    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'IX_INCIDENCIASLOGISTICA_LoadId' AND [object_id] = OBJECT_ID(N'INCIDENCIASLOGISTICA'))
        CREATE INDEX [IX_INCIDENCIASLOGISTICA_LoadId] ON [INCIDENCIASLOGISTICA] ([LoadId]);
    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'IX_INCIDENCIASLOGISTICA_OrderId_Type' AND [object_id] = OBJECT_ID(N'INCIDENCIASLOGISTICA'))
        CREATE INDEX [IX_INCIDENCIASLOGISTICA_OrderId_Type] ON [INCIDENCIASLOGISTICA] ([OrderId], [Type]);
    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'IX_INCIDENCIASLOGISTICA_Status_RaisedAtUtc' AND [object_id] = OBJECT_ID(N'INCIDENCIASLOGISTICA'))
        CREATE INDEX [IX_INCIDENCIASLOGISTICA_Status_RaisedAtUtc] ON [INCIDENCIASLOGISTICA] ([Status], [RaisedAtUtc]);
    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'IX_INCIDENCIASLOGISTICA_WarehouseId' AND [object_id] = OBJECT_ID(N'INCIDENCIASLOGISTICA'))
        CREATE INDEX [IX_INCIDENCIASLOGISTICA_WarehouseId] ON [INCIDENCIASLOGISTICA] ([WarehouseId]);
    IF OBJECT_ID(N'FK_DELIVERYEVIDENCES_CONSOLIDADOS_ConsolidationId', N'F') IS NULL
        ALTER TABLE [DELIVERYEVIDENCES] ADD CONSTRAINT [FK_DELIVERYEVIDENCES_CONSOLIDADOS_ConsolidationId]
            FOREIGN KEY ([ConsolidationId]) REFERENCES [CONSOLIDADOS] ([Id]) ON DELETE NO ACTION;
    IF OBJECT_ID(N'FK_DELIVERYEVIDENCES_LOADS_LoadId', N'F') IS NULL
        ALTER TABLE [DELIVERYEVIDENCES] ADD CONSTRAINT [FK_DELIVERYEVIDENCES_LOADS_LoadId]
            FOREIGN KEY ([LoadId]) REFERENCES [LOADS] ([Id]) ON DELETE NO ACTION;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125220116_AddDeliveryEvidencePolicy', N'10.0.12');
END;
GO

COMMIT;
GO


-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.tables WHERE [name] = N'INCIDENCIASLOGISTICA') AS [TablaIncidencias],
       (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'DELIVERYEVIDENCES')
            AND [name] IN (N'Sha256', N'Latitude', N'Longitude', N'AccuracyMeters', N'DeviceCapturedAtUtc', N'LoadId', N'StopSequence', N'ConsolidationId', N'OrderStatusAtUpload')) AS [ColumnasEvidencia],
       (SELECT COUNT(*) FROM [DELIVERYORDER] WHERE [DeliveryMethod] <> N'Delivery') AS [PedidosNoDomicilio],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261125220116_AddDeliveryEvidencePolicy') AS [Registrada];
GO
