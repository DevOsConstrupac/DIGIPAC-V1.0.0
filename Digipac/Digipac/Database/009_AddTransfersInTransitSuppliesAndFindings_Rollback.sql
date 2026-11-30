-- REVERSIÓN de 20261124221303_AddTransfersInTransitSuppliesAndFindings (vuelve a 20261124212300).
-- DESTRUCTIVO para lo nuevo de la Etapa 3: elimina HALLAZGOS y EXISTENCIASINSUMOS (existencia de insumos por almacén) y las
-- columnas de salida/recepción/cancelación de traspasos, tránsito de existencias y almacén de movimientos de insumos.
-- No toca el kárdex ni las existencias de mercancía. OJO: si ya hay traspasos despachados (en tránsito) o recibidos con el
-- flujo nuevo, su detalle de salida/recepción se pierde; y la cantidad en tránsito deja de verse (revisar antes).
-- Respaldar la base antes (COPY_ONLY). Idempotente: solo actúa si la migración está registrada.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 009_AddTransfersInTransitSuppliesAndFindings_Rollback.sql
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124221303_AddTransfersInTransitSuppliesAndFindings')
BEGIN
    ALTER TABLE [MOVIMIENTOSINSUMOS] DROP CONSTRAINT [FK_MOVIMIENTOSINSUMOS_WAREHOUSES_WarehouseId];
    ALTER TABLE [WarehouseTransferLines] DROP CONSTRAINT [FK_WarehouseTransferLines_INSUMOSOFICINA_OfficeSupplyId];

    DROP TABLE [HALLAZGOS];
    DROP TABLE [EXISTENCIASINSUMOS];

    DROP INDEX [IX_WarehouseTransfers_DestinationWarehouseId_Status] ON [WarehouseTransfers];
    DROP INDEX [IX_WarehouseTransfers_SourceWarehouseId_Status] ON [WarehouseTransfers];
    DROP INDEX [IX_WarehouseTransferLines_OfficeSupplyId] ON [WarehouseTransferLines];
    DROP INDEX [IX_MOVIMIENTOSINSUMOS_WarehouseId_CreatedAtUtc] ON [MOVIMIENTOSINSUMOS];
    DROP INDEX [IX_MOVIMIENTOSINSUMOS_WarehouseTransferId] ON [MOVIMIENTOSINSUMOS];

    -- Restricciones DEFAULT sin nombre fijo (HasDiscrepancies, Kind, QuantityInTransit).
    DECLARE @sql nvarchar(max) = N'';
    SELECT @sql += N'ALTER TABLE ' + QUOTENAME(OBJECT_NAME(d.[parent_object_id])) + N' DROP CONSTRAINT ' + QUOTENAME(d.[name]) + N';'
    FROM [sys].[default_constraints] d
    INNER JOIN [sys].[columns] c ON c.[object_id] = d.[parent_object_id] AND c.[column_id] = d.[parent_column_id]
    WHERE (d.[parent_object_id] = OBJECT_ID(N'[WarehouseTransfers]') AND c.[name] IN (N'HasDiscrepancies', N'Kind'))
       OR (d.[parent_object_id] = OBJECT_ID(N'[WAREHOUSESTOCKS]') AND c.[name] = N'QuantityInTransit');
    EXEC (@sql);

    ALTER TABLE [WarehouseTransfers] DROP COLUMN [CancellationReason], [CancelledAtUtc], [CancelledByUserId], [HasDiscrepancies],
        [Kind], [Notes], [ShippedAtUtc], [ShippedByUserId];
    ALTER TABLE [WarehouseTransferLines] DROP COLUMN [DiscrepancyNotes], [OfficeSupplyId], [ReceivedQuantity], [ShippedQuantity], [UnitCost];
    ALTER TABLE [WAREHOUSESTOCKS] DROP COLUMN [QuantityInTransit];
    ALTER TABLE [MOVIMIENTOSINSUMOS] DROP COLUMN [WarehouseId], [WarehouseTransferId];

    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124221303_AddTransfersInTransitSuppliesAndFindings';
END;

COMMIT;
