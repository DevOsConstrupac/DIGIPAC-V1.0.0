-- ESQUEMA BASE de Digipac hasta la 1.0.1 (migraciones EF 20261015202854_InitialSqlServerSchema …
-- 20261117192609_AddQuotesCustomerCreditAndOfficeSupplies, 27 migraciones). Solo para crear una base NUEVA y vacía;
-- después se aplican, en orden, 005 a 022. Una base que ya tiene la 1.0.0/1.0.1 no lo necesita (cada bloque se omite
-- si su migración ya está en __EFMigrationsHistory).
-- Generado con: dotnet ef migrations script 0 20261117192609_AddQuotesCustomerCreditAndOfficeSupplies --idempotent
-- (EF Core 10.0.12, 30/11/2026) y separado en lotes (GO) por bloque: una migración escrita a mano agrega una columna y
-- la usa en el mismo lote. Verificado en una base desechable: 000 → 005…022 → CHECKDB limpio → la API arranca con
-- Database:ApplyMigrationsOnStartup=false sin migraciones pendientes. Ver Documentation/GuiaArranqueServidor_1.2.0.md.
--   sqlcmd -S localhost -U sa -C -I -b -d LOGAPI_CON -i 000_EsquemaBase_1.0.0.sql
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

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015202854_InitialSqlServerSchema'
)
BEGIN
    CREATE TABLE [DELIVERYORDER] (
        [Id] int NOT NULL IDENTITY,
        [Customer] nvarchar(200) NOT NULL,
        [Weight] decimal(12,2) NOT NULL,
        [DeliveryAddress] nvarchar(500) NOT NULL,
        [Sector] nvarchar(100) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ScheduledDate] datetime2 NULL,
        [Status] nvarchar(50) NOT NULL,
        [IsPriority] bit NOT NULL,
        [PriorityReason] nvarchar(500) NOT NULL,
        CONSTRAINT [PK_DELIVERYORDER] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015202854_InitialSqlServerSchema'
)
BEGIN
    CREATE TABLE [VEHICLES] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(150) NOT NULL,
        [Capacity] decimal(12,2) NOT NULL,
        [IsAvailable] bit NOT NULL,
        CONSTRAINT [PK_VEHICLES] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015202854_InitialSqlServerSchema'
)
BEGIN
    CREATE TABLE [ORDERSTATUSHISTORIES] (
        [Id] int NOT NULL IDENTITY,
        [OrderId] int NOT NULL,
        [PreviousStatus] nvarchar(50) NOT NULL,
        [NewStatus] nvarchar(50) NOT NULL,
        [ChangedByUserId] nvarchar(100) NOT NULL,
        [ChangedAt] datetime2 NOT NULL,
        [TicketReference] nvarchar(100) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        CONSTRAINT [PK_ORDERSTATUSHISTORIES] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ORDERSTATUSHISTORIES_DELIVERYORDER_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015202854_InitialSqlServerSchema'
)
BEGIN
    CREATE INDEX [IX_DELIVERYORDER_ScheduledDate] ON [DELIVERYORDER] ([ScheduledDate]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015202854_InitialSqlServerSchema'
)
BEGIN
    CREATE INDEX [IX_DELIVERYORDER_Status] ON [DELIVERYORDER] ([Status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015202854_InitialSqlServerSchema'
)
BEGIN
    CREATE INDEX [IX_ORDERSTATUSHISTORIES_ChangedAt] ON [ORDERSTATUSHISTORIES] ([ChangedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015202854_InitialSqlServerSchema'
)
BEGIN
    CREATE INDEX [IX_ORDERSTATUSHISTORIES_OrderId] ON [ORDERSTATUSHISTORIES] ([OrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015202854_InitialSqlServerSchema'
)
BEGIN
    CREATE INDEX [IX_VEHICLES_IsAvailable] ON [VEHICLES] ([IsAvailable]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015202854_InitialSqlServerSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261015202854_InitialSqlServerSchema', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015212747_AlignOrderModelsAndHistory'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ORDERSTATUSHISTORIES]') AND [c].[name] = N'TicketReference');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [ORDERSTATUSHISTORIES] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [ORDERSTATUSHISTORIES] ALTER COLUMN [TicketReference] nvarchar(100) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015212747_AlignOrderModelsAndHistory'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[DELIVERYORDER]') AND [c].[name] = N'PriorityReason');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [DELIVERYORDER] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [DELIVERYORDER] ALTER COLUMN [PriorityReason] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015212747_AlignOrderModelsAndHistory'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261015212747_AlignOrderModelsAndHistory', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019224530_AddVehicleDetailAndHistory'
)
BEGIN
    ALTER TABLE [VEHICLES] ADD [Brand] nvarchar(150) NOT NULL DEFAULT N'';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019224530_AddVehicleDetailAndHistory'
)
BEGIN
    ALTER TABLE [VEHICLES] ADD [LicensePlate] nvarchar(50) NOT NULL DEFAULT N'';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019224530_AddVehicleDetailAndHistory'
)
BEGIN
    ALTER TABLE [VEHICLES] ADD [Model] nvarchar(150) NOT NULL DEFAULT N'';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019224530_AddVehicleDetailAndHistory'
)
BEGIN
    CREATE TABLE [VEHICLEHISTORY] (
        [Id] int NOT NULL IDENTITY,
        [VehicleId] int NOT NULL,
        [PropertyName] nvarchar(100) NOT NULL,
        [OldValue] nvarchar(500) NULL,
        [NewValue] nvarchar(500) NULL,
        [ChangeByUser] nvarchar(100) NOT NULL,
        [ChangedAt] datetime2 NOT NULL,
        [Reason] nvarchar(500) NULL,
        CONSTRAINT [PK_VEHICLEHISTORY] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VEHICLEHISTORY_VEHICLES_VehicleId] FOREIGN KEY ([VehicleId]) REFERENCES [VEHICLES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019224530_AddVehicleDetailAndHistory'
)
BEGIN
    CREATE INDEX [IX_VEHICLEHISTORY_ChangedAt] ON [VEHICLEHISTORY] ([ChangedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019224530_AddVehicleDetailAndHistory'
)
BEGIN
    CREATE INDEX [IX_VEHICLEHISTORY_VehicleId] ON [VEHICLEHISTORY] ([VehicleId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019224530_AddVehicleDetailAndHistory'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261019224530_AddVehicleDetailAndHistory', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023223418_AddAuthUsers'
)
BEGIN
    CREATE TABLE [AUTHUSERS] (
        [Id] nvarchar(50) NOT NULL,
        [Username] nvarchar(50) NOT NULL,
        [PasswordHash] nvarchar(500) NOT NULL,
        [Role] nvarchar(50) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AUTHUSERS] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023223418_AddAuthUsers'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AUTHUSERS_Username] ON [AUTHUSERS] ([Username]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023223418_AddAuthUsers'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261023223418_AddAuthUsers', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026035537_AddLoadsAndLoadOrders'
)
BEGIN
    CREATE TABLE [LOADS] (
        [Id] int NOT NULL IDENTITY,
        [VehicleId] int NOT NULL,
        [RouteDate] datetime2 NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [TotalWeight] decimal(12,2) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_LOADS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LOADS_VEHICLES_VehicleId] FOREIGN KEY ([VehicleId]) REFERENCES [VEHICLES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026035537_AddLoadsAndLoadOrders'
)
BEGIN
    CREATE TABLE [LOADORDERS] (
        [Id] int NOT NULL IDENTITY,
        [LoadId] int NOT NULL,
        [OrderId] int NOT NULL,
        [Sequence] int NOT NULL,
        [AssignedWeight] decimal(12,2) NOT NULL,
        CONSTRAINT [PK_LOADORDERS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LOADORDERS_DELIVERYORDER_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LOADORDERS_LOADS_LoadId] FOREIGN KEY ([LoadId]) REFERENCES [LOADS] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026035537_AddLoadsAndLoadOrders'
)
BEGIN
    CREATE UNIQUE INDEX [IX_LOADORDERS_LoadId_OrderId] ON [LOADORDERS] ([LoadId], [OrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026035537_AddLoadsAndLoadOrders'
)
BEGIN
    CREATE INDEX [IX_LOADORDERS_OrderId] ON [LOADORDERS] ([OrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026035537_AddLoadsAndLoadOrders'
)
BEGIN
    CREATE INDEX [IX_LOADS_VehicleId_RouteDate] ON [LOADS] ([VehicleId], [RouteDate]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026035537_AddLoadsAndLoadOrders'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261026035537_AddLoadsAndLoadOrders', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026162819_AddPartialDeliveries'
)
BEGIN
    CREATE TABLE [PARTIALDELIVERIES] (
        [Id] int NOT NULL IDENTITY,
        [OrderId] int NOT NULL,
        [OrderedWeight] decimal(12,2) NOT NULL,
        [DeliveredWeight] decimal(12,2) NOT NULL,
        [PendingWeight] decimal(12,2) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [Comments] nvarchar(1000) NULL,
        [RescheduledDate] datetime2 NULL,
        [RegisteredByUserId] nvarchar(100) NOT NULL,
        [RegisteredAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_PARTIALDELIVERIES] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PARTIALDELIVERIES_DELIVERYORDER_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026162819_AddPartialDeliveries'
)
BEGIN
    CREATE INDEX [IX_PARTIALDELIVERIES_OrderId] ON [PARTIALDELIVERIES] ([OrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026162819_AddPartialDeliveries'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261026162819_AddPartialDeliveries', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028012648_AddExternalFolioToDeliveryOrders'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [ExternalFolio] nvarchar(100) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028012648_AddExternalFolioToDeliveryOrders'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_DELIVERYORDER_ExternalFolio] ON [DELIVERYORDER] ([ExternalFolio]) WHERE [ExternalFolio] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028012648_AddExternalFolioToDeliveryOrders'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261028012648_AddExternalFolioToDeliveryOrders', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028022159_AddDeliveryEvidence'
)
BEGIN
    CREATE TABLE [DELIVERYEVIDENCES] (
        [Id] int NOT NULL IDENTITY,
        [OrderId] int NOT NULL,
        [EvidenceType] nvarchar(50) NOT NULL,
        [OriginalFileName] nvarchar(255) NOT NULL,
        [StoredFileName] nvarchar(255) NOT NULL,
        [ContentType] nvarchar(100) NOT NULL,
        [FileSize] bigint NOT NULL,
        [Comments] nvarchar(1000) NULL,
        [UploadedByUserId] nvarchar(100) NOT NULL,
        [UploadedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_DELIVERYEVIDENCES] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DELIVERYEVIDENCES_DELIVERYORDER_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028022159_AddDeliveryEvidence'
)
BEGIN
    CREATE INDEX [IX_DELIVERYEVIDENCES_OrderId] ON [DELIVERYEVIDENCES] ([OrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028022159_AddDeliveryEvidence'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261028022159_AddDeliveryEvidence', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [VEHICLES] ADD [AvailabilityReason] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [VEHICLES] ADD [CurrentLoadId] int NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [VEHICLES] ADD [IsActive] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [VEHICLES] ADD [RowVersion] rowversion NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [VEHICLES] ADD [UnavailableSinceUtc] datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [LOADS] ADD [ReturnLatitude] decimal(18,2) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [LOADS] ADD [ReturnLocation] nvarchar(max) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [LOADS] ADD [ReturnLongitude] decimal(18,2) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [LOADS] ADD [ReturnedAtUtc] datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [LOADS] ADD [ReturnedByUserId] nvarchar(max) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [CustomerId] int NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [DeliveryLatitude] decimal(9,6) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [DeliveryLongitude] decimal(9,6) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [PriorityLevel] int NOT NULL DEFAULT 3;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE TABLE [CUSTOMERS] (
        [Id] int NOT NULL IDENTITY,
        [CustomerCode] nvarchar(50) NOT NULL,
        [LegalName] nvarchar(250) NOT NULL,
        [TaxId] nvarchar(50) NULL,
        [ContactName] nvarchar(200) NOT NULL,
        [Phone] nvarchar(50) NOT NULL,
        [Email] nvarchar(200) NOT NULL,
        [DefaultDeliveryAddress] nvarchar(500) NOT NULL,
        [DefaultSector] nvarchar(100) NULL,
        [DefaultLatitude] decimal(9,6) NULL,
        [DefaultLongitude] decimal(9,6) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CUSTOMERS] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE TABLE [SUPPLIERS] (
        [Id] int NOT NULL IDENTITY,
        [SupplierCode] nvarchar(50) NOT NULL,
        [LegalName] nvarchar(250) NOT NULL,
        [TaxId] nvarchar(50) NOT NULL,
        [ContactName] nvarchar(max) NOT NULL,
        [Phone] nvarchar(max) NOT NULL,
        [Email] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_SUPPLIERS] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE TABLE [WAREHOUSES] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Address] nvarchar(500) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_WAREHOUSES] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE TABLE [WarehouseTransfers] (
        [Id] int NOT NULL IDENTITY,
        [Folio] nvarchar(max) NOT NULL,
        [SourceWarehouseId] int NOT NULL,
        [DestinationWarehouseId] int NOT NULL,
        [Status] int NOT NULL,
        [RequestedByUserId] nvarchar(max) NOT NULL,
        [ReceivedByUserId] nvarchar(max) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ReceivedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_WarehouseTransfers] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE TABLE [PURCHASEORDERS] (
        [Id] int NOT NULL IDENTITY,
        [Folio] nvarchar(50) NOT NULL,
        [SupplierId] int NOT NULL,
        [DestinationWarehouseId] int NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [CreatedByUserId] nvarchar(100) NOT NULL,
        [ApprovedByUserId] nvarchar(100) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_PURCHASEORDERS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PURCHASEORDERS_SUPPLIERS_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [SUPPLIERS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PURCHASEORDERS_WAREHOUSES_DestinationWarehouseId] FOREIGN KEY ([DestinationWarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE TABLE [WarehouseTransferLines] (
        [Id] int NOT NULL IDENTITY,
        [WarehouseTransferId] int NOT NULL,
        [PartNumber] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [Quantity] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_WarehouseTransferLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WarehouseTransferLines_WarehouseTransfers_WarehouseTransferId] FOREIGN KEY ([WarehouseTransferId]) REFERENCES [WarehouseTransfers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE TABLE [PURCHASEORDERLINES] (
        [Id] int NOT NULL IDENTITY,
        [PurchaseOrderId] int NOT NULL,
        [LineNumber] int NOT NULL,
        [PartNumber] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [UnitCost] decimal(18,2) NOT NULL,
        [TotalCost] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_PURCHASEORDERLINES] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PURCHASEORDERLINES_PURCHASEORDERS_PurchaseOrderId] FOREIGN KEY ([PurchaseOrderId]) REFERENCES [PURCHASEORDERS] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE INDEX [IX_VEHICLES_IsActive_IsAvailable] ON [VEHICLES] ([IsActive], [IsAvailable]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE INDEX [IX_DELIVERYORDER_CustomerId] ON [DELIVERYORDER] ([CustomerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE INDEX [IX_DELIVERYORDER_Sector_PriorityLevel_ScheduledDate] ON [DELIVERYORDER] ([Sector], [PriorityLevel], [ScheduledDate]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CUSTOMERS_CustomerCode] ON [CUSTOMERS] ([CustomerCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE INDEX [IX_CUSTOMERS_LegalName] ON [CUSTOMERS] ([LegalName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE INDEX [IX_PURCHASEORDERLINES_PurchaseOrderId] ON [PURCHASEORDERLINES] ([PurchaseOrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE INDEX [IX_PURCHASEORDERS_DestinationWarehouseId] ON [PURCHASEORDERS] ([DestinationWarehouseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PURCHASEORDERS_Folio] ON [PURCHASEORDERS] ([Folio]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE INDEX [IX_PURCHASEORDERS_SupplierId] ON [PURCHASEORDERS] ([SupplierId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SUPPLIERS_SupplierCode] ON [SUPPLIERS] ([SupplierCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SUPPLIERS_TaxId] ON [SUPPLIERS] ([TaxId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE UNIQUE INDEX [IX_WAREHOUSES_Code] ON [WAREHOUSES] ([Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    CREATE INDEX [IX_WarehouseTransferLines_WarehouseTransferId] ON [WarehouseTransferLines] ([WarehouseTransferId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD CONSTRAINT [FK_DELIVERYORDER_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102224127_AddFleetCustomersAndPurchasing'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261102224127_AddFleetCustomersAndPurchasing', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103054336_AddPlannedRouteDataToLoads'
)
BEGIN
    ALTER TABLE [LOADS] ADD [PlannedPolyline] nvarchar(max) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103054336_AddPlannedRouteDataToLoads'
)
BEGIN
    ALTER TABLE [LOADS] ADD [RouteMode] nvarchar(20) NOT NULL DEFAULT N'';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103054336_AddPlannedRouteDataToLoads'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261103054336_AddPlannedRouteDataToLoads', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106230000_AddWorkflowReturnAndNotifications'
)
BEGIN
    IF COL_LENGTH('dbo.WAREHOUSES', 'Type') IS NULL
        ALTER TABLE dbo.WAREHOUSES ADD [Type] nvarchar(20) NOT NULL
            CONSTRAINT DF_WAREHOUSES_Type DEFAULT N'Warehouse';
    IF COL_LENGTH('dbo.WAREHOUSES', 'Latitude') IS NULL
        ALTER TABLE dbo.WAREHOUSES ADD Latitude decimal(9,6) NULL;
    IF COL_LENGTH('dbo.WAREHOUSES', 'Longitude') IS NULL
        ALTER TABLE dbo.WAREHOUSES ADD Longitude decimal(9,6) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106230000_AddWorkflowReturnAndNotifications'
)
BEGIN
    IF COL_LENGTH('dbo.LOADS', 'OriginWarehouseId') IS NULL
        ALTER TABLE dbo.LOADS ADD OriginWarehouseId int NULL;
    IF COL_LENGTH('dbo.LOADS', 'ReturnWarehouseId') IS NULL
        ALTER TABLE dbo.LOADS ADD ReturnWarehouseId int NULL;
    IF COL_LENGTH('dbo.LOADS', 'ActualReturnWarehouseId') IS NULL
        ALTER TABLE dbo.LOADS ADD ActualReturnWarehouseId int NULL;
    IF COL_LENGTH('dbo.LOADS', 'DriverUserId') IS NULL
        ALTER TABLE dbo.LOADS ADD DriverUserId nvarchar(50) NULL;
    IF COL_LENGTH('dbo.LOADS', 'DispatchedAtUtc') IS NULL
        ALTER TABLE dbo.LOADS ADD DispatchedAtUtc datetime2 NULL;
    IF COL_LENGTH('dbo.LOADS', 'CompletedAtUtc') IS NULL
        ALTER TABLE dbo.LOADS ADD CompletedAtUtc datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106230000_AddWorkflowReturnAndNotifications'
)
BEGIN
    ALTER TABLE dbo.LOADS ALTER COLUMN ReturnLatitude decimal(9,6) NULL;
    ALTER TABLE dbo.LOADS ALTER COLUMN ReturnLongitude decimal(9,6) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106230000_AddWorkflowReturnAndNotifications'
)
BEGIN
    IF OBJECT_ID(N'FK_LOADS_WAREHOUSES_ReturnWarehouseId', N'F') IS NULL
        ALTER TABLE dbo.LOADS ADD CONSTRAINT FK_LOADS_WAREHOUSES_ReturnWarehouseId
            FOREIGN KEY (ReturnWarehouseId) REFERENCES dbo.WAREHOUSES(Id);
    IF OBJECT_ID(N'FK_LOADS_WAREHOUSES_OriginWarehouseId', N'F') IS NULL
        ALTER TABLE dbo.LOADS ADD CONSTRAINT FK_LOADS_WAREHOUSES_OriginWarehouseId
            FOREIGN KEY (OriginWarehouseId) REFERENCES dbo.WAREHOUSES(Id);
    IF OBJECT_ID(N'FK_LOADS_WAREHOUSES_ActualReturnWarehouseId', N'F') IS NULL
        ALTER TABLE dbo.LOADS ADD CONSTRAINT FK_LOADS_WAREHOUSES_ActualReturnWarehouseId
            FOREIGN KEY (ActualReturnWarehouseId) REFERENCES dbo.WAREHOUSES(Id);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_Status' AND object_id = OBJECT_ID(N'dbo.LOADS'))
        CREATE INDEX IX_LOADS_Status ON dbo.LOADS(Status);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_DriverUserId' AND object_id = OBJECT_ID(N'dbo.LOADS'))
        CREATE INDEX IX_LOADS_DriverUserId ON dbo.LOADS(DriverUserId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_ReturnWarehouseId' AND object_id = OBJECT_ID(N'dbo.LOADS'))
        CREATE INDEX IX_LOADS_ReturnWarehouseId ON dbo.LOADS(ReturnWarehouseId);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106230000_AddWorkflowReturnAndNotifications'
)
BEGIN
    IF COL_LENGTH('dbo.DELIVERYORDER', 'AssignedToUserId') IS NULL
        ALTER TABLE dbo.DELIVERYORDER ADD AssignedToUserId nvarchar(50) NULL;
    IF COL_LENGTH('dbo.DELIVERYORDER', 'AssignedAtUtc') IS NULL
        ALTER TABLE dbo.DELIVERYORDER ADD AssignedAtUtc datetime2 NULL;
    IF COL_LENGTH('dbo.DELIVERYORDER', 'StageEnteredAtUtc') IS NULL
        ALTER TABLE dbo.DELIVERYORDER ADD StageEnteredAtUtc datetime2 NULL;
    IF COL_LENGTH('dbo.DELIVERYORDER', 'RowVersion') IS NULL
        ALTER TABLE dbo.DELIVERYORDER ADD RowVersion rowversion NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106230000_AddWorkflowReturnAndNotifications'
)
BEGIN
    UPDATE o SET StageEnteredAtUtc = COALESCE(
        (SELECT MAX(h.ChangedAt) FROM dbo.ORDERSTATUSHISTORIES h
          WHERE h.OrderId = o.Id AND h.NewStatus = o.Status),
        o.CreatedAt)
    FROM dbo.DELIVERYORDER o
    WHERE o.StageEnteredAtUtc IS NULL;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DELIVERYORDER_Status_StageEnteredAtUtc' AND object_id = OBJECT_ID(N'dbo.DELIVERYORDER'))
        CREATE INDEX IX_DELIVERYORDER_Status_StageEnteredAtUtc ON dbo.DELIVERYORDER(Status, StageEnteredAtUtc);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106230000_AddWorkflowReturnAndNotifications'
)
BEGIN
    IF OBJECT_ID(N'dbo.INVENTORYMOVEMENTS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_Reference' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
        CREATE INDEX IX_INVENTORYMOVEMENTS_Reference ON dbo.INVENTORYMOVEMENTS(ReferenceType, ReferenceId);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106230000_AddWorkflowReturnAndNotifications'
)
BEGIN
    IF OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.WORKFLOWNOTIFICATIONS
        (
            Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_WORKFLOWNOTIFICATIONS PRIMARY KEY,
            RecipientUserId nvarchar(50) NOT NULL,
            Module nvarchar(50) NOT NULL,
            EntityType nvarchar(50) NOT NULL,
            EntityId int NOT NULL,
            Title nvarchar(200) NOT NULL,
            Message nvarchar(1000) NOT NULL,
            Link nvarchar(300) NULL,
            Department nvarchar(50) NULL,
            IsRead bit NOT NULL CONSTRAINT DF_WORKFLOWNOTIFICATIONS_IsRead DEFAULT 0,
            IsCompleted bit NOT NULL CONSTRAINT DF_WORKFLOWNOTIFICATIONS_IsCompleted DEFAULT 0,
            CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_WORKFLOWNOTIFICATIONS_Created DEFAULT SYSUTCDATETIME(),
            ReadAtUtc datetime2 NULL,
            CompletedAtUtc datetime2 NULL,
            CONSTRAINT FK_WORKFLOWNOTIFICATIONS_AUTHUSERS FOREIGN KEY (RecipientUserId)
                REFERENCES dbo.AUTHUSERS(Id) ON DELETE CASCADE
        );
        CREATE INDEX IX_WORKFLOWNOTIFICATIONS_Recipient ON dbo.WORKFLOWNOTIFICATIONS(RecipientUserId, IsRead, CreatedAtUtc);
        CREATE INDEX IX_WORKFLOWNOTIFICATIONS_Entity ON dbo.WORKFLOWNOTIFICATIONS(EntityType, EntityId, IsCompleted);
    END;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106230000_AddWorkflowReturnAndNotifications'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261106230000_AddWorkflowReturnAndNotifications', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107180000_AddInventoryFulfillment'
)
BEGIN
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
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107180000_AddInventoryFulfillment'
)
BEGIN
    ALTER TABLE dbo.WarehouseTransferLines ALTER COLUMN Quantity decimal(18,3) NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107180000_AddInventoryFulfillment'
)
BEGIN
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
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107180000_AddInventoryFulfillment'
)
BEGIN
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
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107180000_AddInventoryFulfillment'
)
BEGIN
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
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107180000_AddInventoryFulfillment'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107180000_AddInventoryFulfillment', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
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
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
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
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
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
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_WAREHOUSESTOCKS_WAREHOUSE', N'F') IS NOT NULL AND OBJECT_ID(N'dbo.FK_WAREHOUSESTOCKS_WAREHOUSES_WarehouseId', N'F') IS NULL
        EXEC sp_rename N'dbo.FK_WAREHOUSESTOCKS_WAREHOUSE', N'FK_WAREHOUSESTOCKS_WAREHOUSES_WarehouseId', N'OBJECT';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_WAREHOUSESTOCKS_MATERIAL', N'F') IS NOT NULL AND OBJECT_ID(N'dbo.FK_WAREHOUSESTOCKS_MATERIALS_MaterialId', N'F') IS NULL
        EXEC sp_rename N'dbo.FK_WAREHOUSESTOCKS_MATERIAL', N'FK_WAREHOUSESTOCKS_MATERIALS_MaterialId', N'OBJECT';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_INVENTORYMOVEMENTS_WAREHOUSE', N'F') IS NOT NULL AND OBJECT_ID(N'dbo.FK_INVENTORYMOVEMENTS_WAREHOUSES_WarehouseId', N'F') IS NULL
        EXEC sp_rename N'dbo.FK_INVENTORYMOVEMENTS_WAREHOUSE', N'FK_INVENTORYMOVEMENTS_WAREHOUSES_WarehouseId', N'OBJECT';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_INVENTORYMOVEMENTS_MATERIAL', N'F') IS NOT NULL AND OBJECT_ID(N'dbo.FK_INVENTORYMOVEMENTS_MATERIALS_MaterialId', N'F') IS NULL
        EXEC sp_rename N'dbo.FK_INVENTORYMOVEMENTS_MATERIAL', N'FK_INVENTORYMOVEMENTS_MATERIALS_MaterialId', N'OBJECT';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_WORKFLOWNOTIFICATIONS_AUTHUSERS', N'F') IS NOT NULL AND OBJECT_ID(N'dbo.FK_WORKFLOWNOTIFICATIONS_AUTHUSERS_RecipientUserId', N'F') IS NULL
        EXEC sp_rename N'dbo.FK_WORKFLOWNOTIFICATIONS_AUTHUSERS', N'FK_WORKFLOWNOTIFICATIONS_AUTHUSERS_RecipientUserId', N'OBJECT';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_MATERIALS_SourceKey' AND object_id = OBJECT_ID(N'dbo.MATERIALS'))
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MATERIALS_SourceKey' AND object_id = OBJECT_ID(N'dbo.MATERIALS'))
        EXEC sp_rename N'dbo.MATERIALS.UX_MATERIALS_SourceKey', N'IX_MATERIALS_SourceKey', N'INDEX';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_WAREHOUSESTOCKS_Warehouse_Material' AND object_id = OBJECT_ID(N'dbo.WAREHOUSESTOCKS'))
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WAREHOUSESTOCKS_WarehouseId_MaterialId' AND object_id = OBJECT_ID(N'dbo.WAREHOUSESTOCKS'))
        EXEC sp_rename N'dbo.WAREHOUSESTOCKS.UX_WAREHOUSESTOCKS_Warehouse_Material', N'IX_WAREHOUSESTOCKS_WarehouseId_MaterialId', N'INDEX';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_Lookup' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_WarehouseId_MaterialId_CreatedAtUtc' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
        EXEC sp_rename N'dbo.INVENTORYMOVEMENTS.IX_INVENTORYMOVEMENTS_Lookup', N'IX_INVENTORYMOVEMENTS_WarehouseId_MaterialId_CreatedAtUtc', N'INDEX';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_Reference' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_ReferenceType_ReferenceId' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
        EXEC sp_rename N'dbo.INVENTORYMOVEMENTS.IX_INVENTORYMOVEMENTS_Reference', N'IX_INVENTORYMOVEMENTS_ReferenceType_ReferenceId', N'INDEX';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WORKFLOWNOTIFICATIONS_Recipient' AND object_id = OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS'))
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WORKFLOWNOTIFICATIONS_RecipientUserId_IsRead_CreatedAtUtc' AND object_id = OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS'))
        EXEC sp_rename N'dbo.WORKFLOWNOTIFICATIONS.IX_WORKFLOWNOTIFICATIONS_Recipient', N'IX_WORKFLOWNOTIFICATIONS_RecipientUserId_IsRead_CreatedAtUtc', N'INDEX';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WORKFLOWNOTIFICATIONS_Entity' AND object_id = OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS'))
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WORKFLOWNOTIFICATIONS_EntityType_EntityId_IsCompleted' AND object_id = OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS'))
        EXEC sp_rename N'dbo.WORKFLOWNOTIFICATIONS.IX_WORKFLOWNOTIFICATIONS_Entity', N'IX_WORKFLOWNOTIFICATIONS_EntityType_EntityId_IsCompleted', N'INDEX';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.WarehouseTransfers', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WarehouseTransfers_DeliveryOrderId' AND object_id = OBJECT_ID(N'dbo.WarehouseTransfers'))
        CREATE INDEX [IX_WarehouseTransfers_DeliveryOrderId] ON dbo.[WarehouseTransfers] ([DeliveryOrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.WarehouseTransfers', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WarehouseTransfers_Status' AND object_id = OBJECT_ID(N'dbo.WarehouseTransfers'))
        CREATE INDEX [IX_WarehouseTransfers_Status] ON dbo.[WarehouseTransfers] ([Status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.WarehouseTransferLines', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WarehouseTransferLines_MaterialId' AND object_id = OBJECT_ID(N'dbo.WarehouseTransferLines'))
        CREATE INDEX [IX_WarehouseTransferLines_MaterialId] ON dbo.[WarehouseTransferLines] ([MaterialId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.PURCHASEORDERS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PURCHASEORDERS_DeliveryOrderId' AND object_id = OBJECT_ID(N'dbo.PURCHASEORDERS'))
        CREATE INDEX [IX_PURCHASEORDERS_DeliveryOrderId] ON dbo.[PURCHASEORDERS] ([DeliveryOrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.PURCHASEORDERS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PURCHASEORDERS_Status' AND object_id = OBJECT_ID(N'dbo.PURCHASEORDERS'))
        CREATE INDEX [IX_PURCHASEORDERS_Status] ON dbo.[PURCHASEORDERS] ([Status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.PURCHASEORDERLINES', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PURCHASEORDERLINES_MaterialId' AND object_id = OBJECT_ID(N'dbo.PURCHASEORDERLINES'))
        CREATE INDEX [IX_PURCHASEORDERLINES_MaterialId] ON dbo.[PURCHASEORDERLINES] ([MaterialId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.LOADS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_ActualReturnWarehouseId' AND object_id = OBJECT_ID(N'dbo.LOADS'))
        CREATE INDEX [IX_LOADS_ActualReturnWarehouseId] ON dbo.[LOADS] ([ActualReturnWarehouseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.LOADS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_DriverUserId' AND object_id = OBJECT_ID(N'dbo.LOADS'))
        CREATE INDEX [IX_LOADS_DriverUserId] ON dbo.[LOADS] ([DriverUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.LOADS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_OriginWarehouseId' AND object_id = OBJECT_ID(N'dbo.LOADS'))
        CREATE INDEX [IX_LOADS_OriginWarehouseId] ON dbo.[LOADS] ([OriginWarehouseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.LOADS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_ReturnWarehouseId' AND object_id = OBJECT_ID(N'dbo.LOADS'))
        CREATE INDEX [IX_LOADS_ReturnWarehouseId] ON dbo.[LOADS] ([ReturnWarehouseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.LOADS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_Status' AND object_id = OBJECT_ID(N'dbo.LOADS'))
        CREATE INDEX [IX_LOADS_Status] ON dbo.[LOADS] ([Status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.DELIVERYORDER', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DELIVERYORDER_Status_StageEnteredAtUtc' AND object_id = OBJECT_ID(N'dbo.DELIVERYORDER'))
        CREATE INDEX [IX_DELIVERYORDER_Status_StageEnteredAtUtc] ON dbo.[DELIVERYORDER] ([Status], [StageEnteredAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.INVENTORYMOVEMENTS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_MaterialId' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
        CREATE INDEX [IX_INVENTORYMOVEMENTS_MaterialId] ON dbo.[INVENTORYMOVEMENTS] ([MaterialId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.INVENTORYMOVEMENTS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_ReferenceType_ReferenceId' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
        CREATE INDEX [IX_INVENTORYMOVEMENTS_ReferenceType_ReferenceId] ON dbo.[INVENTORYMOVEMENTS] ([ReferenceType], [ReferenceId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.INVENTORYMOVEMENTS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_WarehouseId_MaterialId_CreatedAtUtc' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
        CREATE INDEX [IX_INVENTORYMOVEMENTS_WarehouseId_MaterialId_CreatedAtUtc] ON dbo.[INVENTORYMOVEMENTS] ([WarehouseId], [MaterialId], [CreatedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.MATERIALS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MATERIALS_Group_IsActive' AND object_id = OBJECT_ID(N'dbo.MATERIALS'))
        CREATE INDEX [IX_MATERIALS_Group_IsActive] ON dbo.[MATERIALS] ([Group], [IsActive]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.MATERIALS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MATERIALS_PartNumber' AND object_id = OBJECT_ID(N'dbo.MATERIALS'))
        CREATE INDEX [IX_MATERIALS_PartNumber] ON dbo.[MATERIALS] ([PartNumber]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.MATERIALS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MATERIALS_SourceKey' AND object_id = OBJECT_ID(N'dbo.MATERIALS'))
        CREATE UNIQUE INDEX [IX_MATERIALS_SourceKey] ON dbo.[MATERIALS] ([SourceKey]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.WAREHOUSESTOCKS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WAREHOUSESTOCKS_MaterialId' AND object_id = OBJECT_ID(N'dbo.WAREHOUSESTOCKS'))
        CREATE INDEX [IX_WAREHOUSESTOCKS_MaterialId] ON dbo.[WAREHOUSESTOCKS] ([MaterialId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.WAREHOUSESTOCKS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WAREHOUSESTOCKS_WarehouseId_MaterialId' AND object_id = OBJECT_ID(N'dbo.WAREHOUSESTOCKS'))
        CREATE UNIQUE INDEX [IX_WAREHOUSESTOCKS_WarehouseId_MaterialId] ON dbo.[WAREHOUSESTOCKS] ([WarehouseId], [MaterialId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WORKFLOWNOTIFICATIONS_EntityType_EntityId_IsCompleted' AND object_id = OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS'))
        CREATE INDEX [IX_WORKFLOWNOTIFICATIONS_EntityType_EntityId_IsCompleted] ON dbo.[WORKFLOWNOTIFICATIONS] ([EntityType], [EntityId], [IsCompleted]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WORKFLOWNOTIFICATIONS_RecipientUserId_IsRead_CreatedAtUtc' AND object_id = OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS'))
        CREATE INDEX [IX_WORKFLOWNOTIFICATIONS_RecipientUserId_IsRead_CreatedAtUtc] ON dbo.[WORKFLOWNOTIFICATIONS] ([RecipientUserId], [IsRead], [CreatedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_LOADS_WAREHOUSES_ActualReturnWarehouseId', N'F') IS NULL
        ALTER TABLE dbo.[LOADS] ADD CONSTRAINT [FK_LOADS_WAREHOUSES_ActualReturnWarehouseId]
            FOREIGN KEY ([ActualReturnWarehouseId]) REFERENCES dbo.[WAREHOUSES] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_LOADS_WAREHOUSES_OriginWarehouseId', N'F') IS NULL
        ALTER TABLE dbo.[LOADS] ADD CONSTRAINT [FK_LOADS_WAREHOUSES_OriginWarehouseId]
            FOREIGN KEY ([OriginWarehouseId]) REFERENCES dbo.[WAREHOUSES] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_LOADS_WAREHOUSES_ReturnWarehouseId', N'F') IS NULL
        ALTER TABLE dbo.[LOADS] ADD CONSTRAINT [FK_LOADS_WAREHOUSES_ReturnWarehouseId]
            FOREIGN KEY ([ReturnWarehouseId]) REFERENCES dbo.[WAREHOUSES] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_PURCHASEORDERLINES_MATERIALS_MaterialId', N'F') IS NULL
        ALTER TABLE dbo.[PURCHASEORDERLINES] ADD CONSTRAINT [FK_PURCHASEORDERLINES_MATERIALS_MaterialId]
            FOREIGN KEY ([MaterialId]) REFERENCES dbo.[MATERIALS] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_PURCHASEORDERS_DELIVERYORDER_DeliveryOrderId', N'F') IS NULL
        ALTER TABLE dbo.[PURCHASEORDERS] ADD CONSTRAINT [FK_PURCHASEORDERS_DELIVERYORDER_DeliveryOrderId]
            FOREIGN KEY ([DeliveryOrderId]) REFERENCES dbo.[DELIVERYORDER] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_WarehouseTransferLines_MATERIALS_MaterialId', N'F') IS NULL
        ALTER TABLE dbo.[WarehouseTransferLines] ADD CONSTRAINT [FK_WarehouseTransferLines_MATERIALS_MaterialId]
            FOREIGN KEY ([MaterialId]) REFERENCES dbo.[MATERIALS] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_WarehouseTransfers_DELIVERYORDER_DeliveryOrderId', N'F') IS NULL
        ALTER TABLE dbo.[WarehouseTransfers] ADD CONSTRAINT [FK_WarehouseTransfers_DELIVERYORDER_DeliveryOrderId]
            FOREIGN KEY ([DeliveryOrderId]) REFERENCES dbo.[DELIVERYORDER] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_WAREHOUSESTOCKS_WAREHOUSES_WarehouseId', N'F') IS NULL
        ALTER TABLE dbo.[WAREHOUSESTOCKS] ADD CONSTRAINT [FK_WAREHOUSESTOCKS_WAREHOUSES_WarehouseId]
            FOREIGN KEY ([WarehouseId]) REFERENCES dbo.[WAREHOUSES] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_WAREHOUSESTOCKS_MATERIALS_MaterialId', N'F') IS NULL
        ALTER TABLE dbo.[WAREHOUSESTOCKS] ADD CONSTRAINT [FK_WAREHOUSESTOCKS_MATERIALS_MaterialId]
            FOREIGN KEY ([MaterialId]) REFERENCES dbo.[MATERIALS] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_INVENTORYMOVEMENTS_WAREHOUSES_WarehouseId', N'F') IS NULL
        ALTER TABLE dbo.[INVENTORYMOVEMENTS] ADD CONSTRAINT [FK_INVENTORYMOVEMENTS_WAREHOUSES_WarehouseId]
            FOREIGN KEY ([WarehouseId]) REFERENCES dbo.[WAREHOUSES] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_INVENTORYMOVEMENTS_MATERIALS_MaterialId', N'F') IS NULL
        ALTER TABLE dbo.[INVENTORYMOVEMENTS] ADD CONSTRAINT [FK_INVENTORYMOVEMENTS_MATERIALS_MaterialId]
            FOREIGN KEY ([MaterialId]) REFERENCES dbo.[MATERIALS] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    IF OBJECT_ID(N'dbo.FK_WORKFLOWNOTIFICATIONS_AUTHUSERS_RecipientUserId', N'F') IS NULL
        ALTER TABLE dbo.[WORKFLOWNOTIFICATIONS] ADD CONSTRAINT [FK_WORKFLOWNOTIFICATIONS_AUTHUSERS_RecipientUserId]
            FOREIGN KEY ([RecipientUserId]) REFERENCES dbo.[AUTHUSERS] ([Id]) ON DELETE CASCADE;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108000830_SyncModelSnapshot'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261108000830_SyncModelSnapshot', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    ALTER TABLE [VEHICLES] ADD [GpsDeviceId] nvarchar(100) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    CREATE TABLE [PRICELISTS] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Description] nvarchar(500) NULL,
        [Currency] nvarchar(10) NOT NULL,
        [WarehouseId] int NULL,
        [CustomerId] int NULL,
        [SeasonName] nvarchar(100) NULL,
        [ValidFrom] date NULL,
        [ValidTo] date NULL,
        [Priority] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedByUserId] nvarchar(100) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PRICELISTS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PRICELISTS_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PRICELISTS_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    CREATE TABLE [VEHICLEPOSITIONS] (
        [Id] bigint NOT NULL IDENTITY,
        [VehicleId] int NOT NULL,
        [LoadId] int NULL,
        [Latitude] decimal(9,6) NOT NULL,
        [Longitude] decimal(9,6) NOT NULL,
        [SpeedKmh] decimal(6,2) NULL,
        [HeadingDegrees] decimal(5,2) NULL,
        [AccuracyMeters] decimal(8,2) NULL,
        [Source] nvarchar(30) NOT NULL,
        [DeviceId] nvarchar(100) NULL,
        [RecordedAtUtc] datetime2 NOT NULL,
        [ReceivedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_VEHICLEPOSITIONS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VEHICLEPOSITIONS_VEHICLES_VehicleId] FOREIGN KEY ([VehicleId]) REFERENCES [VEHICLES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    CREATE TABLE [PRICELISTITEMS] (
        [Id] int NOT NULL IDENTITY,
        [PriceListId] int NOT NULL,
        [MaterialId] int NOT NULL,
        [UnitPrice] decimal(18,4) NOT NULL,
        [MinQuantity] decimal(18,3) NOT NULL,
        CONSTRAINT [PK_PRICELISTITEMS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PRICELISTITEMS_MATERIALS_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [MATERIALS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PRICELISTITEMS_PRICELISTS_PriceListId] FOREIGN KEY ([PriceListId]) REFERENCES [PRICELISTS] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_VEHICLES_GpsDeviceId] ON [VEHICLES] ([GpsDeviceId]) WHERE [GpsDeviceId] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    CREATE INDEX [IX_PRICELISTITEMS_MaterialId] ON [PRICELISTITEMS] ([MaterialId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PRICELISTITEMS_PriceListId_MaterialId_MinQuantity] ON [PRICELISTITEMS] ([PriceListId], [MaterialId], [MinQuantity]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PRICELISTS_Code] ON [PRICELISTS] ([Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    CREATE INDEX [IX_PRICELISTS_CustomerId] ON [PRICELISTS] ([CustomerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    CREATE INDEX [IX_PRICELISTS_IsActive_ValidFrom_ValidTo] ON [PRICELISTS] ([IsActive], [ValidFrom], [ValidTo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    CREATE INDEX [IX_PRICELISTS_WarehouseId] ON [PRICELISTS] ([WarehouseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    CREATE INDEX [IX_VEHICLEPOSITIONS_LoadId] ON [VEHICLEPOSITIONS] ([LoadId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    CREATE INDEX [IX_VEHICLEPOSITIONS_VehicleId_RecordedAtUtc] ON [VEHICLEPOSITIONS] ([VehicleId], [RecordedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108012806_AddPriceListsAndTelemetry'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261108012806_AddPriceListsAndTelemetry', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108070000_AddItSupportTickets'
)
BEGIN
    CREATE TABLE [TICKETS] (
        [Id] int NOT NULL IDENTITY,
        [TicketCode] nvarchar(20) NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [Description] nvarchar(4000) NOT NULL,
        [Priority] int NOT NULL,
        [Status] int NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [WarehouseId] int NULL,
        [ReportedByUserId] nvarchar(50) NOT NULL,
        [AssignedToUserId] nvarchar(50) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [ResolvedAtUtc] datetime2 NULL,
        [ResolutionNotes] nvarchar(2000) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_TICKETS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TICKETS_AUTHUSERS_AssignedToUserId] FOREIGN KEY ([AssignedToUserId]) REFERENCES [AUTHUSERS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TICKETS_AUTHUSERS_ReportedByUserId] FOREIGN KEY ([ReportedByUserId]) REFERENCES [AUTHUSERS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TICKETS_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108070000_AddItSupportTickets'
)
BEGIN
    CREATE INDEX [IX_TICKETS_AssignedToUserId] ON [TICKETS] ([AssignedToUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108070000_AddItSupportTickets'
)
BEGIN
    CREATE INDEX [IX_TICKETS_ReportedByUserId] ON [TICKETS] ([ReportedByUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108070000_AddItSupportTickets'
)
BEGIN
    CREATE INDEX [IX_TICKETS_Status_Priority] ON [TICKETS] ([Status], [Priority]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108070000_AddItSupportTickets'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TICKETS_TicketCode] ON [TICKETS] ([TicketCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108070000_AddItSupportTickets'
)
BEGIN
    CREATE INDEX [IX_TICKETS_WarehouseId] ON [TICKETS] ([WarehouseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108070000_AddItSupportTickets'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261108070000_AddItSupportTickets', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    ALTER TABLE [MATERIALS] ADD [IsObsolete] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    ALTER TABLE [MATERIALS] ADD [ObsoletedAtUtc] datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    ALTER TABLE [MATERIALS] ADD [ObsoletedByUserId] nvarchar(50) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    ALTER TABLE [MATERIALS] ADD [ObsoleteReason] nvarchar(300) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    CREATE INDEX [IX_MATERIALS_IsObsolete] ON [MATERIALS] ([IsObsolete]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    ALTER TABLE [PURCHASEORDERS] DROP CONSTRAINT [FK_PURCHASEORDERS_SUPPLIERS_SupplierId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[PURCHASEORDERS]') AND [c].[name] = N'SupplierId');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [PURCHASEORDERS] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [PURCHASEORDERS] ALTER COLUMN [SupplierId] int NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    ALTER TABLE [PURCHASEORDERS] ADD CONSTRAINT [FK_PURCHASEORDERS_SUPPLIERS_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [SUPPLIERS] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    ALTER TABLE [PURCHASEORDERS] ADD [Notes] nvarchar(1000) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    ALTER TABLE [PURCHASEORDERS] ADD [RequestFolio] nvarchar(50) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    ALTER TABLE [PURCHASEORDERS] ADD [ConvertedByUserId] nvarchar(100) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    ALTER TABLE [PURCHASEORDERS] ADD [ConvertedAtUtc] datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    ALTER TABLE [PURCHASEORDERS] ADD [CancelledByUserId] nvarchar(100) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    ALTER TABLE [PURCHASEORDERS] ADD [CancelledAtUtc] datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    ALTER TABLE [PURCHASEORDERS] ADD [CancellationReason] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108090000_AddMaterialLifecycleAndPurchaseRequests'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261108090000_AddMaterialLifecycleAndPurchaseRequests', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [AmountPaid] decimal(18,2) NOT NULL DEFAULT 0.0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [CustomerPhone] nvarchar(20) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [PaymentMethod] nvarchar(20) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [PaymentStatus] nvarchar(20) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [SalesWarehouseId] int NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [Subtotal] decimal(18,2) NOT NULL DEFAULT 0.0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [TaxAmount] decimal(18,2) NOT NULL DEFAULT 0.0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [Total] decimal(18,2) NOT NULL DEFAULT 0.0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    CREATE TABLE [SALESORDERLINES] (
        [Id] int NOT NULL IDENTITY,
        [DeliveryOrderId] int NOT NULL,
        [LineNumber] int NOT NULL,
        [MaterialId] int NOT NULL,
        [SourceKey] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [UnitOfMeasure] nvarchar(50) NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [UnitPrice] decimal(18,4) NOT NULL,
        [TaxRate] decimal(7,4) NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [Total] decimal(18,2) NOT NULL,
        [FulfillmentAction] nvarchar(20) NOT NULL,
        [WarehouseId] int NOT NULL,
        [SoldAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_SALESORDERLINES] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SALESORDERLINES_DELIVERYORDER_DeliveryOrderId] FOREIGN KEY ([DeliveryOrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_SALESORDERLINES_MATERIALS_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [MATERIALS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SALESORDERLINES_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    CREATE TABLE [SALESPAYMENTS] (
        [Id] int NOT NULL IDENTITY,
        [DeliveryOrderId] int NOT NULL,
        [Instrument] nvarchar(20) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [AmountTendered] decimal(18,2) NULL,
        [ChangeGiven] decimal(18,2) NULL,
        [Reference] nvarchar(60) NULL,
        [ReceivedByUserId] nvarchar(100) NOT NULL,
        [ReceivedAtUtc] datetime2 NOT NULL,
        [Notes] nvarchar(500) NULL,
        CONSTRAINT [PK_SALESPAYMENTS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SALESPAYMENTS_DELIVERYORDER_DeliveryOrderId] FOREIGN KEY ([DeliveryOrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    CREATE INDEX [IX_DELIVERYORDER_CustomerPhone] ON [DELIVERYORDER] ([CustomerPhone]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    CREATE INDEX [IX_DELIVERYORDER_SalesWarehouseId] ON [DELIVERYORDER] ([SalesWarehouseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    CREATE INDEX [IX_SALESORDERLINES_DeliveryOrderId] ON [SALESORDERLINES] ([DeliveryOrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    CREATE INDEX [IX_SALESORDERLINES_MaterialId_SoldAtUtc] ON [SALESORDERLINES] ([MaterialId], [SoldAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    CREATE INDEX [IX_SALESORDERLINES_SoldAtUtc] ON [SALESORDERLINES] ([SoldAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    CREATE INDEX [IX_SALESORDERLINES_WarehouseId_SoldAtUtc] ON [SALESORDERLINES] ([WarehouseId], [SoldAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    CREATE INDEX [IX_SALESPAYMENTS_DeliveryOrderId] ON [SALESPAYMENTS] ([DeliveryOrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD CONSTRAINT [FK_DELIVERYORDER_WAREHOUSES_SalesWarehouseId] FOREIGN KEY ([SalesWarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108100000_AddMultiLineSalesAndPayments'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261108100000_AddMultiLineSalesAndPayments', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    ALTER TABLE [TICKETS] DROP CONSTRAINT [FK_TICKETS_AUTHUSERS_ReportedByUserId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    DROP INDEX [IX_TICKETS_ReportedByUserId] ON [TICKETS];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[TICKETS]') AND [c].[name] = N'ReportedByUserId');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [TICKETS] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [TICKETS] ALTER COLUMN [ReportedByUserId] nvarchar(50) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    CREATE INDEX [IX_TICKETS_ReportedByUserId] ON [TICKETS] ([ReportedByUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    ALTER TABLE [TICKETS] ADD CONSTRAINT [FK_TICKETS_AUTHUSERS_ReportedByUserId] FOREIGN KEY ([ReportedByUserId]) REFERENCES [AUTHUSERS] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    ALTER TABLE [TICKETS] ADD [CorrelationId] nvarchar(64) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    ALTER TABLE [TICKETS] ADD [ErrorFingerprint] nvarchar(64) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    ALTER TABLE [TICKETS] ADD [ErrorPath] nvarchar(300) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    ALTER TABLE [TICKETS] ADD [ExceptionType] nvarchar(200) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    ALTER TABLE [TICKETS] ADD [LastOccurredAtUtc] datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    ALTER TABLE [TICKETS] ADD [OccurrenceCount] int NOT NULL DEFAULT 1;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    ALTER TABLE [TICKETS] ADD [Source] int NOT NULL DEFAULT 1;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    ALTER TABLE [TICKETS] ADD [TraceId] nvarchar(128) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    CREATE INDEX [IX_TICKETS_CorrelationId] ON [TICKETS] ([CorrelationId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    CREATE INDEX [IX_TICKETS_ErrorFingerprint_Status] ON [TICKETS] ([ErrorFingerprint], [Status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108110000_AddSystemIncidentTickets'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261108110000_AddSystemIncidentTickets', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109184003_AddPasswordRecovery'
)
BEGIN
    ALTER TABLE [AUTHUSERS] ADD [Email] nvarchar(200) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109184003_AddPasswordRecovery'
)
BEGIN
    CREATE TABLE [PASSWORDRESETTOKENS] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] nvarchar(50) NOT NULL,
        [TokenHash] nchar(64) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ExpiresAtUtc] datetime2 NOT NULL,
        [UsedAtUtc] datetime2 NULL,
        [IssuedBy] nvarchar(50) NOT NULL,
        [RequestedFromIp] nvarchar(64) NULL,
        CONSTRAINT [PK_PASSWORDRESETTOKENS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PASSWORDRESETTOKENS_AUTHUSERS_UserId] FOREIGN KEY ([UserId]) REFERENCES [AUTHUSERS] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109184003_AddPasswordRecovery'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AUTHUSERS_Email] ON [AUTHUSERS] ([Email]) WHERE [Email] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109184003_AddPasswordRecovery'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PASSWORDRESETTOKENS_TokenHash] ON [PASSWORDRESETTOKENS] ([TokenHash]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109184003_AddPasswordRecovery'
)
BEGIN
    CREATE INDEX [IX_PASSWORDRESETTOKENS_UserId_UsedAtUtc] ON [PASSWORDRESETTOKENS] ([UserId], [UsedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109184003_AddPasswordRecovery'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109184003_AddPasswordRecovery', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109214404_AddWarehouseScope'
)
BEGIN
    ALTER TABLE [VEHICLES] ADD [WarehouseId] int NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109214404_AddWarehouseScope'
)
BEGIN
    ALTER TABLE [AUTHUSERS] ADD [WarehouseId] int NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109214404_AddWarehouseScope'
)
BEGIN
    CREATE INDEX [IX_VEHICLES_WarehouseId] ON [VEHICLES] ([WarehouseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109214404_AddWarehouseScope'
)
BEGIN
    CREATE INDEX [IX_AUTHUSERS_WarehouseId] ON [AUTHUSERS] ([WarehouseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109214404_AddWarehouseScope'
)
BEGIN
    ALTER TABLE [AUTHUSERS] ADD CONSTRAINT [FK_AUTHUSERS_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE SET NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109214404_AddWarehouseScope'
)
BEGIN
    ALTER TABLE [VEHICLES] ADD CONSTRAINT [FK_VEHICLES_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE SET NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109214404_AddWarehouseScope'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109214404_AddWarehouseScope', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109220511_AddDiagnosticsAndAudit'
)
BEGIN
    CREATE TABLE [AUDITENTRIES] (
        [Id] bigint NOT NULL IDENTITY,
        [AtUtc] datetime2 NOT NULL,
        [UserId] nvarchar(50) NULL,
        [Username] nvarchar(50) NULL,
        [Role] nvarchar(50) NULL,
        [Action] nvarchar(10) NOT NULL,
        [EntityType] nvarchar(100) NOT NULL,
        [EntityKey] nvarchar(100) NOT NULL,
        [Changes] nvarchar(max) NULL,
        [Origin] nvarchar(300) NULL,
        [CorrelationId] nvarchar(64) NULL,
        [IpAddress] nvarchar(64) NULL,
        CONSTRAINT [PK_AUDITENTRIES] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109220511_AddDiagnosticsAndAudit'
)
BEGIN
    CREATE TABLE [ERRORLOGS] (
        [Id] bigint NOT NULL IDENTITY,
        [OccurredAtUtc] datetime2 NOT NULL,
        [LastOccurredAtUtc] datetime2 NOT NULL,
        [OccurrenceCount] int NOT NULL,
        [Source] nvarchar(20) NOT NULL,
        [Location] nvarchar(300) NOT NULL,
        [Message] nvarchar(2000) NOT NULL,
        [ExceptionType] nvarchar(200) NULL,
        [StackTrace] nvarchar(max) NULL,
        [CorrelationId] nvarchar(64) NULL,
        [AppVersion] nvarchar(40) NOT NULL,
        [UserId] nvarchar(50) NULL,
        [Username] nvarchar(50) NULL,
        [UserAgent] nvarchar(300) NULL,
        [Url] nvarchar(500) NULL,
        [StatusCode] int NULL,
        [Fingerprint] nvarchar(40) NOT NULL,
        CONSTRAINT [PK_ERRORLOGS] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109220511_AddDiagnosticsAndAudit'
)
BEGIN
    CREATE INDEX [IX_AUDITENTRIES_AtUtc] ON [AUDITENTRIES] ([AtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109220511_AddDiagnosticsAndAudit'
)
BEGIN
    CREATE INDEX [IX_AUDITENTRIES_EntityType_EntityKey] ON [AUDITENTRIES] ([EntityType], [EntityKey]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109220511_AddDiagnosticsAndAudit'
)
BEGIN
    CREATE INDEX [IX_AUDITENTRIES_UserId] ON [AUDITENTRIES] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109220511_AddDiagnosticsAndAudit'
)
BEGIN
    CREATE INDEX [IX_ERRORLOGS_Fingerprint_LastOccurredAtUtc] ON [ERRORLOGS] ([Fingerprint], [LastOccurredAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109220511_AddDiagnosticsAndAudit'
)
BEGIN
    CREATE INDEX [IX_ERRORLOGS_Source_LastOccurredAtUtc] ON [ERRORLOGS] ([Source], [LastOccurredAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109220511_AddDiagnosticsAndAudit'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109220511_AddDiagnosticsAndAudit', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109222522_AddDeliveryZones'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [DeliverySurcharge] decimal(12,2) NOT NULL DEFAULT 0.0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109222522_AddDeliveryZones'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [DeliveryZone] nvarchar(10) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109222522_AddDeliveryZones'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109222522_AddDeliveryZones', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261110180000_AddWarehouseDescription'
)
BEGIN
    ALTER TABLE [WAREHOUSES] ADD [Description] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261110180000_AddWarehouseDescription'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261110180000_AddWarehouseDescription', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111120000_AddWarehouseGeoFields'
)
BEGIN
    ALTER TABLE [WAREHOUSES] ADD [City] nvarchar(100) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111120000_AddWarehouseGeoFields'
)
BEGIN
    ALTER TABLE [WAREHOUSES] ADD [State] nvarchar(100) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111120000_AddWarehouseGeoFields'
)
BEGIN
    ALTER TABLE [WAREHOUSES] ADD [PostalCode] nvarchar(10) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111120000_AddWarehouseGeoFields'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[WAREHOUSES]') AND [c].[name] = N'Latitude');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [WAREHOUSES] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [WAREHOUSES] ALTER COLUMN [Latitude] decimal(11,8) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111120000_AddWarehouseGeoFields'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[WAREHOUSES]') AND [c].[name] = N'Longitude');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [WAREHOUSES] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [WAREHOUSES] ALTER COLUMN [Longitude] decimal(11,8) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111120000_AddWarehouseGeoFields'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261111120000_AddWarehouseGeoFields', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112090000_RenameOwnerRoleToDirection'
)
BEGIN
    UPDATE [AUTHUSERS] SET [Role] = N'Direction' WHERE [Role] = N'Owner';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112090000_RenameOwnerRoleToDirection'
)
BEGIN
    UPDATE [WORKFLOWNOTIFICATIONS] SET [Department] = N'Direction' WHERE [Department] = N'Owner';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112090000_RenameOwnerRoleToDirection'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261112090000_RenameOwnerRoleToDirection', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [SALESPAYMENTS] ADD [CashRegisterCutId] int NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [SALESORDERLINES] ADD [DiscountAmount] decimal(18,2) NOT NULL DEFAULT 0.0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [SALESORDERLINES] ADD [IepsAmount] decimal(18,2) NOT NULL DEFAULT 0.0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [SALESORDERLINES] ADD [IepsRate] decimal(7,4) NOT NULL DEFAULT 0.0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [MATERIALS] ADD [IepsRate] decimal(7,4) NOT NULL DEFAULT 0.0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [DiscountAmount] decimal(18,2) NOT NULL DEFAULT 0.0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [IepsAmount] decimal(18,2) NOT NULL DEFAULT 0.0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [CUSTOMERS] ADD [CfdiUse] nvarchar(4) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [CUSTOMERS] ADD [CreditDays] int NOT NULL DEFAULT 30;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [CUSTOMERS] ADD [CreditLimit] decimal(18,2) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [CUSTOMERS] ADD [DeclaredMonthlyIncome] decimal(18,2) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [CUSTOMERS] ADD [FiscalPostalCode] nvarchar(5) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [CUSTOMERS] ADD [FiscalRegime] nvarchar(3) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [CUSTOMERS] ADD [IsCreditCandidate] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE TABLE [CORTECAJA] (
        [Id] int NOT NULL IDENTITY,
        [WarehouseId] int NOT NULL,
        [BusinessDate] datetime2 NOT NULL,
        [Sequence] int NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [OpenedAtUtc] datetime2 NOT NULL,
        [ClosedAtUtc] datetime2 NULL,
        [ClosedByUserId] nvarchar(100) NULL,
        [CashTotal] decimal(18,2) NOT NULL,
        [CreditCardTotal] decimal(18,2) NOT NULL,
        [DebitCardTotal] decimal(18,2) NOT NULL,
        [TransferTotal] decimal(18,2) NOT NULL,
        [WalletTotal] decimal(18,2) NOT NULL,
        [GrandTotal] decimal(18,2) NOT NULL,
        [PaymentsCount] int NOT NULL,
        [CountedCash] decimal(18,2) NULL,
        [CashDifference] decimal(18,2) NULL,
        [Notes] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_CORTECAJA] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CORTECAJA_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE TABLE [EVALUACIONCREDITICIA] (
        [Id] int NOT NULL IDENTITY,
        [CustomerId] int NOT NULL,
        [RequestedAmount] decimal(18,2) NOT NULL,
        [DeclaredMonthlyIncome] decimal(18,2) NOT NULL,
        [Score] int NOT NULL,
        [MinimumScore] int NOT NULL,
        [BureauProvider] nvarchar(60) NOT NULL,
        [BureauReference] nvarchar(60) NOT NULL,
        [ExternalDebt] decimal(18,2) NOT NULL,
        [CurrentOpenBalance] decimal(18,2) NOT NULL,
        [PaymentCapacity] decimal(18,2) NOT NULL,
        [MaxApprovedAmount] decimal(18,2) NOT NULL,
        [Decision] nvarchar(20) NOT NULL,
        [Reasons] nvarchar(1000) NOT NULL,
        [EvaluatedByUserId] nvarchar(100) NOT NULL,
        [EvaluatedAtUtc] datetime2 NOT NULL,
        [ExpiresAtUtc] datetime2 NOT NULL,
        [ConsumedByOrderId] int NULL,
        CONSTRAINT [PK_EVALUACIONCREDITICIA] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_EVALUACIONCREDITICIA_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE TABLE [POLIZASCONTABLES] (
        [Id] int NOT NULL IDENTITY,
        [Type] nvarchar(20) NOT NULL,
        [EntryDate] datetime2 NOT NULL,
        [Concept] nvarchar(300) NOT NULL,
        [SourceType] nvarchar(30) NOT NULL,
        [SourceId] nvarchar(50) NOT NULL,
        [DeliveryOrderId] int NULL,
        [WarehouseId] int NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_POLIZASCONTABLES] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_POLIZASCONTABLES_DELIVERYORDER_DeliveryOrderId] FOREIGN KEY ([DeliveryOrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_POLIZASCONTABLES_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE TABLE [CUENTASPORCOBRAR] (
        [Id] int NOT NULL IDENTITY,
        [DeliveryOrderId] int NOT NULL,
        [CustomerId] int NULL,
        [CustomerName] nvarchar(300) NOT NULL,
        [CustomerRfc] nvarchar(13) NULL,
        [WarehouseId] int NULL,
        [CreditEvaluationId] int NULL,
        [OriginalAmount] decimal(18,2) NOT NULL,
        [Balance] decimal(18,2) NOT NULL,
        [IssuedAtUtc] datetime2 NOT NULL,
        [CreditDays] int NOT NULL,
        [DueDate] datetime2 NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [PaidAtUtc] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_CUENTASPORCOBRAR] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CUENTASPORCOBRAR_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CUENTASPORCOBRAR_DELIVERYORDER_DeliveryOrderId] FOREIGN KEY ([DeliveryOrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CUENTASPORCOBRAR_EVALUACIONCREDITICIA_CreditEvaluationId] FOREIGN KEY ([CreditEvaluationId]) REFERENCES [EVALUACIONCREDITICIA] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CUENTASPORCOBRAR_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE TABLE [POLIZASCONTABLESDETALLE] (
        [Id] int NOT NULL IDENTITY,
        [AccountingEntryId] int NOT NULL,
        [LineNumber] int NOT NULL,
        [AccountCode] nvarchar(20) NOT NULL,
        [AccountName] nvarchar(150) NOT NULL,
        [Debit] decimal(18,2) NOT NULL,
        [Credit] decimal(18,2) NOT NULL,
        [Description] nvarchar(300) NULL,
        CONSTRAINT [PK_POLIZASCONTABLESDETALLE] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_POLIZASCONTABLESDETALLE_POLIZASCONTABLES_AccountingEntryId] FOREIGN KEY ([AccountingEntryId]) REFERENCES [POLIZASCONTABLES] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE TABLE [ABONOSCREDITO] (
        [Id] int NOT NULL IDENTITY,
        [AccountReceivableId] int NOT NULL,
        [SalesPaymentId] int NULL,
        [PartialityNumber] int NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [PreviousBalance] decimal(18,2) NOT NULL,
        [NewBalance] decimal(18,2) NOT NULL,
        [Instrument] nvarchar(20) NOT NULL,
        [PaymentFormCode] nvarchar(2) NOT NULL,
        [Reference] nvarchar(60) NULL,
        [PaidAtUtc] datetime2 NOT NULL,
        [ReceivedByUserId] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_ABONOSCREDITO] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ABONOSCREDITO_CUENTASPORCOBRAR_AccountReceivableId] FOREIGN KEY ([AccountReceivableId]) REFERENCES [CUENTASPORCOBRAR] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ABONOSCREDITO_SALESPAYMENTS_SalesPaymentId] FOREIGN KEY ([SalesPaymentId]) REFERENCES [SALESPAYMENTS] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE TABLE [FACTURASCFDI] (
        [Id] int NOT NULL IDENTITY,
        [Type] nvarchar(20) NOT NULL,
        [Serie] nvarchar(25) NOT NULL,
        [DeliveryOrderId] int NULL,
        [AccountReceivableId] int NULL,
        [RelatedInvoiceId] int NULL,
        [CreditPaymentId] int NULL,
        [WarehouseId] int NULL,
        [PaymentMethodCode] nvarchar(3) NULL,
        [PaymentFormCode] nvarchar(2) NULL,
        [IssuerRfc] nvarchar(13) NOT NULL,
        [IssuerName] nvarchar(300) NOT NULL,
        [IssuerFiscalRegime] nvarchar(3) NOT NULL,
        [ExpeditionPostalCode] nvarchar(5) NOT NULL,
        [ReceiverRfc] nvarchar(13) NOT NULL,
        [ReceiverName] nvarchar(300) NOT NULL,
        [ReceiverFiscalRegime] nvarchar(3) NOT NULL,
        [ReceiverPostalCode] nvarchar(5) NOT NULL,
        [CfdiUse] nvarchar(4) NOT NULL,
        [Currency] nvarchar(3) NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [Discount] decimal(18,2) NOT NULL,
        [IvaAmount] decimal(18,2) NOT NULL,
        [IepsAmount] decimal(18,2) NOT NULL,
        [Total] decimal(18,2) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Uuid] nvarchar(36) NULL,
        [StampedAtUtc] datetime2 NULL,
        [SatCertificateNumber] nvarchar(20) NULL,
        [PacProvider] nvarchar(60) NULL,
        [StampAttempts] int NOT NULL,
        [LastAttemptAtUtc] datetime2 NULL,
        [ErrorKind] nvarchar(20) NOT NULL,
        [LastError] nvarchar(2000) NULL,
        [Xml] nvarchar(max) NULL,
        [CancelledAtUtc] datetime2 NULL,
        [CancellationReason] nvarchar(2) NULL,
        [CancelledByUserId] nvarchar(100) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] nvarchar(100) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_FACTURASCFDI] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FACTURASCFDI_ABONOSCREDITO_CreditPaymentId] FOREIGN KEY ([CreditPaymentId]) REFERENCES [ABONOSCREDITO] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FACTURASCFDI_CUENTASPORCOBRAR_AccountReceivableId] FOREIGN KEY ([AccountReceivableId]) REFERENCES [CUENTASPORCOBRAR] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FACTURASCFDI_DELIVERYORDER_DeliveryOrderId] FOREIGN KEY ([DeliveryOrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FACTURASCFDI_FACTURASCFDI_RelatedInvoiceId] FOREIGN KEY ([RelatedInvoiceId]) REFERENCES [FACTURASCFDI] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FACTURASCFDI_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_SALESPAYMENTS_CashRegisterCutId] ON [SALESPAYMENTS] ([CashRegisterCutId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_SALESPAYMENTS_ReceivedAtUtc] ON [SALESPAYMENTS] ([ReceivedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_ABONOSCREDITO_AccountReceivableId] ON [ABONOSCREDITO] ([AccountReceivableId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_ABONOSCREDITO_PaidAtUtc] ON [ABONOSCREDITO] ([PaidAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ABONOSCREDITO_SalesPaymentId] ON [ABONOSCREDITO] ([SalesPaymentId]) WHERE [SalesPaymentId] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CORTECAJA_WarehouseId_BusinessDate_Sequence] ON [CORTECAJA] ([WarehouseId], [BusinessDate], [Sequence]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_CUENTASPORCOBRAR_CreditEvaluationId] ON [CUENTASPORCOBRAR] ([CreditEvaluationId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_CUENTASPORCOBRAR_CustomerId] ON [CUENTASPORCOBRAR] ([CustomerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CUENTASPORCOBRAR_DeliveryOrderId] ON [CUENTASPORCOBRAR] ([DeliveryOrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_CUENTASPORCOBRAR_Status_DueDate] ON [CUENTASPORCOBRAR] ([Status], [DueDate]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_CUENTASPORCOBRAR_WarehouseId] ON [CUENTASPORCOBRAR] ([WarehouseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_EVALUACIONCREDITICIA_CustomerId_EvaluatedAtUtc] ON [EVALUACIONCREDITICIA] ([CustomerId], [EvaluatedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_FACTURASCFDI_AccountReceivableId] ON [FACTURASCFDI] ([AccountReceivableId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_FACTURASCFDI_CreatedAtUtc] ON [FACTURASCFDI] ([CreatedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_FACTURASCFDI_CreditPaymentId] ON [FACTURASCFDI] ([CreditPaymentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_FACTURASCFDI_DeliveryOrderId] ON [FACTURASCFDI] ([DeliveryOrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_FACTURASCFDI_RelatedInvoiceId] ON [FACTURASCFDI] ([RelatedInvoiceId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_FACTURASCFDI_Status_Type] ON [FACTURASCFDI] ([Status], [Type]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FACTURASCFDI_Uuid] ON [FACTURASCFDI] ([Uuid]) WHERE [Uuid] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_FACTURASCFDI_WarehouseId] ON [FACTURASCFDI] ([WarehouseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_POLIZASCONTABLES_DeliveryOrderId] ON [POLIZASCONTABLES] ([DeliveryOrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_POLIZASCONTABLES_EntryDate] ON [POLIZASCONTABLES] ([EntryDate]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_POLIZASCONTABLES_SourceType_SourceId] ON [POLIZASCONTABLES] ([SourceType], [SourceId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_POLIZASCONTABLES_WarehouseId] ON [POLIZASCONTABLES] ([WarehouseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_POLIZASCONTABLESDETALLE_AccountCode] ON [POLIZASCONTABLESDETALLE] ([AccountCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    CREATE INDEX [IX_POLIZASCONTABLESDETALLE_AccountingEntryId] ON [POLIZASCONTABLESDETALLE] ([AccountingEntryId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    ALTER TABLE [SALESPAYMENTS] ADD CONSTRAINT [FK_SALESPAYMENTS_CORTECAJA_CashRegisterCutId] FOREIGN KEY ([CashRegisterCutId]) REFERENCES [CORTECAJA] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117012008_AddAccountingCfdiAndReceivables'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261117012008_AddAccountingCfdiAndReceivables', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    ALTER TABLE [SALESPAYMENTS] ADD [MaskedCardNumber] nvarchar(19) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    ALTER TABLE [PRICELISTS] ADD [FrequentCustomersOnly] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    ALTER TABLE [CUSTOMERS] ADD [FrequencyOverride] bit NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    ALTER TABLE [CUSTOMERS] ADD [FrequencyOverrideReason] nvarchar(300) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    ALTER TABLE [CUSTOMERS] ADD [LastBureauAtUtc] datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    ALTER TABLE [CUSTOMERS] ADD [LastBureauScore] int NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE TABLE [COTIZACIONES] (
        [Id] int NOT NULL IDENTITY,
        [CustomerId] int NOT NULL,
        [CustomerName] nvarchar(250) NOT NULL,
        [CustomerPhone] nvarchar(20) NULL,
        [WarehouseId] int NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [ValidUntil] datetime2 NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [Total] decimal(18,2) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] nvarchar(100) NOT NULL,
        [ConvertedOrderId] int NULL,
        [ConvertedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_COTIZACIONES] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_COTIZACIONES_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_COTIZACIONES_DELIVERYORDER_ConvertedOrderId] FOREIGN KEY ([ConvertedOrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_COTIZACIONES_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE TABLE [INSUMOSOFICINA] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Category] nvarchar(80) NOT NULL,
        [UnitOfMeasure] nvarchar(30) NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [MinimumQuantity] decimal(18,3) NOT NULL,
        [Location] nvarchar(150) NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_INSUMOSOFICINA] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE TABLE [SOLICITUDESLINEACREDITO] (
        [Id] int NOT NULL IDENTITY,
        [CustomerId] int NOT NULL,
        [Score] int NOT NULL,
        [Eligible] bit NOT NULL,
        [SuggestedLimit] decimal(18,2) NOT NULL,
        [SuggestedDays] int NOT NULL,
        [RequestedLimit] decimal(18,2) NOT NULL,
        [RequestedDays] int NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Reason] nvarchar(500) NULL,
        [RequestedByUserId] nvarchar(100) NOT NULL,
        [RequestedAtUtc] datetime2 NOT NULL,
        [ReviewedByUserId] nvarchar(100) NULL,
        [ReviewedAtUtc] datetime2 NULL,
        [ReviewNotes] nvarchar(500) NULL,
        CONSTRAINT [PK_SOLICITUDESLINEACREDITO] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SOLICITUDESLINEACREDITO_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE TABLE [PARTIDASCOTIZACION] (
        [Id] int NOT NULL IDENTITY,
        [QuoteId] int NOT NULL,
        [LineNumber] int NOT NULL,
        [MaterialId] int NOT NULL,
        [SourceKey] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [UnitOfMeasure] nvarchar(50) NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [UnitPrice] decimal(18,4) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [TaxRate] decimal(7,4) NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [Total] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_PARTIDASCOTIZACION] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PARTIDASCOTIZACION_COTIZACIONES_QuoteId] FOREIGN KEY ([QuoteId]) REFERENCES [COTIZACIONES] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_PARTIDASCOTIZACION_MATERIALS_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [MATERIALS] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE TABLE [MOVIMIENTOSINSUMOS] (
        [Id] int NOT NULL IDENTITY,
        [OfficeSupplyId] int NOT NULL,
        [Type] nvarchar(20) NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [Balance] decimal(18,3) NOT NULL,
        [Area] nvarchar(100) NULL,
        [Notes] nvarchar(300) NULL,
        [UserId] nvarchar(100) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_MOVIMIENTOSINSUMOS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MOVIMIENTOSINSUMOS_INSUMOSOFICINA_OfficeSupplyId] FOREIGN KEY ([OfficeSupplyId]) REFERENCES [INSUMOSOFICINA] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE INDEX [IX_COTIZACIONES_ConvertedOrderId] ON [COTIZACIONES] ([ConvertedOrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE INDEX [IX_COTIZACIONES_CustomerId] ON [COTIZACIONES] ([CustomerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE INDEX [IX_COTIZACIONES_Status_ValidUntil] ON [COTIZACIONES] ([Status], [ValidUntil]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE INDEX [IX_COTIZACIONES_WarehouseId] ON [COTIZACIONES] ([WarehouseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE UNIQUE INDEX [IX_INSUMOSOFICINA_Code] ON [INSUMOSOFICINA] ([Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE INDEX [IX_MOVIMIENTOSINSUMOS_OfficeSupplyId_CreatedAtUtc] ON [MOVIMIENTOSINSUMOS] ([OfficeSupplyId], [CreatedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE INDEX [IX_PARTIDASCOTIZACION_MaterialId] ON [PARTIDASCOTIZACION] ([MaterialId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE INDEX [IX_PARTIDASCOTIZACION_QuoteId] ON [PARTIDASCOTIZACION] ([QuoteId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE INDEX [IX_SOLICITUDESLINEACREDITO_CustomerId] ON [SOLICITUDESLINEACREDITO] ([CustomerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    CREATE INDEX [IX_SOLICITUDESLINEACREDITO_Status_RequestedAtUtc] ON [SOLICITUDESLINEACREDITO] ([Status], [RequestedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261117192609_AddQuotesCustomerCreditAndOfficeSupplies', N'10.0.12');
END;

COMMIT;
GO

