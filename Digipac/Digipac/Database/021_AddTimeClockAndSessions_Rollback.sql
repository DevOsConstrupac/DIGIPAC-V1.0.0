-- REVERSIÓN de 20261130054305_AddTimeClockAndSessions (vuelve a 20261127043726).
-- DESTRUCTIVO para lo nuevo: elimina RELOJCHECADOR (historial de entradas/salidas y tiempo activo/inactivo) y
-- SESIONESUSUARIO (sesiones). Los tokens emitidos siguen siendo válidos hasta su vencimiento, pero la API anterior no
-- sabe renovarlos: cada usuario vuelve a iniciar sesión al vencer su token. No toca ninguna otra tabla.
-- Respaldar la base antes (COPY_ONLY) si se quiere conservar el historial del reloj checador. Idempotente.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 021_AddTimeClockAndSessions_Rollback.sql
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261130054305_AddTimeClockAndSessions')
BEGIN
    IF OBJECT_ID(N'RELOJCHECADOR', N'U') IS NOT NULL DROP TABLE [RELOJCHECADOR];
    IF OBJECT_ID(N'SESIONESUSUARIO', N'U') IS NOT NULL DROP TABLE [SESIONESUSUARIO];

    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261130054305_AddTimeClockAndSessions';
END;

COMMIT;
GO

-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'RELOJCHECADOR', N'SESIONESUSUARIO')) AS [TablasRestantes],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261130054305_AddTimeClockAndSessions') AS [Registrada];
GO
