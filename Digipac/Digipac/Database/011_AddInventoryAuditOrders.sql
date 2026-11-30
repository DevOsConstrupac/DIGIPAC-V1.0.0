-- Migración 20261124235952_AddInventoryAuditOrders (Etapa 5 · auditorías, conteos y hallazgos).
-- * ORDENESAUDITORIA: auditoría o conteo programado de un almacén (cíclico, total o de insumos) con auditor, fecha programada,
--   estatus Programada → En conteo → En revisión → Cerrada/Cancelada, recordatorios (ReminderSentAtUtc / OverdueNotifiedDate)
--   y si al cerrar se aplicaron ajustes (cuatro ojos).
-- * PARTIDASAUDITORIA: existencia del sistema congelada al iniciar (conteo ciego), cantidad contada, texto del hallazgo
--   capturado en la tabla, hallazgo generado (HALLAZGOS) y ajuste aplicado.
-- Los hallazgos por sucursal y por inventario usan HALLAZGOS (migración 009); no cambia su esquema.
--
-- SOLO ADITIVA: dos tablas nuevas e índices. Sin relleno. No modifica datos existentes.
--
-- Estado (24/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre011.bak' WITH COPY_ONLY, INIT, CHECKSUM;
-- NO aplicar en LOGAPI_CON.
-- La migración EF hace lo mismo y la API la aplica al arrancar: en una base donde ya se corrió este script queda
-- registrada y EF no la repite.
-- Ejecución manual (QUOTED_IDENTIFIER ON, sqlcmd -I; -b detiene en el primer error y la transacción se revierte):
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/011_AddInventoryAuditOrders.sql
-- Idempotente. Requiere 010. Reversión: 011_AddInventoryAuditOrders_Rollback.sql.
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124225357_AddDepartmentsAndSupplyReplenishment')
    THROW 50011, N'Falta la migración 010 (departamentos): aplica 010 primero.', 1;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders'
)
BEGIN
    CREATE TABLE [ORDENESAUDITORIA] (
        [Id] int NOT NULL IDENTITY,
        [WarehouseId] int NOT NULL,
        [Type] nvarchar(20) NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [MaterialGroup] nvarchar(100) NULL,
        [ScheduledDate] datetime2 NOT NULL,
        [AuditorUserId] nvarchar(100) NULL,
        [Status] nvarchar(20) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedByUserId] nvarchar(100) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [StartedAtUtc] datetime2 NULL,
        [StartedByUserId] nvarchar(100) NULL,
        [SubmittedAtUtc] datetime2 NULL,
        [SubmittedByUserId] nvarchar(100) NULL,
        [ClosedAtUtc] datetime2 NULL,
        [ClosedByUserId] nvarchar(100) NULL,
        [AdjustmentsApplied] bit NOT NULL,
        [ClosingNotes] nvarchar(1000) NULL,
        [CancellationReason] nvarchar(500) NULL,
        [ReminderSentAtUtc] datetime2 NULL,
        [OverdueNotifiedDate] datetime2 NULL,
        [FolioPrefix] nvarchar(5) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ORDENESAUDITORIA] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ORDENESAUDITORIA_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders'
)
BEGIN
    CREATE TABLE [PARTIDASAUDITORIA] (
        [Id] int NOT NULL IDENTITY,
        [InventoryAuditOrderId] int NOT NULL,
        [MaterialId] int NULL,
        [OfficeSupplyId] int NULL,
        [DepartmentId] int NULL,
        [ItemKey] nvarchar(100) NOT NULL,
        [Description] nvarchar(300) NOT NULL,
        [UnitOfMeasure] nvarchar(30) NOT NULL,
        [SystemQuantity] decimal(18,3) NULL,
        [CountedQuantity] decimal(18,3) NULL,
        [CountedByUserId] nvarchar(100) NULL,
        [CountedAtUtc] datetime2 NULL,
        [FindingText] nvarchar(1000) NULL,
        [FindingId] int NULL,
        [AdjustedQuantity] decimal(18,3) NULL,
        CONSTRAINT [PK_PARTIDASAUDITORIA] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PARTIDASAUDITORIA_DEPARTAMENTOS_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [DEPARTAMENTOS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PARTIDASAUDITORIA_HALLAZGOS_FindingId] FOREIGN KEY ([FindingId]) REFERENCES [HALLAZGOS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PARTIDASAUDITORIA_INSUMOSOFICINA_OfficeSupplyId] FOREIGN KEY ([OfficeSupplyId]) REFERENCES [INSUMOSOFICINA] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PARTIDASAUDITORIA_MATERIALS_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [MATERIALS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PARTIDASAUDITORIA_ORDENESAUDITORIA_InventoryAuditOrderId] FOREIGN KEY ([InventoryAuditOrderId]) REFERENCES [ORDENESAUDITORIA] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders'
)
BEGIN
    CREATE INDEX [IX_ORDENESAUDITORIA_Status_ScheduledDate] ON [ORDENESAUDITORIA] ([Status], [ScheduledDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders'
)
BEGIN
    CREATE INDEX [IX_ORDENESAUDITORIA_WarehouseId_Status] ON [ORDENESAUDITORIA] ([WarehouseId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders'
)
BEGIN
    CREATE INDEX [IX_PARTIDASAUDITORIA_DepartmentId] ON [PARTIDASAUDITORIA] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders'
)
BEGIN
    CREATE INDEX [IX_PARTIDASAUDITORIA_FindingId] ON [PARTIDASAUDITORIA] ([FindingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders'
)
BEGIN
    CREATE INDEX [IX_PARTIDASAUDITORIA_InventoryAuditOrderId] ON [PARTIDASAUDITORIA] ([InventoryAuditOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders'
)
BEGIN
    CREATE INDEX [IX_PARTIDASAUDITORIA_MaterialId] ON [PARTIDASAUDITORIA] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders'
)
BEGIN
    CREATE INDEX [IX_PARTIDASAUDITORIA_OfficeSupplyId] ON [PARTIDASAUDITORIA] ([OfficeSupplyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261124235952_AddInventoryAuditOrders', N'10.0.12');
END;

COMMIT;
GO


-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'ORDENESAUDITORIA', N'PARTIDASAUDITORIA')) AS [TablasNuevas],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders') AS [Registrada];
GO
