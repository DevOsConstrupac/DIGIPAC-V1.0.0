using LOGAPI_CON.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LOGAPI_CON.Migrations
{
    /// <summary>
    /// Cierre del ciclo de inventario: vincula compras y traspasos con el pedido de venta que los
    /// originó y con el material del catálogo, y habilita recepciones parciales de compra.
    /// SQL idempotente (mismo criterio que AddWorkflowReturnAndNotifications): las tablas de
    /// inventario se crean fuera de EF, por eso las llaves hacia MATERIALS las agrega
    /// InventorySchemaBootstrap, que corre después de las migraciones.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261107180000_AddInventoryFulfillment")]
    public partial class AddInventoryFulfillment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---------- Columnas nuevas ----------
            migrationBuilder.Sql("""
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
                """);

            // La cantidad de traspaso se creó como decimal(18,2); el modelo y el kardex usan 3 decimales.
            migrationBuilder.Sql("""
                ALTER TABLE dbo.WarehouseTransferLines ALTER COLUMN Quantity decimal(18,3) NOT NULL;
                """);

            // ---------- Índices y llaves hacia el pedido ----------
            migrationBuilder.Sql("""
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
                """);

            // ---------- Datos existentes ----------
            // Ventas genera los folios "TR-{pedido:000000}" y "REQ-{pedido:000000}": se vincula el pedido.
            // Las compras ya recibidas se marcan como recibidas por completo.
            migrationBuilder.Sql("""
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
                """);

            // Material por número de parte cuando es inequívoco. SQL dinámico: en una base nueva
            // MATERIALS todavía no existe en este punto.
            migrationBuilder.Sql("""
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
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'FK_PURCHASEORDERLINES_MATERIALS_MaterialId', N'F') IS NOT NULL ALTER TABLE dbo.PURCHASEORDERLINES DROP CONSTRAINT FK_PURCHASEORDERLINES_MATERIALS_MaterialId;
                IF OBJECT_ID(N'FK_WarehouseTransferLines_MATERIALS_MaterialId', N'F') IS NOT NULL ALTER TABLE dbo.WarehouseTransferLines DROP CONSTRAINT FK_WarehouseTransferLines_MATERIALS_MaterialId;
                IF OBJECT_ID(N'FK_PURCHASEORDERS_DELIVERYORDER_DeliveryOrderId', N'F') IS NOT NULL ALTER TABLE dbo.PURCHASEORDERS DROP CONSTRAINT FK_PURCHASEORDERS_DELIVERYORDER_DeliveryOrderId;
                IF OBJECT_ID(N'FK_WarehouseTransfers_DELIVERYORDER_DeliveryOrderId', N'F') IS NOT NULL ALTER TABLE dbo.WarehouseTransfers DROP CONSTRAINT FK_WarehouseTransfers_DELIVERYORDER_DeliveryOrderId;

                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PURCHASEORDERS_DeliveryOrderId') DROP INDEX IX_PURCHASEORDERS_DeliveryOrderId ON dbo.PURCHASEORDERS;
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PURCHASEORDERS_Status') DROP INDEX IX_PURCHASEORDERS_Status ON dbo.PURCHASEORDERS;
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PURCHASEORDERLINES_MaterialId') DROP INDEX IX_PURCHASEORDERLINES_MaterialId ON dbo.PURCHASEORDERLINES;
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WarehouseTransfers_DeliveryOrderId') DROP INDEX IX_WarehouseTransfers_DeliveryOrderId ON dbo.WarehouseTransfers;
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WarehouseTransfers_Status') DROP INDEX IX_WarehouseTransfers_Status ON dbo.WarehouseTransfers;
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WarehouseTransferLines_MaterialId') DROP INDEX IX_WarehouseTransferLines_MaterialId ON dbo.WarehouseTransferLines;
                """);

            migrationBuilder.Sql("""
                IF COL_LENGTH('dbo.PURCHASEORDERS', 'DeliveryOrderId') IS NOT NULL ALTER TABLE dbo.PURCHASEORDERS DROP COLUMN DeliveryOrderId;
                IF COL_LENGTH('dbo.PURCHASEORDERLINES', 'MaterialId') IS NOT NULL ALTER TABLE dbo.PURCHASEORDERLINES DROP COLUMN MaterialId;
                IF OBJECT_ID(N'DF_PURCHASEORDERLINES_ReceivedQuantity', N'D') IS NOT NULL ALTER TABLE dbo.PURCHASEORDERLINES DROP CONSTRAINT DF_PURCHASEORDERLINES_ReceivedQuantity;
                IF COL_LENGTH('dbo.PURCHASEORDERLINES', 'ReceivedQuantity') IS NOT NULL ALTER TABLE dbo.PURCHASEORDERLINES DROP COLUMN ReceivedQuantity;
                IF COL_LENGTH('dbo.WarehouseTransfers', 'DeliveryOrderId') IS NOT NULL ALTER TABLE dbo.WarehouseTransfers DROP COLUMN DeliveryOrderId;
                IF COL_LENGTH('dbo.WarehouseTransfers', 'ApprovedByUserId') IS NOT NULL ALTER TABLE dbo.WarehouseTransfers DROP COLUMN ApprovedByUserId;
                IF COL_LENGTH('dbo.WarehouseTransfers', 'ApprovedAtUtc') IS NOT NULL ALTER TABLE dbo.WarehouseTransfers DROP COLUMN ApprovedAtUtc;
                IF COL_LENGTH('dbo.WarehouseTransferLines', 'MaterialId') IS NOT NULL ALTER TABLE dbo.WarehouseTransferLines DROP COLUMN MaterialId;
                """);
        }
    }
}
