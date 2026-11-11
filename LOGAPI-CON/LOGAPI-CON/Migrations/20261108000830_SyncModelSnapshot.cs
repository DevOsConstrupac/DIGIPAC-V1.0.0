using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LOGAPI_CON.Migrations
{
    /// <summary>
    /// Línea base del esquema: vuelve a sincronizar el snapshot de EF con el modelo.
    /// <para>
    /// Hasta aquí parte del esquema se creaba fuera de EF (InventorySchemaBootstrap: MATERIALS,
    /// WAREHOUSESTOCKS, INVENTORYMOVEMENTS) o con SQL manual sin actualizar el snapshot
    /// (AddWorkflowReturnAndNotifications, AddInventoryFulfillment), por eso
    /// <c>dotnet ef migrations add</c> generaba operaciones que ya existían en la base.
    /// </para>
    /// <para>
    /// El snapshot (Designer) es el que generó EF. Este Up() es idempotente y sirve igual para una
    /// base nueva y para una existente: crea las tablas de inventario solo si faltan, normaliza los
    /// nombres de índices y llaves a la convención de EF y crea los que falten. Las columnas que EF
    /// detectaba como "nuevas" ya las crean las dos migraciones anteriores, que siempre corren antes.
    /// No borra datos ni columnas.
    /// </para>
    /// </summary>
    public partial class SyncModelSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            CreateInventoryTablesIfMissing(migrationBuilder);

            // ---------- Nombres heredados de InventorySchemaBootstrap / SQL manual → convención EF ----------
            RenameForeignKey(migrationBuilder, "FK_WAREHOUSESTOCKS_WAREHOUSE", "FK_WAREHOUSESTOCKS_WAREHOUSES_WarehouseId");
            RenameForeignKey(migrationBuilder, "FK_WAREHOUSESTOCKS_MATERIAL", "FK_WAREHOUSESTOCKS_MATERIALS_MaterialId");
            RenameForeignKey(migrationBuilder, "FK_INVENTORYMOVEMENTS_WAREHOUSE", "FK_INVENTORYMOVEMENTS_WAREHOUSES_WarehouseId");
            RenameForeignKey(migrationBuilder, "FK_INVENTORYMOVEMENTS_MATERIAL", "FK_INVENTORYMOVEMENTS_MATERIALS_MaterialId");
            RenameForeignKey(migrationBuilder, "FK_WORKFLOWNOTIFICATIONS_AUTHUSERS", "FK_WORKFLOWNOTIFICATIONS_AUTHUSERS_RecipientUserId");

            RenameIndex(migrationBuilder, "MATERIALS", "UX_MATERIALS_SourceKey", "IX_MATERIALS_SourceKey");
            RenameIndex(migrationBuilder, "WAREHOUSESTOCKS", "UX_WAREHOUSESTOCKS_Warehouse_Material", "IX_WAREHOUSESTOCKS_WarehouseId_MaterialId");
            RenameIndex(migrationBuilder, "INVENTORYMOVEMENTS", "IX_INVENTORYMOVEMENTS_Lookup", "IX_INVENTORYMOVEMENTS_WarehouseId_MaterialId_CreatedAtUtc");
            RenameIndex(migrationBuilder, "INVENTORYMOVEMENTS", "IX_INVENTORYMOVEMENTS_Reference", "IX_INVENTORYMOVEMENTS_ReferenceType_ReferenceId");
            RenameIndex(migrationBuilder, "WORKFLOWNOTIFICATIONS", "IX_WORKFLOWNOTIFICATIONS_Recipient", "IX_WORKFLOWNOTIFICATIONS_RecipientUserId_IsRead_CreatedAtUtc");
            RenameIndex(migrationBuilder, "WORKFLOWNOTIFICATIONS", "IX_WORKFLOWNOTIFICATIONS_Entity", "IX_WORKFLOWNOTIFICATIONS_EntityType_EntityId_IsCompleted");

            // ---------- Índices que espera el modelo ----------
            EnsureIndex(migrationBuilder, "WarehouseTransfers", "IX_WarehouseTransfers_DeliveryOrderId", "DeliveryOrderId");
            EnsureIndex(migrationBuilder, "WarehouseTransfers", "IX_WarehouseTransfers_Status", "Status");
            EnsureIndex(migrationBuilder, "WarehouseTransferLines", "IX_WarehouseTransferLines_MaterialId", "MaterialId");
            EnsureIndex(migrationBuilder, "PURCHASEORDERS", "IX_PURCHASEORDERS_DeliveryOrderId", "DeliveryOrderId");
            EnsureIndex(migrationBuilder, "PURCHASEORDERS", "IX_PURCHASEORDERS_Status", "Status");
            EnsureIndex(migrationBuilder, "PURCHASEORDERLINES", "IX_PURCHASEORDERLINES_MaterialId", "MaterialId");
            EnsureIndex(migrationBuilder, "LOADS", "IX_LOADS_ActualReturnWarehouseId", "ActualReturnWarehouseId");
            EnsureIndex(migrationBuilder, "LOADS", "IX_LOADS_DriverUserId", "DriverUserId");
            EnsureIndex(migrationBuilder, "LOADS", "IX_LOADS_OriginWarehouseId", "OriginWarehouseId");
            EnsureIndex(migrationBuilder, "LOADS", "IX_LOADS_ReturnWarehouseId", "ReturnWarehouseId");
            EnsureIndex(migrationBuilder, "LOADS", "IX_LOADS_Status", "Status");
            EnsureIndex(migrationBuilder, "DELIVERYORDER", "IX_DELIVERYORDER_Status_StageEnteredAtUtc", "Status", "StageEnteredAtUtc");
            EnsureIndex(migrationBuilder, "INVENTORYMOVEMENTS", "IX_INVENTORYMOVEMENTS_MaterialId", "MaterialId");
            EnsureIndex(migrationBuilder, "INVENTORYMOVEMENTS", "IX_INVENTORYMOVEMENTS_ReferenceType_ReferenceId", "ReferenceType", "ReferenceId");
            EnsureIndex(migrationBuilder, "INVENTORYMOVEMENTS", "IX_INVENTORYMOVEMENTS_WarehouseId_MaterialId_CreatedAtUtc", "WarehouseId", "MaterialId", "CreatedAtUtc");
            EnsureIndex(migrationBuilder, "MATERIALS", "IX_MATERIALS_Group_IsActive", "Group", "IsActive");
            EnsureIndex(migrationBuilder, "MATERIALS", "IX_MATERIALS_PartNumber", "PartNumber");
            EnsureIndex(migrationBuilder, "MATERIALS", "IX_MATERIALS_SourceKey", unique: true, "SourceKey");
            EnsureIndex(migrationBuilder, "WAREHOUSESTOCKS", "IX_WAREHOUSESTOCKS_MaterialId", "MaterialId");
            EnsureIndex(migrationBuilder, "WAREHOUSESTOCKS", "IX_WAREHOUSESTOCKS_WarehouseId_MaterialId", unique: true, "WarehouseId", "MaterialId");
            EnsureIndex(migrationBuilder, "WORKFLOWNOTIFICATIONS", "IX_WORKFLOWNOTIFICATIONS_EntityType_EntityId_IsCompleted", "EntityType", "EntityId", "IsCompleted");
            EnsureIndex(migrationBuilder, "WORKFLOWNOTIFICATIONS", "IX_WORKFLOWNOTIFICATIONS_RecipientUserId_IsRead_CreatedAtUtc", "RecipientUserId", "IsRead", "CreatedAtUtc");

            // ---------- Llaves foráneas que espera el modelo ----------
            EnsureForeignKey(migrationBuilder, "LOADS", "FK_LOADS_WAREHOUSES_ActualReturnWarehouseId", "ActualReturnWarehouseId", "WAREHOUSES");
            EnsureForeignKey(migrationBuilder, "LOADS", "FK_LOADS_WAREHOUSES_OriginWarehouseId", "OriginWarehouseId", "WAREHOUSES");
            EnsureForeignKey(migrationBuilder, "LOADS", "FK_LOADS_WAREHOUSES_ReturnWarehouseId", "ReturnWarehouseId", "WAREHOUSES");
            EnsureForeignKey(migrationBuilder, "PURCHASEORDERLINES", "FK_PURCHASEORDERLINES_MATERIALS_MaterialId", "MaterialId", "MATERIALS");
            EnsureForeignKey(migrationBuilder, "PURCHASEORDERS", "FK_PURCHASEORDERS_DELIVERYORDER_DeliveryOrderId", "DeliveryOrderId", "DELIVERYORDER");
            EnsureForeignKey(migrationBuilder, "WarehouseTransferLines", "FK_WarehouseTransferLines_MATERIALS_MaterialId", "MaterialId", "MATERIALS");
            EnsureForeignKey(migrationBuilder, "WarehouseTransfers", "FK_WarehouseTransfers_DELIVERYORDER_DeliveryOrderId", "DeliveryOrderId", "DELIVERYORDER");
            EnsureForeignKey(migrationBuilder, "WAREHOUSESTOCKS", "FK_WAREHOUSESTOCKS_WAREHOUSES_WarehouseId", "WarehouseId", "WAREHOUSES");
            EnsureForeignKey(migrationBuilder, "WAREHOUSESTOCKS", "FK_WAREHOUSESTOCKS_MATERIALS_MaterialId", "MaterialId", "MATERIALS");
            EnsureForeignKey(migrationBuilder, "INVENTORYMOVEMENTS", "FK_INVENTORYMOVEMENTS_WAREHOUSES_WarehouseId", "WarehouseId", "WAREHOUSES");
            EnsureForeignKey(migrationBuilder, "INVENTORYMOVEMENTS", "FK_INVENTORYMOVEMENTS_MATERIALS_MaterialId", "MaterialId", "MATERIALS");
            EnsureForeignKey(migrationBuilder, "WORKFLOWNOTIFICATIONS", "FK_WORKFLOWNOTIFICATIONS_AUTHUSERS_RecipientUserId", "RecipientUserId", "AUTHUSERS", cascade: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Línea base: no se revierte. Deshacerla borraría las tablas de inventario con sus datos;
            // los objetos que crea o renombra son compatibles con las migraciones anteriores.
        }

        /// <summary>
        /// Tablas de inventario (antes creadas por InventorySchemaBootstrap). Se conservan los mismos
        /// defaults para que el script de carga inicial de materiales siga funcionando.
        /// </summary>
        private static void CreateInventoryTablesIfMissing(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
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
                """);

            migrationBuilder.Sql("""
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
                """);

            migrationBuilder.Sql("""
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
                """);
        }

        private static void RenameForeignKey(MigrationBuilder migrationBuilder, string oldName, string newName) =>
            migrationBuilder.Sql($"""
                IF OBJECT_ID(N'dbo.{oldName}', N'F') IS NOT NULL AND OBJECT_ID(N'dbo.{newName}', N'F') IS NULL
                    EXEC sp_rename N'dbo.{oldName}', N'{newName}', N'OBJECT';
                """);

        private static void RenameIndex(MigrationBuilder migrationBuilder, string table, string oldName, string newName) =>
            migrationBuilder.Sql($"""
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'{oldName}' AND object_id = OBJECT_ID(N'dbo.{table}'))
                   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'{newName}' AND object_id = OBJECT_ID(N'dbo.{table}'))
                    EXEC sp_rename N'dbo.{table}.{oldName}', N'{newName}', N'INDEX';
                """);

        private static void EnsureIndex(MigrationBuilder migrationBuilder, string table, string name, params string[] columns) =>
            EnsureIndex(migrationBuilder, table, name, unique: false, columns);

        private static void EnsureIndex(MigrationBuilder migrationBuilder, string table, string name, bool unique, params string[] columns) =>
            migrationBuilder.Sql($"""
                IF OBJECT_ID(N'dbo.{table}', N'U') IS NOT NULL
                   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'{name}' AND object_id = OBJECT_ID(N'dbo.{table}'))
                    CREATE {(unique ? "UNIQUE " : string.Empty)}INDEX [{name}] ON dbo.[{table}] ({string.Join(", ", columns.Select(column => $"[{column}]"))});
                """);

        private static void EnsureForeignKey(
            MigrationBuilder migrationBuilder,
            string table,
            string name,
            string column,
            string principalTable,
            bool cascade = false) =>
            migrationBuilder.Sql($"""
                IF OBJECT_ID(N'dbo.{name}', N'F') IS NULL
                    ALTER TABLE dbo.[{table}] ADD CONSTRAINT [{name}]
                        FOREIGN KEY ([{column}]) REFERENCES dbo.[{principalTable}] ([Id]){(cascade ? " ON DELETE CASCADE" : string.Empty)};
                """);
    }
}
