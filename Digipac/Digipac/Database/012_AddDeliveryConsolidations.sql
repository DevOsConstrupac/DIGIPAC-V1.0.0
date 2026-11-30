-- Migración 20261125195544_AddDeliveryConsolidations (Logística avanzada · Etapa 1 · consolidación tipo Mercado Libre).
-- * CONSOLIDADOS: parada única que agrupa pedidos con la misma dirección normalizada, el mismo cliente o direcciones a
--   menos del radio configurado (Logistics:Consolidation:RadiusMeters, 150 m por omisión), del mismo almacén de salida.
--   Guarda zona, motivo, clave de parada, peso total, la carga que lo lleva (LoadId, se enlaza sola al armar la carga),
--   quién lo creó o canceló y el prefijo de folio congelado ({PREFIJO}-CON-000001).
-- * CONSOLIDADOSPEDIDOS: pedidos del consolidado. Al sacar un pedido no se borra: queda fecha, usuario y motivo.
--   Índice único filtrado UX_CONSOLIDADOSPEDIDOS_Pedido_Vigente: un pedido solo puede estar en un consolidado vigente.
-- Cada pedido conserva su folio, su estatus y su historial; el consolidado solo agrupa.
--
-- SOLO ADITIVA: dos tablas nuevas e índices. Sin relleno. No modifica datos existentes.
--
-- Estado (25/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre012.bak' WITH COPY_ONLY, INIT, CHECKSUM;
-- NO aplicar en LOGAPI_CON.
-- La migración EF hace lo mismo y la API la aplica al arrancar: en una base donde ya se corrió este script queda
-- registrada y EF no la repite.
-- Ejecución manual (QUOTED_IDENTIFIER ON es obligatorio por el índice filtrado; sqlcmd -I; -b detiene en el primer
-- error y la transacción se revierte):
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/012_AddDeliveryConsolidations.sql
-- Idempotente. Requiere 011. Reversión: 012_AddDeliveryConsolidations_Rollback.sql.
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders')
    THROW 50012, N'Falta la migración 011 (auditorías de inventario): aplica 011 primero.', 1;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125195544_AddDeliveryConsolidations'
)
BEGIN
    CREATE TABLE [CONSOLIDADOS] (
        [Id] int NOT NULL IDENTITY,
        [WarehouseId] int NULL,
        [RouteDate] date NOT NULL,
        [Zone] nvarchar(20) NOT NULL,
        [Reason] nvarchar(20) NOT NULL,
        [StopKey] nvarchar(300) NOT NULL,
        [Customer] nvarchar(200) NOT NULL,
        [DeliveryAddress] nvarchar(500) NOT NULL,
        [Latitude] decimal(9,6) NULL,
        [Longitude] decimal(9,6) NULL,
        [TotalWeight] decimal(18,2) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [LoadId] int NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] nvarchar(100) NOT NULL,
        [CancelledAtUtc] datetime2 NULL,
        [CancelledByUserId] nvarchar(100) NULL,
        [CancellationReason] nvarchar(500) NULL,
        [FolioPrefix] nvarchar(5) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_CONSOLIDADOS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CONSOLIDADOS_LOADS_LoadId] FOREIGN KEY ([LoadId]) REFERENCES [LOADS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CONSOLIDADOS_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125195544_AddDeliveryConsolidations'
)
BEGIN
    CREATE TABLE [CONSOLIDADOSPEDIDOS] (
        [Id] int NOT NULL IDENTITY,
        [ConsolidationId] int NOT NULL,
        [OrderId] int NOT NULL,
        [AddedAtUtc] datetime2 NOT NULL,
        [AddedByUserId] nvarchar(100) NOT NULL,
        [RemovedAtUtc] datetime2 NULL,
        [RemovedByUserId] nvarchar(100) NULL,
        [RemovalReason] nvarchar(500) NULL,
        CONSTRAINT [PK_CONSOLIDADOSPEDIDOS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CONSOLIDADOSPEDIDOS_CONSOLIDADOS_ConsolidationId] FOREIGN KEY ([ConsolidationId]) REFERENCES [CONSOLIDADOS] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CONSOLIDADOSPEDIDOS_DELIVERYORDER_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125195544_AddDeliveryConsolidations'
)
BEGIN
    CREATE INDEX [IX_CONSOLIDADOS_LoadId] ON [CONSOLIDADOS] ([LoadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125195544_AddDeliveryConsolidations'
)
BEGIN
    CREATE INDEX [IX_CONSOLIDADOS_RouteDate_Status] ON [CONSOLIDADOS] ([RouteDate], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125195544_AddDeliveryConsolidations'
)
BEGIN
    CREATE INDEX [IX_CONSOLIDADOS_WarehouseId] ON [CONSOLIDADOS] ([WarehouseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125195544_AddDeliveryConsolidations'
)
BEGIN
    CREATE INDEX [IX_CONSOLIDADOSPEDIDOS_ConsolidationId] ON [CONSOLIDADOSPEDIDOS] ([ConsolidationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125195544_AddDeliveryConsolidations'
)
BEGIN
    CREATE UNIQUE INDEX [UX_CONSOLIDADOSPEDIDOS_Pedido_Vigente] ON [CONSOLIDADOSPEDIDOS] ([OrderId]) WHERE [RemovedAtUtc] IS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125195544_AddDeliveryConsolidations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125195544_AddDeliveryConsolidations', N'10.0.12');
END;

COMMIT;
GO


-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'CONSOLIDADOS', N'CONSOLIDADOSPEDIDOS')) AS [TablasNuevas],
       (SELECT COUNT(*) FROM sys.indexes WHERE [name] = N'UX_CONSOLIDADOSPEDIDOS_Pedido_Vigente' AND [has_filter] = 1) AS [IndiceFiltrado],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261125195544_AddDeliveryConsolidations') AS [Registrada];
GO
