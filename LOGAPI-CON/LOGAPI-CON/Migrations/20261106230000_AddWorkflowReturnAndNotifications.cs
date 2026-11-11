using LOGAPI_CON.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LOGAPI_CON.Migrations
{
    /// <summary>
    /// Flujo por departamento, retorno obligatorio de unidades y notificaciones.
    /// Escrita con SQL idempotente (IF ... IS NULL) porque las tablas de inventario se crearon
    /// fuera de EF; así puede aplicarse sin riesgo sobre cualquier base existente.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261106230000_AddWorkflowReturnAndNotifications")]
    public partial class AddWorkflowReturnAndNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---------- WAREHOUSES: tipo (almacén/sucursal) y coordenadas ----------
            migrationBuilder.Sql("""
                IF COL_LENGTH('dbo.WAREHOUSES', 'Type') IS NULL
                    ALTER TABLE dbo.WAREHOUSES ADD [Type] nvarchar(20) NOT NULL
                        CONSTRAINT DF_WAREHOUSES_Type DEFAULT N'Warehouse';
                IF COL_LENGTH('dbo.WAREHOUSES', 'Latitude') IS NULL
                    ALTER TABLE dbo.WAREHOUSES ADD Latitude decimal(9,6) NULL;
                IF COL_LENGTH('dbo.WAREHOUSES', 'Longitude') IS NULL
                    ALTER TABLE dbo.WAREHOUSES ADD Longitude decimal(9,6) NULL;
                """);

            // ---------- LOADS: origen/retorno obligatorio, chofer, tiempos ----------
            migrationBuilder.Sql("""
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
                """);

            // Las coordenadas de retorno se crearon como decimal(18,2): perdían precisión (~1 km).
            migrationBuilder.Sql("""
                ALTER TABLE dbo.LOADS ALTER COLUMN ReturnLatitude decimal(9,6) NULL;
                ALTER TABLE dbo.LOADS ALTER COLUMN ReturnLongitude decimal(9,6) NULL;
                """);

            migrationBuilder.Sql("""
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
                """);

            // ---------- DELIVERYORDER: responsable de la tarea, antigüedad y concurrencia ----------
            migrationBuilder.Sql("""
                IF COL_LENGTH('dbo.DELIVERYORDER', 'AssignedToUserId') IS NULL
                    ALTER TABLE dbo.DELIVERYORDER ADD AssignedToUserId nvarchar(50) NULL;
                IF COL_LENGTH('dbo.DELIVERYORDER', 'AssignedAtUtc') IS NULL
                    ALTER TABLE dbo.DELIVERYORDER ADD AssignedAtUtc datetime2 NULL;
                IF COL_LENGTH('dbo.DELIVERYORDER', 'StageEnteredAtUtc') IS NULL
                    ALTER TABLE dbo.DELIVERYORDER ADD StageEnteredAtUtc datetime2 NULL;
                IF COL_LENGTH('dbo.DELIVERYORDER', 'RowVersion') IS NULL
                    ALTER TABLE dbo.DELIVERYORDER ADD RowVersion rowversion NOT NULL;
                """);

            migrationBuilder.Sql("""
                UPDATE o SET StageEnteredAtUtc = COALESCE(
                    (SELECT MAX(h.ChangedAt) FROM dbo.ORDERSTATUSHISTORIES h
                      WHERE h.OrderId = o.Id AND h.NewStatus = o.Status),
                    o.CreatedAt)
                FROM dbo.DELIVERYORDER o
                WHERE o.StageEnteredAtUtc IS NULL;

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DELIVERYORDER_Status_StageEnteredAtUtc' AND object_id = OBJECT_ID(N'dbo.DELIVERYORDER'))
                    CREATE INDEX IX_DELIVERYORDER_Status_StageEnteredAtUtc ON dbo.DELIVERYORDER(Status, StageEnteredAtUtc);
                """);

            // ---------- Kardex: búsqueda por referencia (liberación de reservas) ----------
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'dbo.INVENTORYMOVEMENTS', N'U') IS NOT NULL
                   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_Reference' AND object_id = OBJECT_ID(N'dbo.INVENTORYMOVEMENTS'))
                    CREATE INDEX IX_INVENTORYMOVEMENTS_Reference ON dbo.INVENTORYMOVEMENTS(ReferenceType, ReferenceId);
                """);

            // ---------- Notificaciones ----------
            migrationBuilder.Sql("""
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
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'dbo.WORKFLOWNOTIFICATIONS', N'U') IS NOT NULL DROP TABLE dbo.WORKFLOWNOTIFICATIONS;
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_INVENTORYMOVEMENTS_Reference') DROP INDEX IX_INVENTORYMOVEMENTS_Reference ON dbo.INVENTORYMOVEMENTS;
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DELIVERYORDER_Status_StageEnteredAtUtc') DROP INDEX IX_DELIVERYORDER_Status_StageEnteredAtUtc ON dbo.DELIVERYORDER;
                IF COL_LENGTH('dbo.DELIVERYORDER', 'RowVersion') IS NOT NULL ALTER TABLE dbo.DELIVERYORDER DROP COLUMN RowVersion;
                IF COL_LENGTH('dbo.DELIVERYORDER', 'StageEnteredAtUtc') IS NOT NULL ALTER TABLE dbo.DELIVERYORDER DROP COLUMN StageEnteredAtUtc;
                IF COL_LENGTH('dbo.DELIVERYORDER', 'AssignedAtUtc') IS NOT NULL ALTER TABLE dbo.DELIVERYORDER DROP COLUMN AssignedAtUtc;
                IF COL_LENGTH('dbo.DELIVERYORDER', 'AssignedToUserId') IS NOT NULL ALTER TABLE dbo.DELIVERYORDER DROP COLUMN AssignedToUserId;
                IF OBJECT_ID(N'FK_LOADS_WAREHOUSES_ReturnWarehouseId', N'F') IS NOT NULL ALTER TABLE dbo.LOADS DROP CONSTRAINT FK_LOADS_WAREHOUSES_ReturnWarehouseId;
                IF OBJECT_ID(N'FK_LOADS_WAREHOUSES_OriginWarehouseId', N'F') IS NOT NULL ALTER TABLE dbo.LOADS DROP CONSTRAINT FK_LOADS_WAREHOUSES_OriginWarehouseId;
                IF OBJECT_ID(N'FK_LOADS_WAREHOUSES_ActualReturnWarehouseId', N'F') IS NOT NULL ALTER TABLE dbo.LOADS DROP CONSTRAINT FK_LOADS_WAREHOUSES_ActualReturnWarehouseId;
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_Status') DROP INDEX IX_LOADS_Status ON dbo.LOADS;
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_DriverUserId') DROP INDEX IX_LOADS_DriverUserId ON dbo.LOADS;
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LOADS_ReturnWarehouseId') DROP INDEX IX_LOADS_ReturnWarehouseId ON dbo.LOADS;
                ALTER TABLE dbo.LOADS DROP COLUMN OriginWarehouseId, ReturnWarehouseId, ActualReturnWarehouseId, DriverUserId, DispatchedAtUtc, CompletedAtUtc;
                IF OBJECT_ID(N'DF_WAREHOUSES_Type', N'D') IS NOT NULL ALTER TABLE dbo.WAREHOUSES DROP CONSTRAINT DF_WAREHOUSES_Type;
                ALTER TABLE dbo.WAREHOUSES DROP COLUMN [Type], Latitude, Longitude;
                """);
        }
    }
}
