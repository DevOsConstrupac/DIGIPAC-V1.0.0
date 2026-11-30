-- REVERSIÓN de 20261124212300_AddMaterialHolds (vuelve a 20261124195517).
-- DESTRUCTIVO para el apartado físico: elimina APARTADOSHISTORIAL y APARTADOS con sus ubicaciones, responsables y
-- conteos. Las reservas del kárdex, las existencias y los documentos NO se tocan (el apartado es una capa operativa).
-- Respaldar la base antes (COPY_ONLY). Idempotente: solo actúa si la migración está registrada.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 008_AddMaterialHolds_Rollback.sql
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124212300_AddMaterialHolds')
BEGIN
    DROP TABLE [APARTADOSHISTORIAL];
    DROP TABLE [APARTADOS];
    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124212300_AddMaterialHolds';
END;

COMMIT;
