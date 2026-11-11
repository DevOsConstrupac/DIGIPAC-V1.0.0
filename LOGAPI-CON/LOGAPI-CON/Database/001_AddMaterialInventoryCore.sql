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
    CREATE UNIQUE INDEX UX_MATERIALS_SourceKey ON dbo.MATERIALS(SourceKey);
    CREATE INDEX IX_MATERIALS_PartNumber ON dbo.MATERIALS(PartNumber);
    CREATE INDEX IX_MATERIALS_Group_IsActive ON dbo.MATERIALS([Group], IsActive);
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
        RowVersion rowversion NOT NULL,
        CONSTRAINT FK_WAREHOUSESTOCKS_WAREHOUSE FOREIGN KEY (WarehouseId) REFERENCES dbo.WAREHOUSES(Id),
        CONSTRAINT FK_WAREHOUSESTOCKS_MATERIAL FOREIGN KEY (MaterialId) REFERENCES dbo.MATERIALS(Id)
    );
    CREATE UNIQUE INDEX UX_WAREHOUSESTOCKS_Warehouse_Material ON dbo.WAREHOUSESTOCKS(WarehouseId, MaterialId);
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
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_INVENTORYMOVEMENTS_Created DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_INVENTORYMOVEMENTS_WAREHOUSE FOREIGN KEY (WarehouseId) REFERENCES dbo.WAREHOUSES(Id),
        CONSTRAINT FK_INVENTORYMOVEMENTS_MATERIAL FOREIGN KEY (MaterialId) REFERENCES dbo.MATERIALS(Id)
    );
    CREATE INDEX IX_INVENTORYMOVEMENTS_Lookup ON dbo.INVENTORYMOVEMENTS(WarehouseId, MaterialId, CreatedAtUtc);
END;
