-- Migración 20261125205301_AddExtraordinaryRoutes (Logística avanzada · Etapa 2 · rutas extraordinarias y urgentes).
-- * LOADS.RouteKind: Regular (por omisión, todas las cargas existentes), Extraordinary o Urgent.
-- * RUTASEXTRAORDINARIAS: una por carga extraordinaria/urgente ({PREFIJO}-REX-000001) con motivo, justificación,
--   prioridad, quién la solicitó, aprobación de Supervisor o Logística (cuatro ojos: nunca quien la solicitó), fecha
--   límite de aprobación (urgentes: mismo día), si se decidió después de la salida y kilómetros estimados.
--   La extraordinaria no sale a ruta sin aprobación; la urgente sale y queda con aprobación posterior pendiente.
--
-- SOLO ADITIVA: una columna con valor por omisión, una tabla nueva e índices. Sin relleno de datos.
--
-- Estado (25/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre013.bak' WITH COPY_ONLY, INIT, CHECKSUM;
--   RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre013.bak' WITH CHECKSUM;
-- NO aplicar en LOGAPI_CON.
-- La migración EF hace lo mismo y la API la aplica al arrancar: en una base donde ya se corrió este script queda
-- registrada y EF no la repite.
-- Ejecución manual (sqlcmd -I; -b detiene en el primer error y la transacción se revierte):
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/013_AddExtraordinaryRoutes.sql
-- Idempotente. Requiere 012. Reversión: 013_AddExtraordinaryRoutes_Rollback.sql.
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261125195544_AddDeliveryConsolidations')
    THROW 50013, N'Falta la migración 012 (consolidación): aplica 012 primero.', 1;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125205301_AddExtraordinaryRoutes'
) AND COL_LENGTH(N'LOADS', N'RouteKind') IS NULL
BEGIN
    ALTER TABLE [LOADS] ADD [RouteKind] nvarchar(20) NOT NULL CONSTRAINT [DF_LOADS_RouteKind] DEFAULT N'Regular';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125205301_AddExtraordinaryRoutes'
)
BEGIN
    CREATE TABLE [RUTASEXTRAORDINARIAS] (
        [Id] int NOT NULL IDENTITY,
        [LoadId] int NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Reason] nvarchar(20) NOT NULL,
        [Justification] nvarchar(1000) NOT NULL,
        [Priority] int NOT NULL,
        [WarehouseId] int NULL,
        [RequestedByUserId] nvarchar(100) NOT NULL,
        [RequestedAtUtc] datetime2 NOT NULL,
        [ApprovalStatus] nvarchar(20) NOT NULL,
        [ApprovalDueDate] date NOT NULL,
        [DecidedByUserId] nvarchar(100) NULL,
        [DecidedAtUtc] datetime2 NULL,
        [DecisionNotes] nvarchar(500) NULL,
        [DecidedAfterDispatch] bit NOT NULL,
        [EstimatedKm] decimal(9,2) NULL,
        [FolioPrefix] nvarchar(5) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_RUTASEXTRAORDINARIAS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RUTASEXTRAORDINARIAS_LOADS_LoadId] FOREIGN KEY ([LoadId]) REFERENCES [LOADS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RUTASEXTRAORDINARIAS_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125205301_AddExtraordinaryRoutes'
)
BEGIN
    CREATE INDEX [IX_RUTASEXTRAORDINARIAS_ApprovalStatus_ApprovalDueDate] ON [RUTASEXTRAORDINARIAS] ([ApprovalStatus], [ApprovalDueDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125205301_AddExtraordinaryRoutes'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RUTASEXTRAORDINARIAS_LoadId] ON [RUTASEXTRAORDINARIAS] ([LoadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125205301_AddExtraordinaryRoutes'
)
BEGIN
    CREATE INDEX [IX_RUTASEXTRAORDINARIAS_RequestedAtUtc] ON [RUTASEXTRAORDINARIAS] ([RequestedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125205301_AddExtraordinaryRoutes'
)
BEGIN
    CREATE INDEX [IX_RUTASEXTRAORDINARIAS_WarehouseId] ON [RUTASEXTRAORDINARIAS] ([WarehouseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125205301_AddExtraordinaryRoutes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125205301_AddExtraordinaryRoutes', N'10.0.12');
END;

COMMIT;
GO


-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.tables WHERE [name] = N'RUTASEXTRAORDINARIAS') AS [TablaNueva],
       (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'LOADS') AND [name] = N'RouteKind') AS [ColumnaRouteKind],
       (SELECT COUNT(*) FROM [LOADS] WHERE [RouteKind] <> N'Regular') AS [CargasNoRegulares],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261125205301_AddExtraordinaryRoutes') AS [Registrada];
GO
