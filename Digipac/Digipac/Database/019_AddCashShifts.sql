-- Migración 20261127001022_AddCashShifts (Compras/Tesorería · Etapa 4 · caja por turno).
-- * CORTECAJA: turno por cajero sobre el mismo corte (CashierUserId, OpenedByUserId, fondo inicial OpeningFloat), efectivo
--   esperado congelado al contar, tarjeta y transferencia declaradas con su diferencia, motivo y aprobación de Supervisor.
--   Nuevo estatus 'PendingApproval' (diferencia fuera de umbral). Índice único filtrado: un turno abierto por cajero.
--   Los cortes existentes quedan como «sucursal/día» (CashierUserId NULL, OpeningFloat 0): nada cambia para ellos.
-- * MOVIMIENTOSCAJA: ingresos y retiros parciales (sangrías) del turno; el retiro puede entregarse a una cuenta de
--   tesorería (TreasuryAccountId / TreasuryMovementId).
-- * ARQUEOSCAJA: conteo ciego por denominación (JSON) con su total.
-- Ventas no cambian mientras CashRegister:RequireOpenShift = false (valor por omisión).
--
-- SOLO ADITIVA: 11 columnas (NULL o con valor por omisión) y 2 tablas nuevas. Sin relleno de datos.
--
-- Estado (26/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre019.bak' WITH COPY_ONLY, INIT, CHECKSUM;
--   RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre019.bak' WITH CHECKSUM;
-- NO aplicar en LOGAPI_CON.
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/019_AddCashShifts.sql
-- Idempotente. Requiere 018. Reversión: 019_AddCashShifts_Rollback.sql.
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126193731_AddTreasuryAndExpenses')
    THROW 50019, N'Falta la migración 018 (tesorería y gastos): aplica 018 primero.', 1;
GO

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261127001022_AddCashShifts')
BEGIN
    -- CORTECAJA
    IF COL_LENGTH(N'CORTECAJA', N'ApprovedAtUtc') IS NULL ALTER TABLE [CORTECAJA] ADD [ApprovedAtUtc] datetime2 NULL;
    IF COL_LENGTH(N'CORTECAJA', N'ApprovedByUserId') IS NULL ALTER TABLE [CORTECAJA] ADD [ApprovedByUserId] nvarchar(100) NULL;
    IF COL_LENGTH(N'CORTECAJA', N'CardDifference') IS NULL ALTER TABLE [CORTECAJA] ADD [CardDifference] decimal(18,2) NULL;
    IF COL_LENGTH(N'CORTECAJA', N'CashierUserId') IS NULL ALTER TABLE [CORTECAJA] ADD [CashierUserId] nvarchar(100) NULL;
    IF COL_LENGTH(N'CORTECAJA', N'DeclaredCard') IS NULL ALTER TABLE [CORTECAJA] ADD [DeclaredCard] decimal(18,2) NULL;
    IF COL_LENGTH(N'CORTECAJA', N'DeclaredTransfer') IS NULL ALTER TABLE [CORTECAJA] ADD [DeclaredTransfer] decimal(18,2) NULL;
    IF COL_LENGTH(N'CORTECAJA', N'DifferenceReason') IS NULL ALTER TABLE [CORTECAJA] ADD [DifferenceReason] nvarchar(500) NULL;
    IF COL_LENGTH(N'CORTECAJA', N'ExpectedCash') IS NULL ALTER TABLE [CORTECAJA] ADD [ExpectedCash] decimal(18,2) NULL;
    IF COL_LENGTH(N'CORTECAJA', N'OpenedByUserId') IS NULL ALTER TABLE [CORTECAJA] ADD [OpenedByUserId] nvarchar(100) NULL;
    IF COL_LENGTH(N'CORTECAJA', N'OpeningFloat') IS NULL
        ALTER TABLE [CORTECAJA] ADD [OpeningFloat] decimal(18,2) NOT NULL CONSTRAINT [DF_CORTECAJA_OpeningFloat] DEFAULT 0.0;
    IF COL_LENGTH(N'CORTECAJA', N'TransferDifference') IS NULL ALTER TABLE [CORTECAJA] ADD [TransferDifference] decimal(18,2) NULL;

    -- ARQUEOSCAJA
    IF OBJECT_ID(N'ARQUEOSCAJA', N'U') IS NULL
    BEGIN
        CREATE TABLE [ARQUEOSCAJA] (
            [Id] int NOT NULL IDENTITY,
            [CashRegisterCutId] int NOT NULL,
            [DenominationsJson] nvarchar(2000) NOT NULL,
            [CountedTotal] decimal(18,2) NOT NULL,
            [CountedByUserId] nvarchar(100) NOT NULL,
            [CountedAtUtc] datetime2 NOT NULL,
            CONSTRAINT [PK_ARQUEOSCAJA] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_ARQUEOSCAJA_CORTECAJA_CashRegisterCutId] FOREIGN KEY ([CashRegisterCutId]) REFERENCES [CORTECAJA] ([Id]) ON DELETE CASCADE
        );
        CREATE INDEX [IX_ARQUEOSCAJA_CashRegisterCutId] ON [ARQUEOSCAJA] ([CashRegisterCutId]);
    END;

    -- MOVIMIENTOSCAJA
    IF OBJECT_ID(N'MOVIMIENTOSCAJA', N'U') IS NULL
    BEGIN
        CREATE TABLE [MOVIMIENTOSCAJA] (
            [Id] int NOT NULL IDENTITY,
            [CashRegisterCutId] int NOT NULL,
            [Kind] nvarchar(20) NOT NULL,
            [Amount] decimal(18,2) NOT NULL,
            [Reason] nvarchar(300) NOT NULL,
            [Reference] nvarchar(60) NULL,
            [TreasuryAccountId] int NULL,
            [TreasuryMovementId] int NULL,
            [CreatedByUserId] nvarchar(100) NOT NULL,
            [CreatedAtUtc] datetime2 NOT NULL,
            CONSTRAINT [PK_MOVIMIENTOSCAJA] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_MOVIMIENTOSCAJA_CORTECAJA_CashRegisterCutId] FOREIGN KEY ([CashRegisterCutId]) REFERENCES [CORTECAJA] ([Id]) ON DELETE CASCADE,
            CONSTRAINT [FK_MOVIMIENTOSCAJA_CUENTASTESORERIA_TreasuryAccountId] FOREIGN KEY ([TreasuryAccountId]) REFERENCES [CUENTASTESORERIA] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_MOVIMIENTOSCAJA_MOVIMIENTOSTESORERIA_TreasuryMovementId] FOREIGN KEY ([TreasuryMovementId]) REFERENCES [MOVIMIENTOSTESORERIA] ([Id]) ON DELETE NO ACTION
        );
        CREATE INDEX [IX_MOVIMIENTOSCAJA_CashRegisterCutId] ON [MOVIMIENTOSCAJA] ([CashRegisterCutId]);
        CREATE INDEX [IX_MOVIMIENTOSCAJA_TreasuryAccountId] ON [MOVIMIENTOSCAJA] ([TreasuryAccountId]);
        CREATE INDEX [IX_MOVIMIENTOSCAJA_TreasuryMovementId] ON [MOVIMIENTOSCAJA] ([TreasuryMovementId]);
    END;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127001022_AddCashShifts', N'10.0.12');
END;

COMMIT;
GO

-- El índice filtrado usa las columnas recién creadas: va en su propio lote (el compilador ya las conoce).
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'UX_CORTECAJA_CashierOpen' AND [object_id] = OBJECT_ID(N'CORTECAJA'))
    CREATE UNIQUE INDEX [UX_CORTECAJA_CashierOpen] ON [CORTECAJA] ([CashierUserId]) WHERE [CashierUserId] IS NOT NULL AND [Status] = 'Open';
GO

-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'CORTECAJA')
            AND [name] IN (N'ApprovedAtUtc', N'ApprovedByUserId', N'CardDifference', N'CashierUserId', N'DeclaredCard', N'DeclaredTransfer',
                           N'DifferenceReason', N'ExpectedCash', N'OpenedByUserId', N'OpeningFloat', N'TransferDifference')) AS [ColumnasCorte],
       (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'MOVIMIENTOSCAJA', N'ARQUEOSCAJA')) AS [TablasNuevas],
       (SELECT COUNT(*) FROM sys.indexes WHERE [name] = N'UX_CORTECAJA_CashierOpen') AS [IndiceTurno],
       (SELECT COUNT(*) FROM [CORTECAJA]) AS [Cortes],
       (SELECT COUNT(*) FROM [CORTECAJA] WHERE [CashierUserId] IS NOT NULL) AS [Turnos],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261127001022_AddCashShifts') AS [Registrada];
GO
