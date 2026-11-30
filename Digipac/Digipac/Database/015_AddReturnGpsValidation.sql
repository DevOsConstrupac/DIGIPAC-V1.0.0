-- Migración 20261126002121_AddReturnGpsValidation (Logística avanzada · Etapa 4 · validación GPS y cierre previo del retorno).
-- * LOADS: precisión, distancia a la sucursal de llegada, hora de la lectura GPS del dispositivo, resultado de la lectura
--   (Valid / Missing / Stale / Inaccurate / OutOfRange / NoWarehouseLocation), validación (Validated / Override),
--   material no entregado declarado y, si hubo autorización del supervisor, quién y por qué.
-- * Las incidencias del retorno (ReturnWithoutGps / ReturnOutOfRange) reutilizan INCIDENCIASLOGISTICA (014): sin tabla nueva.
--
-- SOLO ADITIVA: 8 columnas NULL en LOADS. Sin relleno: las cargas ya retornadas quedan con NULL (sin validación GPS).
--
-- Estado (25/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre015.bak' WITH COPY_ONLY, INIT, CHECKSUM;
--   RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre015.bak' WITH CHECKSUM;
-- NO aplicar en LOGAPI_CON.
-- La migración EF hace lo mismo y la API la aplica al arrancar: en una base donde ya se corrió este script queda
-- registrada y EF no la repite.
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/015_AddReturnGpsValidation.sql
-- Idempotente. Requiere 014. Reversión: 015_AddReturnGpsValidation_Rollback.sql.
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261125220116_AddDeliveryEvidencePolicy')
    THROW 50015, N'Falta la migración 014 (evidencia fotográfica): aplica 014 primero.', 1;
GO

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126002121_AddReturnGpsValidation')
BEGIN
    IF COL_LENGTH(N'LOADS', N'ReturnAccuracyMeters') IS NULL ALTER TABLE [LOADS] ADD [ReturnAccuracyMeters] decimal(9,2) NULL;
    IF COL_LENGTH(N'LOADS', N'ReturnDistanceMeters') IS NULL ALTER TABLE [LOADS] ADD [ReturnDistanceMeters] decimal(10,2) NULL;
    IF COL_LENGTH(N'LOADS', N'ReturnGpsCapturedAtUtc') IS NULL ALTER TABLE [LOADS] ADD [ReturnGpsCapturedAtUtc] datetime2 NULL;
    IF COL_LENGTH(N'LOADS', N'ReturnGpsStatus') IS NULL ALTER TABLE [LOADS] ADD [ReturnGpsStatus] nvarchar(30) NULL;
    IF COL_LENGTH(N'LOADS', N'ReturnOverrideByUserId') IS NULL ALTER TABLE [LOADS] ADD [ReturnOverrideByUserId] nvarchar(100) NULL;
    IF COL_LENGTH(N'LOADS', N'ReturnOverrideReason') IS NULL ALTER TABLE [LOADS] ADD [ReturnOverrideReason] nvarchar(1000) NULL;
    IF COL_LENGTH(N'LOADS', N'ReturnUndeliveredNotes') IS NULL ALTER TABLE [LOADS] ADD [ReturnUndeliveredNotes] nvarchar(1000) NULL;
    IF COL_LENGTH(N'LOADS', N'ReturnValidation') IS NULL ALTER TABLE [LOADS] ADD [ReturnValidation] nvarchar(20) NULL;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261126002121_AddReturnGpsValidation', N'10.0.12');
END;

COMMIT;
GO

-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'LOADS')
            AND [name] IN (N'ReturnAccuracyMeters', N'ReturnDistanceMeters', N'ReturnGpsCapturedAtUtc', N'ReturnGpsStatus',
                           N'ReturnOverrideByUserId', N'ReturnOverrideReason', N'ReturnUndeliveredNotes', N'ReturnValidation')) AS [ColumnasRetorno],
       (SELECT COUNT(*) FROM [LOADS]) AS [Cargas],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126002121_AddReturnGpsValidation') AS [Registrada];
GO
