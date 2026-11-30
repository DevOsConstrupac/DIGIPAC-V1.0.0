-- REVERSIÓN de 20261124195517_AddWarehouseFolioPrefixAndTraceability (vuelve a 20261123120000).
-- Elimina los índices y las columnas de prefijo / folio de documento. Las cantidades, saldos y folios de los documentos
-- no se tocan; los documentos emitidos después de aplicar 007 CONSERVAN su folio con prefijo (MER-VENTA-…), porque
-- ese folio quedó guardado en DELIVERYORDER.ExternalFolio / PURCHASEORDERS.Folio / WarehouseTransfers.Folio.
-- Se pierden los prefijos capturados y los folios congelados de cotizaciones, devoluciones, cargas y kárdex.
-- Respaldar la base antes (COPY_ONLY). Idempotente: solo actúa si la migración está registrada.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 007_AddWarehouseFolioPrefixAndTraceability_Rollback.sql
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124195517_AddWarehouseFolioPrefixAndTraceability')
BEGIN
    DROP INDEX [IX_WAREHOUSES_FolioPrefix] ON [WAREHOUSES];
    DROP INDEX [IX_INVENTORYMOVEMENTS_DocumentFolio] ON [INVENTORYMOVEMENTS];
    ALTER TABLE [WAREHOUSES] DROP COLUMN [FolioPrefix];
    ALTER TABLE [LOADS] DROP COLUMN [FolioPrefix];
    ALTER TABLE [INVENTORYMOVEMENTS] DROP COLUMN [DocumentFolio];
    ALTER TABLE [INVENTORYMOVEMENTS] DROP COLUMN [WarehousePrefix];
    ALTER TABLE [DEVOLUCIONESVENTA] DROP COLUMN [FolioPrefix];
    ALTER TABLE [COTIZACIONES] DROP COLUMN [FolioPrefix];

    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124195517_AddWarehouseFolioPrefixAndTraceability';
END;

COMMIT;
