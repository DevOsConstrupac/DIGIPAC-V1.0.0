-- Migración 20261130054305_AddTimeClockAndSessions (1.2.0 · sesión y reloj checador).
-- * SESIONESUSUARIO: una fila por inicio de sesión. El JWT lleva su Id (claim dgp_sid); /api/auth/refresh renueva el token
--   solo si la sesión sigue abierta y dentro de su límite de jornada (MaxExpiresAtUtc); /api/auth/logout la termina.
-- * RELOJCHECADOR: periodos entrada → salida por usuario (varios por día), con sucursal, última actividad, último latido y
--   los segundos ACTIVOS / INACTIVOS ya clasificados con el umbral vigente al abrir (IdleThresholdMinutes).
--   Índice único filtrado UX_RELOJCHECADOR_UserOpen: un solo periodo abierto por usuario.
--   Llaves a AUTHUSERS y WAREHOUSES sin cascada (el historial de asistencia no se borra con el usuario o la sucursal).
--
-- SOLO ADITIVA: 2 tablas nuevas. No modifica tablas existentes ni rellena datos.
--
-- Estado: aplicada en DIGIPAC_PRUEBA el 30/11/2026 (respaldos pre021 y pre021_apply). Pendiente en LOGAPI_CON (ver PlanDespliegue_1.2.0.md).
-- Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre021.bak' WITH COPY_ONLY, INIT, CHECKSUM;
--   RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre021.bak' WITH CHECKSUM;
-- En LOGAPI_CON solo con autorización explícita.
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/021_AddTimeClockAndSessions.sql
-- Idempotente. Requiere 020. Reversión: 021_AddTimeClockAndSessions_Rollback.sql.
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

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261127043726_AddReturnsAndQuarantine')
    THROW 50021, N'Falta la migración 020 (devoluciones y cuarentena): aplica 020 primero.', 1;
GO

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261130054305_AddTimeClockAndSessions')
BEGIN
    IF OBJECT_ID(N'RELOJCHECADOR', N'U') IS NULL
    BEGIN
        CREATE TABLE [RELOJCHECADOR] (
            [Id] bigint NOT NULL IDENTITY,
            [UserId] nvarchar(50) NOT NULL,
            [WarehouseId] int NULL,
            [BusinessDate] date NOT NULL,
            [ClockInAtUtc] datetime2 NOT NULL,
            [ClockOutAtUtc] datetime2 NULL,
            [LastActivityAtUtc] datetime2 NOT NULL,
            [LastSeenAtUtc] datetime2 NOT NULL,
            [ActiveSeconds] int NOT NULL,
            [IdleSeconds] int NOT NULL,
            [IdleThresholdMinutes] int NOT NULL,
            [ActivityCount] int NOT NULL,
            [HeartbeatCount] int NOT NULL,
            [Status] nvarchar(12) NOT NULL,
            [CloseReason] nvarchar(20) NULL,
            CONSTRAINT [PK_RELOJCHECADOR] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_RELOJCHECADOR_AUTHUSERS_UserId] FOREIGN KEY ([UserId]) REFERENCES [AUTHUSERS] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_RELOJCHECADOR_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
        );
        CREATE INDEX [IX_RELOJCHECADOR_BusinessDate_WarehouseId] ON [RELOJCHECADOR] ([BusinessDate], [WarehouseId]);
        CREATE INDEX [IX_RELOJCHECADOR_UserId_BusinessDate] ON [RELOJCHECADOR] ([UserId], [BusinessDate]);
        CREATE INDEX [IX_RELOJCHECADOR_WarehouseId] ON [RELOJCHECADOR] ([WarehouseId]);
        EXEC(N'CREATE UNIQUE INDEX [UX_RELOJCHECADOR_UserOpen] ON [RELOJCHECADOR] ([UserId]) WHERE [Status] = N''Open''');
    END;

    IF OBJECT_ID(N'SESIONESUSUARIO', N'U') IS NULL
    BEGIN
        CREATE TABLE [SESIONESUSUARIO] (
            [Id] uniqueidentifier NOT NULL,
            [UserId] nvarchar(50) NOT NULL,
            [StartedAtUtc] datetime2 NOT NULL,
            [TokenExpiresAtUtc] datetime2 NOT NULL,
            [MaxExpiresAtUtc] datetime2 NOT NULL,
            [LastRefreshAtUtc] datetime2 NOT NULL,
            [RefreshCount] int NOT NULL,
            [EndedAtUtc] datetime2 NULL,
            [EndReason] nvarchar(20) NULL,
            [IpAddress] nvarchar(64) NULL,
            [UserAgent] nvarchar(256) NULL,
            CONSTRAINT [PK_SESIONESUSUARIO] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_SESIONESUSUARIO_AUTHUSERS_UserId] FOREIGN KEY ([UserId]) REFERENCES [AUTHUSERS] ([Id]) ON DELETE CASCADE
        );
        CREATE INDEX [IX_SESIONESUSUARIO_UserId_EndedAtUtc] ON [SESIONESUSUARIO] ([UserId], [EndedAtUtc]);
    END;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130054305_AddTimeClockAndSessions', N'10.0.12');
END;

COMMIT;
GO

-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'RELOJCHECADOR', N'SESIONESUSUARIO')) AS [TablasNuevas],
       (SELECT COUNT(*) FROM sys.indexes WHERE [type] = 2 AND [object_id] IN (OBJECT_ID(N'RELOJCHECADOR'), OBJECT_ID(N'SESIONESUSUARIO'))) AS [Indices],
       (SELECT COUNT(*) FROM sys.indexes WHERE [name] = N'UX_RELOJCHECADOR_UserOpen' AND [is_unique] = 1 AND [has_filter] = 1) AS [UnicoFiltrado],
       (SELECT COUNT(*) FROM sys.foreign_keys WHERE [parent_object_id] IN (OBJECT_ID(N'RELOJCHECADOR'), OBJECT_ID(N'SESIONESUSUARIO'))) AS [LlavesForaneas],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261130054305_AddTimeClockAndSessions') AS [Registrada];
GO
