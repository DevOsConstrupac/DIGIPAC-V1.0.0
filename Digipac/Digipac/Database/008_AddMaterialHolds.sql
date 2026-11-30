-- Migración 20261124212300_AddMaterialHolds (Etapa 2 · apartado físico de material).
-- APARTADOS: separación física del material reservado para un pedido (o para el traspaso que lo surte), con estatus
--   Pending (Por apartar) → Held (Apartado: ubicación/zona + responsable) → ReadyForReview (Listo para revisión o conteo
--   de material) → Verified (conteo conforme); cierres automáticos Delivered / Released / Transferred desde el kárdex.
-- APARTADOSHISTORIAL: cada cambio de estatus, ubicación o cantidad (usuario, fecha, notas).
-- La API mantiene la cantidad abierta de cada pedido × almacén × material igual a su reserva pendiente en el kárdex.
--
-- SOLO ADITIVA: crea dos tablas nuevas e inserta un apartado «Pending» por cada reserva vigente (relleno). No modifica
-- INVENTORYMOVEMENTS, WAREHOUSESTOCKS ni ningún documento.
--
-- Estado (24/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre008.bak' WITH COPY_ONLY, INIT, CHECKSUM;
-- NO aplicar en LOGAPI_CON.
-- La migración EF hace lo mismo y la API la aplica al arrancar: en una base donde ya se corrió este script queda
-- registrada y EF no la repite.
-- Ejecución manual (QUOTED_IDENTIFIER ON, sqlcmd -I; -b detiene en el primer error y la transacción se revierte):
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/008_AddMaterialHolds.sql
-- Idempotente: cada lote se omite si la migración ya está en __EFMigrationsHistory.
-- Requiere 20261124195517_AddWarehouseFolioPrefixAndTraceability (007). Reversión: 008_AddMaterialHolds_Rollback.sql.
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRANSACTION;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124195517_AddWarehouseFolioPrefixAndTraceability')
    THROW 50008, N'Falta la migración 007 (prefijo de almacén): aplica 007_AddWarehouseFolioPrefixAndTraceability.sql primero.', 1;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124212300_AddMaterialHolds')
BEGIN
    CREATE TABLE [APARTADOS] (
        [Id] int NOT NULL IDENTITY,
        [WarehouseId] int NOT NULL,
        [MaterialId] int NOT NULL,
        [DeliveryOrderId] int NOT NULL,
        [Source] nvarchar(20) NOT NULL,
        [WarehouseTransferId] int NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [CountedQuantity] decimal(18,3) NULL,
        [Status] nvarchar(30) NOT NULL,
        [Location] nvarchar(150) NULL,
        [ResponsibleUserId] nvarchar(100) NULL,
        [Notes] nvarchar(500) NULL,
        [DocumentFolio] nvarchar(100) NULL,
        [FolioPrefix] nvarchar(5) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [HeldAtUtc] datetime2 NULL,
        [ReadyAtUtc] datetime2 NULL,
        [VerifiedAtUtc] datetime2 NULL,
        [ClosedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_APARTADOS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_APARTADOS_DELIVERYORDER_DeliveryOrderId] FOREIGN KEY ([DeliveryOrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_APARTADOS_MATERIALS_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [MATERIALS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_APARTADOS_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_APARTADOS_WarehouseTransfers_WarehouseTransferId] FOREIGN KEY ([WarehouseTransferId]) REFERENCES [WarehouseTransfers] ([Id]) ON DELETE NO ACTION
    );

    CREATE TABLE [APARTADOSHISTORIAL] (
        [Id] bigint NOT NULL IDENTITY,
        [MaterialHoldId] int NOT NULL,
        [FromStatus] nvarchar(30) NULL,
        [ToStatus] nvarchar(30) NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [Location] nvarchar(150) NULL,
        [UserId] nvarchar(100) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_APARTADOSHISTORIAL] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_APARTADOSHISTORIAL_APARTADOS_MaterialHoldId] FOREIGN KEY ([MaterialHoldId]) REFERENCES [APARTADOS] ([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_APARTADOS_DeliveryOrderId_WarehouseId_MaterialId] ON [APARTADOS] ([DeliveryOrderId], [WarehouseId], [MaterialId]);
    CREATE INDEX [IX_APARTADOS_DocumentFolio] ON [APARTADOS] ([DocumentFolio]);
    CREATE INDEX [IX_APARTADOS_MaterialId] ON [APARTADOS] ([MaterialId]);
    CREATE INDEX [IX_APARTADOS_WarehouseId_Status] ON [APARTADOS] ([WarehouseId], [Status]);
    CREATE INDEX [IX_APARTADOS_WarehouseTransferId] ON [APARTADOS] ([WarehouseTransferId]);
    CREATE INDEX [IX_APARTADOSHISTORIAL_MaterialHoldId_CreatedAtUtc] ON [APARTADOSHISTORIAL] ([MaterialHoldId], [CreatedAtUtc]);
END;
GO

-- Relleno: un apartado «Por apartar» por cada reserva vigente (misma regla que MaterialHoldSynchronizer en la API).
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124212300_AddMaterialHolds')
BEGIN
    ;WITH ledger AS (
        SELECT TRY_CAST(m.[ReferenceId] AS int) AS [OrderId], m.[WarehouseId], m.[MaterialId],
               SUM(CASE WHEN m.[MovementType] = N'SaleReservation' THEN ABS(m.[Quantity]) ELSE -ABS(m.[Quantity]) END) AS [Pending]
        FROM [INVENTORYMOVEMENTS] m
        WHERE m.[ReferenceType] = N'DeliveryOrder'
          AND m.[MovementType] IN (N'SaleReservation', N'ReservationRelease', N'SaleDispatch')
        GROUP BY TRY_CAST(m.[ReferenceId] AS int), m.[WarehouseId], m.[MaterialId]
    )
    INSERT INTO [APARTADOS] ([WarehouseId], [MaterialId], [DeliveryOrderId], [Source], [WarehouseTransferId], [Quantity],
                             [Status], [Notes], [DocumentFolio], [FolioPrefix], [CreatedAtUtc], [UpdatedAtUtc])
    SELECT l.[WarehouseId], l.[MaterialId], l.[OrderId],
           CASE WHEN t.[Id] IS NULL THEN N'Sale' ELSE N'Transfer' END, t.[Id], l.[Pending], N'Pending',
           N'Generado por la migración 008 a partir de la reserva vigente',
           CASE
               WHEN o.[ExternalFolio] IS NULL OR o.[ExternalFolio] LIKE N'TMP-%' THEN NULL
               WHEN v.[Pos] > 0 AND (v.[Pos] = 1 OR SUBSTRING(o.[ExternalFolio], v.[Pos] - 1, 1) = N'-')
                    AND CHARINDEX(N'-', o.[ExternalFolio], v.[Pos] + 6) > 0
                   THEN LEFT(o.[ExternalFolio], CHARINDEX(N'-', o.[ExternalFolio], v.[Pos] + 6) - 1)
               ELSE LEFT(o.[ExternalFolio], 100) END,
           w.[FolioPrefix], SYSUTCDATETIME(), SYSUTCDATETIME()
    FROM ledger l
    INNER JOIN [DELIVERYORDER] o ON o.[Id] = l.[OrderId]
    INNER JOIN [WAREHOUSES] w ON w.[Id] = l.[WarehouseId]
    CROSS APPLY (SELECT CHARINDEX(N'VENTA-', ISNULL(o.[ExternalFolio], N'')) AS [Pos]) v
    OUTER APPLY (
        SELECT TOP (1) tr.[Id] FROM [WarehouseTransfers] tr
        WHERE tr.[DeliveryOrderId] = l.[OrderId] AND tr.[SourceWarehouseId] = l.[WarehouseId] AND tr.[Status] IN (1, 2, 3)
        ORDER BY tr.[Id] DESC) t
    WHERE l.[OrderId] IS NOT NULL AND l.[Pending] > 0
      AND NOT EXISTS (SELECT 1 FROM [APARTADOS] h
                      WHERE h.[DeliveryOrderId] = l.[OrderId] AND h.[WarehouseId] = l.[WarehouseId] AND h.[MaterialId] = l.[MaterialId]);

    INSERT INTO [APARTADOSHISTORIAL] ([MaterialHoldId], [FromStatus], [ToStatus], [Quantity], [Location], [UserId], [Notes], [CreatedAtUtc])
    SELECT h.[Id], NULL, N'Pending', h.[Quantity], NULL, N'migracion-008', h.[Notes], h.[CreatedAtUtc]
    FROM [APARTADOS] h
    WHERE NOT EXISTS (SELECT 1 FROM [APARTADOSHISTORIAL] e WHERE e.[MaterialHoldId] = h.[Id]);

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261124212300_AddMaterialHolds', N'10.0.12');
END;
GO

COMMIT;
GO

-- Revisión (solo lectura): apartados abiertos por almacén vs. reserva del kárdex (deben coincidir).
SELECT w.[FolioPrefix] AS [Prefijo], w.[Name] AS [Almacen], COUNT(h.[Id]) AS [Apartados], SUM(h.[Quantity]) AS [CantidadApartada],
       (SELECT SUM(s.[QuantityReserved]) FROM [WAREHOUSESTOCKS] s WHERE s.[WarehouseId] = w.[Id]) AS [ReservadoEnExistencias]
FROM [APARTADOS] h INNER JOIN [WAREHOUSES] w ON w.[Id] = h.[WarehouseId]
WHERE h.[ClosedAtUtc] IS NULL
GROUP BY w.[Id], w.[FolioPrefix], w.[Name]
ORDER BY w.[Name];
GO
