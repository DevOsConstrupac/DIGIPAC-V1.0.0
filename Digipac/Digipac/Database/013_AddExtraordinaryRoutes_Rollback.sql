-- REVERSIÓN de 20261125205301_AddExtraordinaryRoutes (vuelve a 20261125195544).
-- DESTRUCTIVO para lo nuevo de la Etapa 2 de logística: elimina RUTASEXTRAORDINARIAS (justificaciones, aprobaciones)
-- y la columna LOADS.RouteKind. Las cargas, sus pedidos y folios NO se borran: quedan como cargas manuales comunes.
-- Respaldar la base antes (COPY_ONLY). Idempotente.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 013_AddExtraordinaryRoutes_Rollback.sql
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261125205301_AddExtraordinaryRoutes')
BEGIN
    IF OBJECT_ID(N'RUTASEXTRAORDINARIAS', N'U') IS NOT NULL DROP TABLE [RUTASEXTRAORDINARIAS];

    -- El valor por omisión puede venir con nombre (este script) o autogenerado (migración EF): se busca por columna.
    DECLARE @default sysname = (
        SELECT dc.[name] FROM sys.default_constraints dc
        JOIN sys.columns c ON c.[object_id] = dc.parent_object_id AND c.column_id = dc.parent_column_id
        WHERE dc.parent_object_id = OBJECT_ID(N'LOADS') AND c.[name] = N'RouteKind');
    IF @default IS NOT NULL EXEC (N'ALTER TABLE [LOADS] DROP CONSTRAINT [' + @default + N'];');
    IF COL_LENGTH(N'LOADS', N'RouteKind') IS NOT NULL ALTER TABLE [LOADS] DROP COLUMN [RouteKind];

    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261125205301_AddExtraordinaryRoutes';
END;

COMMIT;
