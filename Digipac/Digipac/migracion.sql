BEGIN TRANSACTION;
IF COL_LENGTH('dbo.PURCHASEORDERS', 'DeliveryOrderId') IS NULL
    ALTER TABLE dbo.PURCHASEORDERS ADD DeliveryOrderId int NULL;
IF COL_LENGTH('dbo.PURCHASEORDERLINES', 'MaterialId') IS NULL
    ALTER TABLE dbo.PURCHASEORDERLINES ADD MaterialId int NULL;
IF COL_LENGTH('dbo.PURCHASEORDERLINES', 'ReceivedQuantity') IS NULL
    ALTER TABLE dbo.PURCHASEORDERLINES ADD ReceivedQuantity decimal(18,3) NOT NULL
        CONSTRAINT DF_PURCHASEORDERLINES_ReceivedQuantity DEFAULT 0;
IF COL_LENGTH('dbo.WarehouseTransfers', 'DeliveryOrderId') IS NULL
    ALTER TABLE dbo.WarehouseTransfers ADD DeliveryOrderId int NULL;
IF COL_LENGTH('dbo.WarehouseTransfers', 'ApprovedByUserId') IS NULL
    ALTER TABLE dbo.WarehouseTransfers ADD ApprovedByUserId nvarchar(100) NULL;
IF COL_LENGTH('dbo.WarehouseTransfers', 'ApprovedAtUtc') IS NULL
    ALTER TABLE dbo.WarehouseTransfers ADD ApprovedAtUtc datetime2 NULL;
IF COL_LENGTH('dbo.WarehouseTransferLines', 'MaterialId') IS NULL
    ALTER TABLE dbo.WarehouseTransferLines ADD MaterialId int NULL;

ALTER TABLE dbo.WarehouseTransferLines ALTER COLUMN Quantity decimal(18,3) NOT NULL;

IF OBJECT_ID(N'FK_PURCHASEORDERS_DELIVERYORDER_DeliveryOrderId', N'F') IS NULL
    ALTER TABLE dbo.PURCHASEORDERS ADD CONSTRAINT FK_PURCHASEORDERS_DELIVERYORDER_DeliveryOrderId
        FOREIGN KEY (DeliveryOrderId) REFERENCES dbo.DELIVERYORDER(Id);
IF OBJECT_ID(N'FK_WarehouseTransfers_DELIVERYORDER_DeliveryOrderId', N'F') IS NULL
    ALTER TABLE dbo.WarehouseTransfers ADD CONSTRAINT FK_WarehouseTransfers_DELIVERYORDER_DeliveryOrderId
        FOREIGN KEY (DeliveryOrderId) REFERENCES dbo.DELIVERYORDER(Id);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PURCHASEORDERS_DeliveryOrderId' AND object_id = OBJECT_ID(N'dbo.PURCHASEORDERS'))
    CREATE INDEX IX_PURCHASEORDERS_DeliveryOrderId ON dbo.PURCHASEORDERS(DeliveryOrderId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PURCHASEORDERS_Status' AND object_id = OBJECT_ID(N'dbo.PURCHASEORDERS'))
    CREATE INDEX IX_PURCHASEORDERS_Status ON dbo.PURCHASEORDERS(Status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PURCHASEORDERLINES_MaterialId' AND object_id = OBJECT_ID(N'dbo.PURCHASEORDERLINES'))
    CREATE INDEX IX_PURCHASEORDERLINES_MaterialId ON dbo.PURCHASEORDERLINES(MaterialId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WarehouseTransfers_DeliveryOrderId' AND object_id = OBJECT_ID(N'dbo.WarehouseTransfers'))
    CREATE INDEX IX_WarehouseTransfers_DeliveryOrderId ON dbo.WarehouseTransfers(DeliveryOrderId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WarehouseTransfers_Status' AND object_id = OBJECT_ID(N'dbo.WarehouseTransfers'))
    CREATE INDEX IX_WarehouseTransfers_Status ON dbo.WarehouseTransfers(Status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WarehouseTransferLines_MaterialId' AND object_id = OBJECT_ID(N'dbo.WarehouseTransferLines'))
    CREATE INDEX IX_WarehouseTransferLines_MaterialId ON dbo.WarehouseTransferLines(MaterialId);

UPDATE t SET DeliveryOrderId = o.Id
FROM dbo.WarehouseTransfers t
JOIN dbo.DELIVERYORDER o ON o.Id = TRY_CAST(SUBSTRING(t.Folio, 4, 20) AS int)
WHERE t.DeliveryOrderId IS NULL AND t.Folio LIKE N'TR-%';

UPDATE p SET DeliveryOrderId = o.Id
FROM dbo.PURCHASEORDERS p
JOIN dbo.DELIVERYORDER o ON o.Id = TRY_CAST(SUBSTRING(p.Folio, 5, 20) AS int)
WHERE p.DeliveryOrderId IS NULL AND p.Folio LIKE N'REQ-%';

UPDATE l SET ReceivedQuantity = l.Quantity
FROM dbo.PURCHASEORDERLINES l
JOIN dbo.PURCHASEORDERS p ON p.Id = l.PurchaseOrderId
WHERE p.Status = N'Received' AND l.ReceivedQuantity = 0;

IF OBJECT_ID(N'dbo.MATERIALS', N'U') IS NOT NULL
EXEC sp_executesql N'
    UPDATE l SET MaterialId = m.Id
    FROM dbo.PURCHASEORDERLINES l
    CROSS APPLY (SELECT MIN(Id) AS Id, COUNT(*) AS Matches FROM dbo.MATERIALS WHERE PartNumber = l.PartNumber AND PartNumber <> N'''') m
    WHERE l.MaterialId IS NULL AND m.Matches = 1;

    UPDATE l SET MaterialId = m.Id
    FROM dbo.WarehouseTransferLines l
    CROSS APPLY (SELECT MIN(Id) AS Id, COUNT(*) AS Matches FROM dbo.MATERIALS WHERE PartNumber = l.PartNumber AND PartNumber <> N'''') m
    WHERE l.MaterialId IS NULL AND m.Matches = 1;';

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261107180000_AddInventoryFulfillment', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.MATERIALS', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MATERIALS
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_MATERIALS PRIMARY KEY,
        SourceKey nvarchar(100) NOT NULL,
        PartNumber nvarchar(100) NOT NULL,
        Barcode nvarchar(100) NULL,
        [Group] nvarchar(150) NOT NULL,
        Brand nvarchar(150) NULL,
        Description nvarchar(500) NOT NULL,
        UnitOfMeasure nvarchar(50) NOT NULL,
        Currency nvarchar(10) NOT NULL,
        UnitCost decimal(18,4) NOT NULL,
        SuggestedPrice decimal(18,4) NOT NULL,
        TaxRate decimal(7,4) NOT NULL,
        SatCode nvarchar(50) NULL,
        WeightKg decimal(18,4) NULL,
        IsActive bit NOT NULL CONSTRAINT DF_MATERIALS_IsActive DEFAULT 1,
        IsService bit NOT NULL CONSTRAINT DF_MATERIALS_IsService DEFAULT 0,
        IsFinishedProduct bit NOT NULL CONSTRAINT DF_MATERIALS_IsFinishedProduct DEFAULT 0,
        IsPurchasable bit NOT NULL CONSTRAINT DF_MATERIALS_IsPurchasable DEFAULT 0,
        IsSellable bit NOT NULL CONSTRAINT DF_MATERIALS_IsSellable DEFAULT 1,
        IsInventoryTracked bit NOT NULL CONSTRAINT DF_MATERIALS_IsInventoryTracked DEFAULT 1,
        MinimumStock decimal(18,3) NOT NULL CONSTRAINT DF_MATERIALS_MinimumStock DEFAULT 0,
        ReorderPoint decimal(18,3) NOT NULL CONSTRAINT DF_MATERIALS_ReorderPoint DEFAULT 0,
        MaximumStock decimal(18,3) NOT NULL CONSTRAINT DF_MATERIALS_MaximumStock DEFAULT 0,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_MATERIALS_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NOT NULL CONSTRAINT DF_MATERIALS_UpdatedAtUtc DEFAULT SYSUTCDATETIME()
    );
END;

IF OBJECT_ID(N'dbo.WAREHOUSESTOCKS', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WAREHOUSESTOCKS
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_WAREHOUSESTOCKS PRIMARY KEY,
        WarehouseId int NOT NULL,
        MaterialId int NOT NULL,
        QuantityOnHand decimal(18,3) NOT NULL CONSTRAINT DF_WAREHOUSESTOCKS_OnHand DEFAULT 0,
        QuantityReserved decimal(18,3) NOT NULL CONSTRAINT DF_WAREHOUSESTOCKS_Reserved DEFAULT 0,
        AverageUnitCost decimal(18,4) NOT NULL CONSTRAINT DF_WAREHOUSESTOCKS_Cost DEFAULT 0,
        UpdatedAtUtc datetime2 NOT NULL CONSTRAINT DF_WAREHOUSESTOCKS_Updated DEFAULT SYSUTCDATETIME(),
        RowVersion rowversion NOT NULL
    );
END;

IF OBJECT_ID(N'dbo.INVENTORYMOVEMENTS', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.INVENTORYMOVEMENTS
    (
        Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_INVENTORYMOVEMENTS PRIMARY KEY,
        WarehouseId int NOT NULL,
        MaterialId int NOT NULL,
        MovementType nvarchar(40) NOT NULL,
        Quantity decimal(18,3) NOT NULL,
        UnitCost decimal(18,4) NOT NULL,
        PreviousBalance decimal(18,3) NOT NULL,
        NewBalance decimal(18,3) NOT NULL,
        ReferenceType nvarchar(50) NULL,
        ReferenceId nvarchar(100) NULL,
        UserId nvarchar(100) NOT NULL,
        Notes nvarchar(500) NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_INVENTORYMOVEMENTS_Created DEFAULT SYSUTCDATETIME()
    );
END;

IF OBJECT_ID(N'dbo.FK_WAREHOUSESTOCKS_WAREHOUSE', N'F') IS NOT NULL AND OBJECT_ID(N'dbo.FK_WAREHOUSESTOCKS_WAREHOUSES_WarehouseId', N'F') IS NULL
    EXEC sp_rename N'dbo.FK_WAREHOUSESTOCKS_WAREHOUSE', N'FK_WAREHOUSESTOCKS_WAREHOUSES_WarehouseId', N'OBJECT';

IF OBJECT_ID(N'dbo.FK_WAREHOUSESTOCKS_MATERIAL', N'F') IS NOT NULL AND OBJECT_ID(N'dbo.FK_WAREHOUSESTOCKS_MATERIALS_MaterialId', N'F') IS NULL
    EXEC sp_rename N'dbo.FK_WAREHOUSESTOCKS_MATERIAL', N'FK_WAREHOUSESTOCKS_MATERIALS_MaterialId', N'OBJECT';

IF OBJECT_ID(N'dbo.FK_INVENTORYMOVEMENTS_WAREHOUSE', N'F') IS NOT NULL AND OBJECT_ID(N'dbo.FK_INVENTORYMOVEMENTS_WAREHOUSES_WarehouseId', N'F') IS NULL
    EXEC sp_rename N'dbo.FK_INVENTORYMOVEMENTS_WAREHOUSE', N'FK_INVENTORYMOVEMENTS_WAREHOUSES_WarehouseId', N'OBJECT';

IF OBJECT_ID(N'dbo.FK_INVENTORYMOVEMENTS_MATERIAL', N'F') IS NOT NULL AND OBJECT_ID(N'dbo.FK_INVENTORYMOVEMENTS_MATERIALS_MaterialId', N'F') IS NULL
    EXEC sp_rename N'dbo.FK_INVENTORYMOVEMENTS_MATERIAL', N'FK_INVENTORYMOVEMENTS_MATERIALS_MaterialId', N'OBJECT';

IF OBJECT_ID(N'dbo.FK_WORKFLOWNOTIFICATIONS_AUTHUSERS', N'F') IS NOT NULL AND OBJECT_ID(N'dbo.FK_WORKFLOWNOTIFICATIONS_AUTHUSERS_RecipientUserId', N'F') IS NULL
    EXEC sp_rename N'dbo.FK_WORKFLOWNOTIFICATIONS_AUTHUSERS', N'FK_WORKFLOWNOTIFICATIONS_AUTHUSERS_RecipientUserId', N'OBJECT';

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_MATERIALS_SourceKey' AND object_id = OBJECT_ID(N'dbo.MATERIALS'))
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MATERIALS_SourceKey' AND object_id = OBJECT_ID(N'dbo.MATERIALS'))
    EXEC sp_rename N'dbo.MATERIALS.UX_MATERIALS_SourceKey', N'IX_MATERIALS_SourceKey', N'INDEX';

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_WAREHOUSESTOCKS_Warehouse_Material' AND object_id = OBJECT_ID(N'dbo.WAREHOUSESTOCKS'))
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WAREHOUSESTOCKS_WarehouseId_MaterialId' AND object_id = OBJECT_ID(N'dbo.WAREHOUSESTOCKS'))
    EXEC sp_rename N'dbo.WAREHOUSESTOCKS.UX_WAREHOUSESTOCKS_Warehouse_Material', N'IX_WAREHOUSESTOCKS_WarehouseId_MaterialId', N'INDEX';

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_Lookup' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_WarehouseId_MaterialId_CreatedAtUtc' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
    EXEC sp_rename N'dbo.INVENTORYMOVEMENTS.IX_INVENTORYMOVEMENTS_Lookup', N'IX_INVENTORYMOVEMENTS_WarehouseId_MaterialId_CreatedAtUtc', N'INDEX';

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_Reference' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_ReferenceType_ReferenceId' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
    EXEC sp_rename N'dbo.INVENTORYMOVEMENTS.IX_INVENTORYMOVEMENTS_Reference', N'IX_INVENTORYMOVEMENTS_ReferenceType_ReferenceId', N'INDEX';

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WORKFLOWNOTIFICATIONS_Recipient' AND object_id = OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS'))
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WORKFLOWNOTIFICATIONS_RecipientUserId_IsRead_CreatedAtUtc' AND object_id = OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS'))
    EXEC sp_rename N'dbo.WORKFLOWNOTIFICATIONS.IX_WORKFLOWNOTIFICATIONS_Recipient', N'IX_WORKFLOWNOTIFICATIONS_RecipientUserId_IsRead_CreatedAtUtc', N'INDEX';

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WORKFLOWNOTIFICATIONS_Entity' AND object_id = OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS'))
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WORKFLOWNOTIFICATIONS_EntityType_EntityId_IsCompleted' AND object_id = OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS'))
    EXEC sp_rename N'dbo.WORKFLOWNOTIFICATIONS.IX_WORKFLOWNOTIFICATIONS_Entity', N'IX_WORKFLOWNOTIFICATIONS_EntityType_EntityId_IsCompleted', N'INDEX';

IF OBJECT_ID(N'dbo.WarehouseTransfers', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WarehouseTransfers_DeliveryOrderId' AND object_id = OBJECT_ID(N'dbo.WarehouseTransfers'))
    CREATE INDEX [IX_WarehouseTransfers_DeliveryOrderId] ON dbo.[WarehouseTransfers] ([DeliveryOrderId]);

IF OBJECT_ID(N'dbo.WarehouseTransfers', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WarehouseTransfers_Status' AND object_id = OBJECT_ID(N'dbo.WarehouseTransfers'))
    CREATE INDEX [IX_WarehouseTransfers_Status] ON dbo.[WarehouseTransfers] ([Status]);

IF OBJECT_ID(N'dbo.WarehouseTransferLines', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WarehouseTransferLines_MaterialId' AND object_id = OBJECT_ID(N'dbo.WarehouseTransferLines'))
    CREATE INDEX [IX_WarehouseTransferLines_MaterialId] ON dbo.[WarehouseTransferLines] ([MaterialId]);

IF OBJECT_ID(N'dbo.PURCHASEORDERS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PURCHASEORDERS_DeliveryOrderId' AND object_id = OBJECT_ID(N'dbo.PURCHASEORDERS'))
    CREATE INDEX [IX_PURCHASEORDERS_DeliveryOrderId] ON dbo.[PURCHASEORDERS] ([DeliveryOrderId]);

IF OBJECT_ID(N'dbo.PURCHASEORDERS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PURCHASEORDERS_Status' AND object_id = OBJECT_ID(N'dbo.PURCHASEORDERS'))
    CREATE INDEX [IX_PURCHASEORDERS_Status] ON dbo.[PURCHASEORDERS] ([Status]);

IF OBJECT_ID(N'dbo.PURCHASEORDERLINES', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PURCHASEORDERLINES_MaterialId' AND object_id = OBJECT_ID(N'dbo.PURCHASEORDERLINES'))
    CREATE INDEX [IX_PURCHASEORDERLINES_MaterialId] ON dbo.[PURCHASEORDERLINES] ([MaterialId]);

IF OBJECT_ID(N'dbo.LOADS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_ActualReturnWarehouseId' AND object_id = OBJECT_ID(N'dbo.LOADS'))
    CREATE INDEX [IX_LOADS_ActualReturnWarehouseId] ON dbo.[LOADS] ([ActualReturnWarehouseId]);

IF OBJECT_ID(N'dbo.LOADS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_DriverUserId' AND object_id = OBJECT_ID(N'dbo.LOADS'))
    CREATE INDEX [IX_LOADS_DriverUserId] ON dbo.[LOADS] ([DriverUserId]);

IF OBJECT_ID(N'dbo.LOADS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_OriginWarehouseId' AND object_id = OBJECT_ID(N'dbo.LOADS'))
    CREATE INDEX [IX_LOADS_OriginWarehouseId] ON dbo.[LOADS] ([OriginWarehouseId]);

IF OBJECT_ID(N'dbo.LOADS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_ReturnWarehouseId' AND object_id = OBJECT_ID(N'dbo.LOADS'))
    CREATE INDEX [IX_LOADS_ReturnWarehouseId] ON dbo.[LOADS] ([ReturnWarehouseId]);

IF OBJECT_ID(N'dbo.LOADS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_Status' AND object_id = OBJECT_ID(N'dbo.LOADS'))
    CREATE INDEX [IX_LOADS_Status] ON dbo.[LOADS] ([Status]);

IF OBJECT_ID(N'dbo.DELIVERYORDER', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DELIVERYORDER_Status_StageEnteredAtUtc' AND object_id = OBJECT_ID(N'dbo.DELIVERYORDER'))
    CREATE INDEX [IX_DELIVERYORDER_Status_StageEnteredAtUtc] ON dbo.[DELIVERYORDER] ([Status], [StageEnteredAtUtc]);

IF OBJECT_ID(N'dbo.INVENTORYMOVEMENTS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_MaterialId' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
    CREATE INDEX [IX_INVENTORYMOVEMENTS_MaterialId] ON dbo.[INVENTORYMOVEMENTS] ([MaterialId]);

IF OBJECT_ID(N'dbo.INVENTORYMOVEMENTS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_ReferenceType_ReferenceId' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
    CREATE INDEX [IX_INVENTORYMOVEMENTS_ReferenceType_ReferenceId] ON dbo.[INVENTORYMOVEMENTS] ([ReferenceType], [ReferenceId]);

IF OBJECT_ID(N'dbo.INVENTORYMOVEMENTS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_WarehouseId_MaterialId_CreatedAtUtc' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
    CREATE INDEX [IX_INVENTORYMOVEMENTS_WarehouseId_MaterialId_CreatedAtUtc] ON dbo.[INVENTORYMOVEMENTS] ([WarehouseId], [MaterialId], [CreatedAtUtc]);

IF OBJECT_ID(N'dbo.MATERIALS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MATERIALS_Group_IsActive' AND object_id = OBJECT_ID(N'dbo.MATERIALS'))
    CREATE INDEX [IX_MATERIALS_Group_IsActive] ON dbo.[MATERIALS] ([Group], [IsActive]);

IF OBJECT_ID(N'dbo.MATERIALS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MATERIALS_PartNumber' AND object_id = OBJECT_ID(N'dbo.MATERIALS'))
    CREATE INDEX [IX_MATERIALS_PartNumber] ON dbo.[MATERIALS] ([PartNumber]);

IF OBJECT_ID(N'dbo.MATERIALS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MATERIALS_SourceKey' AND object_id = OBJECT_ID(N'dbo.MATERIALS'))
    CREATE UNIQUE INDEX [IX_MATERIALS_SourceKey] ON dbo.[MATERIALS] ([SourceKey]);

IF OBJECT_ID(N'dbo.WAREHOUSESTOCKS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WAREHOUSESTOCKS_MaterialId' AND object_id = OBJECT_ID(N'dbo.WAREHOUSESTOCKS'))
    CREATE INDEX [IX_WAREHOUSESTOCKS_MaterialId] ON dbo.[WAREHOUSESTOCKS] ([MaterialId]);

IF OBJECT_ID(N'dbo.WAREHOUSESTOCKS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WAREHOUSESTOCKS_WarehouseId_MaterialId' AND object_id = OBJECT_ID(N'dbo.WAREHOUSESTOCKS'))
    CREATE UNIQUE INDEX [IX_WAREHOUSESTOCKS_WarehouseId_MaterialId] ON dbo.[WAREHOUSESTOCKS] ([WarehouseId], [MaterialId]);

IF OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WORKFLOWNOTIFICATIONS_EntityType_EntityId_IsCompleted' AND object_id = OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS'))
    CREATE INDEX [IX_WORKFLOWNOTIFICATIONS_EntityType_EntityId_IsCompleted] ON dbo.[WORKFLOWNOTIFICATIONS] ([EntityType], [EntityId], [IsCompleted]);

IF OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WORKFLOWNOTIFICATIONS_RecipientUserId_IsRead_CreatedAtUtc' AND object_id = OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS'))
    CREATE INDEX [IX_WORKFLOWNOTIFICATIONS_RecipientUserId_IsRead_CreatedAtUtc] ON dbo.[WORKFLOWNOTIFICATIONS] ([RecipientUserId], [IsRead], [CreatedAtUtc]);

IF OBJECT_ID(N'dbo.FK_LOADS_WAREHOUSES_ActualReturnWarehouseId', N'F') IS NULL
    ALTER TABLE dbo.[LOADS] ADD CONSTRAINT [FK_LOADS_WAREHOUSES_ActualReturnWarehouseId]
        FOREIGN KEY ([ActualReturnWarehouseId]) REFERENCES dbo.[WAREHOUSES] ([Id]);

IF OBJECT_ID(N'dbo.FK_LOADS_WAREHOUSES_OriginWarehouseId', N'F') IS NULL
    ALTER TABLE dbo.[LOADS] ADD CONSTRAINT [FK_LOADS_WAREHOUSES_OriginWarehouseId]
        FOREIGN KEY ([OriginWarehouseId]) REFERENCES dbo.[WAREHOUSES] ([Id]);

IF OBJECT_ID(N'dbo.FK_LOADS_WAREHOUSES_ReturnWarehouseId', N'F') IS NULL
    ALTER TABLE dbo.[LOADS] ADD CONSTRAINT [FK_LOADS_WAREHOUSES_ReturnWarehouseId]
        FOREIGN KEY ([ReturnWarehouseId]) REFERENCES dbo.[WAREHOUSES] ([Id]);

IF OBJECT_ID(N'dbo.FK_PURCHASEORDERLINES_MATERIALS_MaterialId', N'F') IS NULL
    ALTER TABLE dbo.[PURCHASEORDERLINES] ADD CONSTRAINT [FK_PURCHASEORDERLINES_MATERIALS_MaterialId]
        FOREIGN KEY ([MaterialId]) REFERENCES dbo.[MATERIALS] ([Id]);

IF OBJECT_ID(N'dbo.FK_PURCHASEORDERS_DELIVERYORDER_DeliveryOrderId', N'F') IS NULL
    ALTER TABLE dbo.[PURCHASEORDERS] ADD CONSTRAINT [FK_PURCHASEORDERS_DELIVERYORDER_DeliveryOrderId]
        FOREIGN KEY ([DeliveryOrderId]) REFERENCES dbo.[DELIVERYORDER] ([Id]);

IF OBJECT_ID(N'dbo.FK_WarehouseTransferLines_MATERIALS_MaterialId', N'F') IS NULL
    ALTER TABLE dbo.[WarehouseTransferLines] ADD CONSTRAINT [FK_WarehouseTransferLines_MATERIALS_MaterialId]
        FOREIGN KEY ([MaterialId]) REFERENCES dbo.[MATERIALS] ([Id]);

IF OBJECT_ID(N'dbo.FK_WarehouseTransfers_DELIVERYORDER_DeliveryOrderId', N'F') IS NULL
    ALTER TABLE dbo.[WarehouseTransfers] ADD CONSTRAINT [FK_WarehouseTransfers_DELIVERYORDER_DeliveryOrderId]
        FOREIGN KEY ([DeliveryOrderId]) REFERENCES dbo.[DELIVERYORDER] ([Id]);

IF OBJECT_ID(N'dbo.FK_WAREHOUSESTOCKS_WAREHOUSES_WarehouseId', N'F') IS NULL
    ALTER TABLE dbo.[WAREHOUSESTOCKS] ADD CONSTRAINT [FK_WAREHOUSESTOCKS_WAREHOUSES_WarehouseId]
        FOREIGN KEY ([WarehouseId]) REFERENCES dbo.[WAREHOUSES] ([Id]);

IF OBJECT_ID(N'dbo.FK_WAREHOUSESTOCKS_MATERIALS_MaterialId', N'F') IS NULL
    ALTER TABLE dbo.[WAREHOUSESTOCKS] ADD CONSTRAINT [FK_WAREHOUSESTOCKS_MATERIALS_MaterialId]
        FOREIGN KEY ([MaterialId]) REFERENCES dbo.[MATERIALS] ([Id]);

IF OBJECT_ID(N'dbo.FK_INVENTORYMOVEMENTS_WAREHOUSES_WarehouseId', N'F') IS NULL
    ALTER TABLE dbo.[INVENTORYMOVEMENTS] ADD CONSTRAINT [FK_INVENTORYMOVEMENTS_WAREHOUSES_WarehouseId]
        FOREIGN KEY ([WarehouseId]) REFERENCES dbo.[WAREHOUSES] ([Id]);

IF OBJECT_ID(N'dbo.FK_INVENTORYMOVEMENTS_MATERIALS_MaterialId', N'F') IS NULL
    ALTER TABLE dbo.[INVENTORYMOVEMENTS] ADD CONSTRAINT [FK_INVENTORYMOVEMENTS_MATERIALS_MaterialId]
        FOREIGN KEY ([MaterialId]) REFERENCES dbo.[MATERIALS] ([Id]);

IF OBJECT_ID(N'dbo.FK_WORKFLOWNOTIFICATIONS_AUTHUSERS_RecipientUserId', N'F') IS NULL
    ALTER TABLE dbo.[WORKFLOWNOTIFICATIONS] ADD CONSTRAINT [FK_WORKFLOWNOTIFICATIONS_AUTHUSERS_RecipientUserId]
        FOREIGN KEY ([RecipientUserId]) REFERENCES dbo.[AUTHUSERS] ([Id]) ON DELETE CASCADE;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261108000830_SyncModelSnapshot', N'10.0.12');

COMMIT;
GO

