-- Migración 20261126035516_AddSuppliersReceiptsAndCosts (Compras · Etapa 1 · proveedores, recepciones y costos).
-- * SUPPLIERS: datos fiscales (nombre comercial, extranjero, país, régimen, CP, domicilio), comerciales (moneda habitual,
--   días y límite de crédito, categoría, notas), bancarios (banco y CLABE/cuenta: la API solo la devuelve enmascarada y la
--   bitácora la oculta), baja lógica con motivo y quién/cuándo editó.
-- * PURCHASEORDERS: moneda (MXN/USD) y tipo de cambio estimado. Las OC existentes quedan en MXN con tipo de cambio 1.
-- * RECEPCIONESCOMPRA / PARTIDASRECEPCION: documento de cada recepción ({PREFIJO}-REC-000000) con remisión, tipo de cambio,
--   lo entregado, aceptado y rechazado (con motivo), costo pactado vs. real (moneda del documento y MXN), variación, costo
--   promedio antes/después y el movimiento de kárdex que generó. Es también el historial de costos por proveedor.
--   Las pólizas de provisión (115.01 / 201.02) van en POLIZASCONTABLES (SourceType = 'PurchaseReceipt'): sin tabla nueva.
--
-- SOLO ADITIVA: 18 columnas con valor por omisión o NULL y 2 tablas nuevas. Sin relleno: las recepciones anteriores a 016
-- siguen visibles en el kárdex (PurchaseReceipt con referencia a la OC) pero no tienen documento REC.
--
-- Estado (25/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre016.bak' WITH COPY_ONLY, INIT, CHECKSUM;
--   RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre016.bak' WITH CHECKSUM;
-- NO aplicar en LOGAPI_CON.
-- La migración EF hace lo mismo y la API la aplica al arrancar: en una base donde ya se corrió este script queda
-- registrada y EF no la repite.
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/016_AddSuppliersReceiptsAndCosts.sql
-- Idempotente. Requiere 015. Reversión: 016_AddSuppliersReceiptsAndCosts_Rollback.sql.
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126002121_AddReturnGpsValidation')
    THROW 50016, N'Falta la migración 015 (validación GPS del retorno): aplica 015 primero.', 1;
GO

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126035516_AddSuppliersReceiptsAndCosts')
BEGIN
    -- SUPPLIERS
    IF COL_LENGTH(N'SUPPLIERS', N'Address') IS NULL ALTER TABLE [SUPPLIERS] ADD [Address] nvarchar(500) NULL;
    IF COL_LENGTH(N'SUPPLIERS', N'BankAccount') IS NULL ALTER TABLE [SUPPLIERS] ADD [BankAccount] nvarchar(34) NULL;
    IF COL_LENGTH(N'SUPPLIERS', N'BankName') IS NULL ALTER TABLE [SUPPLIERS] ADD [BankName] nvarchar(100) NULL;
    IF COL_LENGTH(N'SUPPLIERS', N'Category') IS NULL ALTER TABLE [SUPPLIERS] ADD [Category] nvarchar(100) NULL;
    IF COL_LENGTH(N'SUPPLIERS', N'Country') IS NULL
        ALTER TABLE [SUPPLIERS] ADD [Country] nvarchar(2) NOT NULL CONSTRAINT [DF_SUPPLIERS_Country] DEFAULT N'MX';
    IF COL_LENGTH(N'SUPPLIERS', N'CreditDays') IS NULL
        ALTER TABLE [SUPPLIERS] ADD [CreditDays] int NOT NULL CONSTRAINT [DF_SUPPLIERS_CreditDays] DEFAULT 0;
    IF COL_LENGTH(N'SUPPLIERS', N'CreditLimit') IS NULL
        ALTER TABLE [SUPPLIERS] ADD [CreditLimit] decimal(18,2) NOT NULL CONSTRAINT [DF_SUPPLIERS_CreditLimit] DEFAULT 0.0;
    IF COL_LENGTH(N'SUPPLIERS', N'DeactivationReason') IS NULL ALTER TABLE [SUPPLIERS] ADD [DeactivationReason] nvarchar(500) NULL;
    IF COL_LENGTH(N'SUPPLIERS', N'DefaultCurrency') IS NULL
        ALTER TABLE [SUPPLIERS] ADD [DefaultCurrency] nvarchar(3) NOT NULL CONSTRAINT [DF_SUPPLIERS_DefaultCurrency] DEFAULT N'MXN';
    IF COL_LENGTH(N'SUPPLIERS', N'FiscalRegime') IS NULL ALTER TABLE [SUPPLIERS] ADD [FiscalRegime] nvarchar(10) NULL;
    IF COL_LENGTH(N'SUPPLIERS', N'IsForeign') IS NULL
        ALTER TABLE [SUPPLIERS] ADD [IsForeign] bit NOT NULL CONSTRAINT [DF_SUPPLIERS_IsForeign] DEFAULT CAST(0 AS bit);
    IF COL_LENGTH(N'SUPPLIERS', N'Notes') IS NULL ALTER TABLE [SUPPLIERS] ADD [Notes] nvarchar(1000) NULL;
    IF COL_LENGTH(N'SUPPLIERS', N'PostalCode') IS NULL ALTER TABLE [SUPPLIERS] ADD [PostalCode] nvarchar(10) NULL;
    IF COL_LENGTH(N'SUPPLIERS', N'TradeName') IS NULL ALTER TABLE [SUPPLIERS] ADD [TradeName] nvarchar(250) NULL;
    IF COL_LENGTH(N'SUPPLIERS', N'UpdatedAtUtc') IS NULL ALTER TABLE [SUPPLIERS] ADD [UpdatedAtUtc] datetime2 NULL;
    IF COL_LENGTH(N'SUPPLIERS', N'UpdatedByUserId') IS NULL ALTER TABLE [SUPPLIERS] ADD [UpdatedByUserId] nvarchar(100) NULL;

    -- PURCHASEORDERS
    IF COL_LENGTH(N'PURCHASEORDERS', N'Currency') IS NULL
        ALTER TABLE [PURCHASEORDERS] ADD [Currency] nvarchar(3) NOT NULL CONSTRAINT [DF_PURCHASEORDERS_Currency] DEFAULT N'MXN';
    IF COL_LENGTH(N'PURCHASEORDERS', N'ExchangeRate') IS NULL
        ALTER TABLE [PURCHASEORDERS] ADD [ExchangeRate] decimal(18,6) NOT NULL CONSTRAINT [DF_PURCHASEORDERS_ExchangeRate] DEFAULT 1.0;

    -- RECEPCIONESCOMPRA
    IF OBJECT_ID(N'RECEPCIONESCOMPRA', N'U') IS NULL
    BEGIN
        CREATE TABLE [RECEPCIONESCOMPRA] (
            [Id] int NOT NULL IDENTITY,
            [PurchaseOrderId] int NOT NULL,
            [SupplierId] int NULL,
            [WarehouseId] int NOT NULL,
            [FolioPrefix] nvarchar(5) NULL,
            [SupplierDocument] nvarchar(100) NULL,
            [Currency] nvarchar(3) NOT NULL,
            [ExchangeRate] decimal(18,6) NOT NULL,
            [ExchangeRateSource] nvarchar(20) NOT NULL,
            [Subtotal] decimal(18,2) NOT NULL,
            [SubtotalMxn] decimal(18,2) NOT NULL,
            [CostVarianceReason] nvarchar(500) NULL,
            [Notes] nvarchar(500) NULL,
            [ReceivedByUserId] nvarchar(100) NOT NULL,
            [ReceivedAtUtc] datetime2 NOT NULL,
            CONSTRAINT [PK_RECEPCIONESCOMPRA] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_RECEPCIONESCOMPRA_PURCHASEORDERS_PurchaseOrderId] FOREIGN KEY ([PurchaseOrderId]) REFERENCES [PURCHASEORDERS] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_RECEPCIONESCOMPRA_SUPPLIERS_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [SUPPLIERS] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_RECEPCIONESCOMPRA_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
        );
        CREATE INDEX [IX_RECEPCIONESCOMPRA_PurchaseOrderId] ON [RECEPCIONESCOMPRA] ([PurchaseOrderId]);
        CREATE INDEX [IX_RECEPCIONESCOMPRA_SupplierId_ReceivedAtUtc] ON [RECEPCIONESCOMPRA] ([SupplierId], [ReceivedAtUtc]);
        CREATE INDEX [IX_RECEPCIONESCOMPRA_WarehouseId_ReceivedAtUtc] ON [RECEPCIONESCOMPRA] ([WarehouseId], [ReceivedAtUtc]);
    END;

    -- PARTIDASRECEPCION
    IF OBJECT_ID(N'PARTIDASRECEPCION', N'U') IS NULL
    BEGIN
        CREATE TABLE [PARTIDASRECEPCION] (
            [Id] int NOT NULL IDENTITY,
            [PurchaseReceiptId] int NOT NULL,
            [PurchaseOrderLineId] int NOT NULL,
            [LineNumber] int NOT NULL,
            [MaterialId] int NULL,
            [PartNumber] nvarchar(100) NOT NULL,
            [Description] nvarchar(500) NOT NULL,
            [DeliveredQuantity] decimal(18,3) NOT NULL,
            [AcceptedQuantity] decimal(18,3) NOT NULL,
            [RejectedQuantity] decimal(18,3) NOT NULL,
            [RejectionReason] nvarchar(500) NULL,
            [OrderedUnitCost] decimal(18,4) NOT NULL,
            [UnitCost] decimal(18,4) NOT NULL,
            [UnitCostMxn] decimal(18,4) NOT NULL,
            [TotalCostMxn] decimal(18,2) NOT NULL,
            [CostVariancePercent] decimal(9,2) NOT NULL,
            [PreviousAverageCost] decimal(18,4) NULL,
            [NewAverageCost] decimal(18,4) NULL,
            [IsInventoryTracked] bit NOT NULL,
            [InventoryMovementId] bigint NULL,
            CONSTRAINT [PK_PARTIDASRECEPCION] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_PARTIDASRECEPCION_INVENTORYMOVEMENTS_InventoryMovementId] FOREIGN KEY ([InventoryMovementId]) REFERENCES [INVENTORYMOVEMENTS] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_PARTIDASRECEPCION_MATERIALS_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [MATERIALS] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_PARTIDASRECEPCION_PURCHASEORDERLINES_PurchaseOrderLineId] FOREIGN KEY ([PurchaseOrderLineId]) REFERENCES [PURCHASEORDERLINES] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_PARTIDASRECEPCION_RECEPCIONESCOMPRA_PurchaseReceiptId] FOREIGN KEY ([PurchaseReceiptId]) REFERENCES [RECEPCIONESCOMPRA] ([Id]) ON DELETE CASCADE
        );
        CREATE INDEX [IX_PARTIDASRECEPCION_InventoryMovementId] ON [PARTIDASRECEPCION] ([InventoryMovementId]);
        CREATE INDEX [IX_PARTIDASRECEPCION_MaterialId_PurchaseReceiptId] ON [PARTIDASRECEPCION] ([MaterialId], [PurchaseReceiptId]);
        CREATE INDEX [IX_PARTIDASRECEPCION_PurchaseOrderLineId] ON [PARTIDASRECEPCION] ([PurchaseOrderLineId]);
        CREATE INDEX [IX_PARTIDASRECEPCION_PurchaseReceiptId] ON [PARTIDASRECEPCION] ([PurchaseReceiptId]);
    END;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261126035516_AddSuppliersReceiptsAndCosts', N'10.0.12');
END;

COMMIT;
GO

-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'SUPPLIERS')
            AND [name] IN (N'Address', N'BankAccount', N'BankName', N'Category', N'Country', N'CreditDays', N'CreditLimit',
                           N'DeactivationReason', N'DefaultCurrency', N'FiscalRegime', N'IsForeign', N'Notes', N'PostalCode',
                           N'TradeName', N'UpdatedAtUtc', N'UpdatedByUserId')) AS [ColumnasProveedor],
       (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'PURCHASEORDERS')
            AND [name] IN (N'Currency', N'ExchangeRate')) AS [ColumnasOC],
       (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'RECEPCIONESCOMPRA', N'PARTIDASRECEPCION')) AS [TablasNuevas],
       (SELECT COUNT(*) FROM [SUPPLIERS]) AS [Proveedores],
       (SELECT COUNT(*) FROM [PURCHASEORDERS] WHERE [Currency] <> N'MXN' OR [ExchangeRate] <> 1) AS [OCNoMXN],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126035516_AddSuppliersReceiptsAndCosts') AS [Registrada];
GO
