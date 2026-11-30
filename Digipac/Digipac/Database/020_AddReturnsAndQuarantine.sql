-- Migración 20261127043726_AddReturnsAndQuarantine (Etapa 5 · devoluciones).
-- * DEVOLUCIONESVENTA.ReasonCode (NULL): motivo del catálogo (Defective, WrongItem, DamagedInTransit, CustomerChangedMind,
--   Surplus, Other). PARTIDASDEVOLUCION.Condition ('Good' por omisión) y QuarantinedQuantity (0): lo dañado va a cuarentena.
-- * CUARENTENA: material dañado devuelto por un cliente, fuera de la existencia disponible hasta revisarlo (regresa a
--   existencia, merma o devolución al proveedor).
-- * DEVOLUCIONESPROVEEDOR ({PREFIJO}-DPR-000000) / PARTIDASDEVOLUCIONPROVEEDOR: devoluciones de recepciones facturadas con
--   doble autorización; salida de kárdex SupplierReturn (12) al costo de la recepción y saldo a favor.
-- * APLICACIONESDEVOLUCIONPROVEEDOR: saldo a favor aplicado a una factura (nota de crédito) o reembolsado a tesorería.
--   Las pólizas (201.01 contra 115.01; reembolso banco contra 201.01) van en POLIZASCONTABLES: sin tabla nueva.
--
-- SOLO ADITIVA: 3 columnas (NULL o con valor por omisión) y 4 tablas nuevas. Las devoluciones existentes quedan en 'Good'.
--
-- Estado (26/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre020.bak' WITH COPY_ONLY, INIT, CHECKSUM;
--   RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre020.bak' WITH CHECKSUM;
-- NO aplicar en LOGAPI_CON.
-- Idempotente. Requiere 019. Reversión: 020_AddReturnsAndQuarantine_Rollback.sql.
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261127001022_AddCashShifts')
    THROW 50020, N'Falta la migración 019 (caja por turno): aplica 019 primero.', 1;
GO

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261127043726_AddReturnsAndQuarantine')
BEGIN
    IF COL_LENGTH(N'PARTIDASDEVOLUCION', N'Condition') IS NULL
        ALTER TABLE [PARTIDASDEVOLUCION] ADD [Condition] nvarchar(10) NOT NULL CONSTRAINT [DF_PARTIDASDEVOLUCION_Condition] DEFAULT N'Good';
    IF COL_LENGTH(N'PARTIDASDEVOLUCION', N'QuarantinedQuantity') IS NULL
        ALTER TABLE [PARTIDASDEVOLUCION] ADD [QuarantinedQuantity] decimal(18,3) NOT NULL CONSTRAINT [DF_PARTIDASDEVOLUCION_QuarantinedQuantity] DEFAULT 0.0;
    IF COL_LENGTH(N'DEVOLUCIONESVENTA', N'ReasonCode') IS NULL ALTER TABLE [DEVOLUCIONESVENTA] ADD [ReasonCode] nvarchar(30) NULL;

    IF OBJECT_ID(N'CUARENTENA', N'U') IS NULL
    BEGIN
        CREATE TABLE [CUARENTENA] (
            [Id] int NOT NULL IDENTITY,
            [WarehouseId] int NOT NULL,
            [MaterialId] int NOT NULL,
            [SalesReturnLineId] int NULL,
            [Quantity] decimal(18,3) NOT NULL,
            [UnitCost] decimal(18,4) NOT NULL,
            [Reason] nvarchar(500) NOT NULL,
            [Status] nvarchar(20) NOT NULL,
            [ResolutionNotes] nvarchar(500) NULL,
            [ResolvedByUserId] nvarchar(100) NULL,
            [ResolvedAtUtc] datetime2 NULL,
            [CreatedByUserId] nvarchar(100) NOT NULL,
            [CreatedAtUtc] datetime2 NOT NULL,
            [RowVersion] rowversion NOT NULL,
            CONSTRAINT [PK_CUARENTENA] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_CUARENTENA_MATERIALS_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [MATERIALS] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_CUARENTENA_PARTIDASDEVOLUCION_SalesReturnLineId] FOREIGN KEY ([SalesReturnLineId]) REFERENCES [PARTIDASDEVOLUCION] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_CUARENTENA_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
        );
        CREATE INDEX [IX_CUARENTENA_MaterialId] ON [CUARENTENA] ([MaterialId]);
        CREATE INDEX [IX_CUARENTENA_SalesReturnLineId] ON [CUARENTENA] ([SalesReturnLineId]);
        CREATE INDEX [IX_CUARENTENA_WarehouseId_Status] ON [CUARENTENA] ([WarehouseId], [Status]);
    END;

    IF OBJECT_ID(N'DEVOLUCIONESPROVEEDOR', N'U') IS NULL
    BEGIN
        CREATE TABLE [DEVOLUCIONESPROVEEDOR] (
            [Id] int NOT NULL IDENTITY,
            [FolioPrefix] nvarchar(5) NULL,
            [SupplierId] int NOT NULL,
            [WarehouseId] int NOT NULL,
            [PurchaseReceiptId] int NOT NULL,
            [Reason] nvarchar(500) NOT NULL,
            [Status] nvarchar(20) NOT NULL,
            [Currency] nvarchar(3) NOT NULL,
            [CreditAmount] decimal(18,2) NOT NULL,
            [SettledAmount] decimal(18,2) NOT NULL,
            [RequestedByUserId] nvarchar(100) NOT NULL,
            [RequestedAtUtc] datetime2 NOT NULL,
            [ApprovedByUserId] nvarchar(100) NULL,
            [ApprovedAtUtc] datetime2 NULL,
            [CancelledByUserId] nvarchar(100) NULL,
            [CancelledAtUtc] datetime2 NULL,
            [CancellationReason] nvarchar(500) NULL,
            [RowVersion] rowversion NOT NULL,
            CONSTRAINT [PK_DEVOLUCIONESPROVEEDOR] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_DEVOLUCIONESPROVEEDOR_RECEPCIONESCOMPRA_PurchaseReceiptId] FOREIGN KEY ([PurchaseReceiptId]) REFERENCES [RECEPCIONESCOMPRA] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_DEVOLUCIONESPROVEEDOR_SUPPLIERS_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [SUPPLIERS] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_DEVOLUCIONESPROVEEDOR_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
        );
        CREATE INDEX [IX_DEVOLUCIONESPROVEEDOR_PurchaseReceiptId] ON [DEVOLUCIONESPROVEEDOR] ([PurchaseReceiptId]);
        CREATE INDEX [IX_DEVOLUCIONESPROVEEDOR_SupplierId_Status] ON [DEVOLUCIONESPROVEEDOR] ([SupplierId], [Status]);
        CREATE INDEX [IX_DEVOLUCIONESPROVEEDOR_WarehouseId] ON [DEVOLUCIONESPROVEEDOR] ([WarehouseId]);
    END;

    IF OBJECT_ID(N'APLICACIONESDEVOLUCIONPROVEEDOR', N'U') IS NULL
    BEGIN
        CREATE TABLE [APLICACIONESDEVOLUCIONPROVEEDOR] (
            [Id] int NOT NULL IDENTITY,
            [SupplierReturnId] int NOT NULL,
            [Kind] nvarchar(20) NOT NULL,
            [SupplierInvoiceId] int NULL,
            [TreasuryMovementId] int NULL,
            [Amount] decimal(18,2) NOT NULL,
            [Reference] nvarchar(60) NULL,
            [CreatedByUserId] nvarchar(100) NOT NULL,
            [CreatedAtUtc] datetime2 NOT NULL,
            CONSTRAINT [PK_APLICACIONESDEVOLUCIONPROVEEDOR] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_APLICACIONESDEVOLUCIONPROVEEDOR_DEVOLUCIONESPROVEEDOR_SupplierReturnId] FOREIGN KEY ([SupplierReturnId]) REFERENCES [DEVOLUCIONESPROVEEDOR] ([Id]) ON DELETE CASCADE,
            CONSTRAINT [FK_APLICACIONESDEVOLUCIONPROVEEDOR_FACTURASPROVEEDOR_SupplierInvoiceId] FOREIGN KEY ([SupplierInvoiceId]) REFERENCES [FACTURASPROVEEDOR] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_APLICACIONESDEVOLUCIONPROVEEDOR_MOVIMIENTOSTESORERIA_TreasuryMovementId] FOREIGN KEY ([TreasuryMovementId]) REFERENCES [MOVIMIENTOSTESORERIA] ([Id]) ON DELETE NO ACTION
        );
        CREATE INDEX [IX_APLICACIONESDEVOLUCIONPROVEEDOR_SupplierInvoiceId] ON [APLICACIONESDEVOLUCIONPROVEEDOR] ([SupplierInvoiceId]);
        CREATE INDEX [IX_APLICACIONESDEVOLUCIONPROVEEDOR_SupplierReturnId] ON [APLICACIONESDEVOLUCIONPROVEEDOR] ([SupplierReturnId]);
        CREATE INDEX [IX_APLICACIONESDEVOLUCIONPROVEEDOR_TreasuryMovementId] ON [APLICACIONESDEVOLUCIONPROVEEDOR] ([TreasuryMovementId]);
    END;

    IF OBJECT_ID(N'PARTIDASDEVOLUCIONPROVEEDOR', N'U') IS NULL
    BEGIN
        CREATE TABLE [PARTIDASDEVOLUCIONPROVEEDOR] (
            [Id] int NOT NULL IDENTITY,
            [SupplierReturnId] int NOT NULL,
            [PurchaseReceiptLineId] int NOT NULL,
            [MaterialId] int NOT NULL,
            [Quantity] decimal(18,3) NOT NULL,
            [UnitCostMxn] decimal(18,4) NOT NULL,
            [TotalMxn] decimal(18,2) NOT NULL,
            [InventoryMovementId] bigint NULL,
            CONSTRAINT [PK_PARTIDASDEVOLUCIONPROVEEDOR] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_PARTIDASDEVOLUCIONPROVEEDOR_DEVOLUCIONESPROVEEDOR_SupplierReturnId] FOREIGN KEY ([SupplierReturnId]) REFERENCES [DEVOLUCIONESPROVEEDOR] ([Id]) ON DELETE CASCADE,
            CONSTRAINT [FK_PARTIDASDEVOLUCIONPROVEEDOR_INVENTORYMOVEMENTS_InventoryMovementId] FOREIGN KEY ([InventoryMovementId]) REFERENCES [INVENTORYMOVEMENTS] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_PARTIDASDEVOLUCIONPROVEEDOR_MATERIALS_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [MATERIALS] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_PARTIDASDEVOLUCIONPROVEEDOR_PARTIDASRECEPCION_PurchaseReceiptLineId] FOREIGN KEY ([PurchaseReceiptLineId]) REFERENCES [PARTIDASRECEPCION] ([Id]) ON DELETE NO ACTION
        );
        CREATE INDEX [IX_PARTIDASDEVOLUCIONPROVEEDOR_InventoryMovementId] ON [PARTIDASDEVOLUCIONPROVEEDOR] ([InventoryMovementId]);
        CREATE INDEX [IX_PARTIDASDEVOLUCIONPROVEEDOR_MaterialId] ON [PARTIDASDEVOLUCIONPROVEEDOR] ([MaterialId]);
        CREATE INDEX [IX_PARTIDASDEVOLUCIONPROVEEDOR_PurchaseReceiptLineId] ON [PARTIDASDEVOLUCIONPROVEEDOR] ([PurchaseReceiptLineId]);
        CREATE INDEX [IX_PARTIDASDEVOLUCIONPROVEEDOR_SupplierReturnId] ON [PARTIDASDEVOLUCIONPROVEEDOR] ([SupplierReturnId]);
    END;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127043726_AddReturnsAndQuarantine', N'10.0.12');
END;

COMMIT;
GO

-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.columns WHERE ([object_id] = OBJECT_ID(N'PARTIDASDEVOLUCION') AND [name] IN (N'Condition', N'QuarantinedQuantity'))
            OR ([object_id] = OBJECT_ID(N'DEVOLUCIONESVENTA') AND [name] = N'ReasonCode')) AS [ColumnasNuevas],
       (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'CUARENTENA', N'DEVOLUCIONESPROVEEDOR', N'PARTIDASDEVOLUCIONPROVEEDOR', N'APLICACIONESDEVOLUCIONPROVEEDOR')) AS [TablasNuevas],
       (SELECT COUNT(*) FROM sys.indexes WHERE [type] = 2 AND [object_id] IN (OBJECT_ID(N'CUARENTENA'), OBJECT_ID(N'DEVOLUCIONESPROVEEDOR'),
            OBJECT_ID(N'PARTIDASDEVOLUCIONPROVEEDOR'), OBJECT_ID(N'APLICACIONESDEVOLUCIONPROVEEDOR'))) AS [Indices],
       (SELECT COUNT(*) FROM sys.foreign_keys WHERE [parent_object_id] IN (OBJECT_ID(N'CUARENTENA'), OBJECT_ID(N'DEVOLUCIONESPROVEEDOR'),
            OBJECT_ID(N'PARTIDASDEVOLUCIONPROVEEDOR'), OBJECT_ID(N'APLICACIONESDEVOLUCIONPROVEEDOR'))) AS [LlavesForaneas],
       (SELECT COUNT(*) FROM [PARTIDASDEVOLUCION] WHERE [Condition] <> N'Good') AS [PartidasNoGood],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261127043726_AddReturnsAndQuarantine') AS [Registrada];
GO
