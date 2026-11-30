-- REVERSIÓN de 20261125195544_AddDeliveryConsolidations (vuelve a 20261124235952).
-- DESTRUCTIVO para lo nuevo de la Etapa 1 de logística: elimina CONSOLIDADOSPEDIDOS y CONSOLIDADOS (agrupaciones e
-- historial de pedidos retirados). Los pedidos, las cargas y sus folios NO se tocan: cada pedido sigue en su carga
-- como parada individual. Respaldar la base antes (COPY_ONLY). Idempotente.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 012_AddDeliveryConsolidations_Rollback.sql
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261125195544_AddDeliveryConsolidations')
BEGIN
    DROP TABLE [CONSOLIDADOSPEDIDOS];
    DROP TABLE [CONSOLIDADOS];
    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261125195544_AddDeliveryConsolidations';
END;

COMMIT;
