-- REVERSIÓN de 20261124235952_AddInventoryAuditOrders (vuelve a 20261124225357).
-- DESTRUCTIVO para lo nuevo de la Etapa 5: elimina PARTIDASAUDITORIA y ORDENESAUDITORIA (conteos y textos capturados).
-- Los HALLAZGOS que ya se hayan generado al cerrar auditorías se conservan (quedan con su folio de origen en SourceFolio),
-- igual que los ajustes de kárdex aplicados. Respaldar la base antes (COPY_ONLY). Idempotente.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 011_AddInventoryAuditOrders_Rollback.sql
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders')
BEGIN
    DROP TABLE [PARTIDASAUDITORIA];
    DROP TABLE [ORDENESAUDITORIA];
    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124235952_AddInventoryAuditOrders';
END;

COMMIT;
