-- Reversión de 015_AddReturnGpsValidation.sql (Logística avanzada · Etapa 4).
-- Quita las 8 columnas de validación GPS / cierre previo de LOADS y el registro de la migración. Se pierde lo que se
-- haya guardado en ellas (distancia, precisión, material declarado, autorizaciones); las incidencias de retorno en
-- INCIDENCIASLOGISTICA se conservan (pertenecen a 014).
-- Idempotente: se puede correr varias veces. NO correr en LOGAPI_CON.
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;

IF COL_LENGTH(N'LOADS', N'ReturnAccuracyMeters') IS NOT NULL ALTER TABLE [LOADS] DROP COLUMN [ReturnAccuracyMeters];
IF COL_LENGTH(N'LOADS', N'ReturnDistanceMeters') IS NOT NULL ALTER TABLE [LOADS] DROP COLUMN [ReturnDistanceMeters];
IF COL_LENGTH(N'LOADS', N'ReturnGpsCapturedAtUtc') IS NOT NULL ALTER TABLE [LOADS] DROP COLUMN [ReturnGpsCapturedAtUtc];
IF COL_LENGTH(N'LOADS', N'ReturnGpsStatus') IS NOT NULL ALTER TABLE [LOADS] DROP COLUMN [ReturnGpsStatus];
IF COL_LENGTH(N'LOADS', N'ReturnOverrideByUserId') IS NOT NULL ALTER TABLE [LOADS] DROP COLUMN [ReturnOverrideByUserId];
IF COL_LENGTH(N'LOADS', N'ReturnOverrideReason') IS NOT NULL ALTER TABLE [LOADS] DROP COLUMN [ReturnOverrideReason];
IF COL_LENGTH(N'LOADS', N'ReturnUndeliveredNotes') IS NOT NULL ALTER TABLE [LOADS] DROP COLUMN [ReturnUndeliveredNotes];
IF COL_LENGTH(N'LOADS', N'ReturnValidation') IS NOT NULL ALTER TABLE [LOADS] DROP COLUMN [ReturnValidation];

DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126002121_AddReturnGpsValidation';

COMMIT;
GO

SELECT (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'LOADS') AND [name] LIKE N'Return%') AS [ColumnasReturnRestantes],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126002121_AddReturnGpsValidation') AS [Registrada];
GO
