using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddTransfersInTransitSuppliesAndFindings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                table: "WarehouseTransfers",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAtUtc",
                table: "WarehouseTransfers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelledByUserId",
                table: "WarehouseTransfers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasDiscrepancies",
                table: "WarehouseTransfers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "WarehouseTransfers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Inventory");

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "WarehouseTransfers",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ShippedAtUtc",
                table: "WarehouseTransfers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ShippedByUserId",
                table: "WarehouseTransfers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DiscrepancyNotes",
                table: "WarehouseTransferLines",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OfficeSupplyId",
                table: "WarehouseTransferLines",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ReceivedQuantity",
                table: "WarehouseTransferLines",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ShippedQuantity",
                table: "WarehouseTransferLines",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitCost",
                table: "WarehouseTransferLines",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "QuantityInTransit",
                table: "WAREHOUSESTOCKS",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "WarehouseId",
                table: "MOVIMIENTOSINSUMOS",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WarehouseTransferId",
                table: "MOVIMIENTOSINSUMOS",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EXISTENCIASINSUMOS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OfficeSupplyId = table.Column<int>(type: "int", nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    QuantityInTransit = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    MinimumQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EXISTENCIASINSUMOS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EXISTENCIASINSUMOS_INSUMOSOFICINA_OfficeSupplyId",
                        column: x => x.OfficeSupplyId,
                        principalTable: "INSUMOSOFICINA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EXISTENCIASINSUMOS_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HALLAZGOS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    Scope = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SourceId = table.Column<int>(type: "int", nullable: true),
                    SourceFolio = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MaterialId = table.Column<int>(type: "int", nullable: true),
                    OfficeSupplyId = table.Column<int>(type: "int", nullable: true),
                    ExpectedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    ActualQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    Difference = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    Severity = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AssignedUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResolvedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ResolvedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResolutionNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    FolioPrefix = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HALLAZGOS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HALLAZGOS_INSUMOSOFICINA_OfficeSupplyId",
                        column: x => x.OfficeSupplyId,
                        principalTable: "INSUMOSOFICINA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HALLAZGOS_MATERIALS_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "MATERIALS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HALLAZGOS_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTransfers_DestinationWarehouseId_Status",
                table: "WarehouseTransfers",
                columns: new[] { "DestinationWarehouseId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTransfers_SourceWarehouseId_Status",
                table: "WarehouseTransfers",
                columns: new[] { "SourceWarehouseId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTransferLines_OfficeSupplyId",
                table: "WarehouseTransferLines",
                column: "OfficeSupplyId");

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMIENTOSINSUMOS_WarehouseId_CreatedAtUtc",
                table: "MOVIMIENTOSINSUMOS",
                columns: new[] { "WarehouseId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMIENTOSINSUMOS_WarehouseTransferId",
                table: "MOVIMIENTOSINSUMOS",
                column: "WarehouseTransferId");

            migrationBuilder.CreateIndex(
                name: "IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId",
                table: "EXISTENCIASINSUMOS",
                columns: new[] { "OfficeSupplyId", "WarehouseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EXISTENCIASINSUMOS_WarehouseId",
                table: "EXISTENCIASINSUMOS",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_HALLAZGOS_MaterialId",
                table: "HALLAZGOS",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_HALLAZGOS_OfficeSupplyId",
                table: "HALLAZGOS",
                column: "OfficeSupplyId");

            migrationBuilder.CreateIndex(
                name: "IX_HALLAZGOS_Source_SourceId",
                table: "HALLAZGOS",
                columns: new[] { "Source", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_HALLAZGOS_WarehouseId_Status",
                table: "HALLAZGOS",
                columns: new[] { "WarehouseId", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_MOVIMIENTOSINSUMOS_WAREHOUSES_WarehouseId",
                table: "MOVIMIENTOSINSUMOS",
                column: "WarehouseId",
                principalTable: "WAREHOUSES",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WarehouseTransferLines_INSUMOSOFICINA_OfficeSupplyId",
                table: "WarehouseTransferLines",
                column: "OfficeSupplyId",
                principalTable: "INSUMOSOFICINA",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql(BackfillOfficeSupplyStocks);
        }

        /// <summary>
        /// Insumos existentes (antes globales) → existencia del almacén de oficinas: clave OF-CE (Construpac Oficinas) o, si no
        /// existe, la primera sucursal activa. Sus movimientos históricos quedan ligados a ese almacén. El total del insumo
        /// (INSUMOSOFICINA.Quantity) no cambia.
        /// </summary>
        internal const string BackfillOfficeSupplyStocks = """
            DECLARE @Target int = (SELECT TOP (1) [Id] FROM [WAREHOUSES] WHERE [Code] = N'OF-CE');
            IF @Target IS NULL SET @Target = (SELECT TOP (1) [Id] FROM [WAREHOUSES] WHERE [IsActive] = 1 AND [Type] = N'Branch' ORDER BY [Id]);
            IF @Target IS NULL SET @Target = (SELECT TOP (1) [Id] FROM [WAREHOUSES] WHERE [IsActive] = 1 ORDER BY [Id]);

            IF @Target IS NOT NULL
            BEGIN
                INSERT INTO [EXISTENCIASINSUMOS] ([OfficeSupplyId], [WarehouseId], [Quantity], [QuantityInTransit], [MinimumQuantity], [Location], [UpdatedAtUtc])
                SELECT s.[Id], @Target, s.[Quantity], 0, s.[MinimumQuantity], s.[Location], SYSUTCDATETIME()
                FROM [INSUMOSOFICINA] s
                WHERE NOT EXISTS (SELECT 1 FROM [EXISTENCIASINSUMOS] e WHERE e.[OfficeSupplyId] = s.[Id]);

                UPDATE [MOVIMIENTOSINSUMOS] SET [WarehouseId] = @Target WHERE [WarehouseId] IS NULL;
            END;
            """;

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MOVIMIENTOSINSUMOS_WAREHOUSES_WarehouseId",
                table: "MOVIMIENTOSINSUMOS");

            migrationBuilder.DropForeignKey(
                name: "FK_WarehouseTransferLines_INSUMOSOFICINA_OfficeSupplyId",
                table: "WarehouseTransferLines");

            migrationBuilder.DropTable(
                name: "EXISTENCIASINSUMOS");

            migrationBuilder.DropTable(
                name: "HALLAZGOS");

            migrationBuilder.DropIndex(
                name: "IX_WarehouseTransfers_DestinationWarehouseId_Status",
                table: "WarehouseTransfers");

            migrationBuilder.DropIndex(
                name: "IX_WarehouseTransfers_SourceWarehouseId_Status",
                table: "WarehouseTransfers");

            migrationBuilder.DropIndex(
                name: "IX_WarehouseTransferLines_OfficeSupplyId",
                table: "WarehouseTransferLines");

            migrationBuilder.DropIndex(
                name: "IX_MOVIMIENTOSINSUMOS_WarehouseId_CreatedAtUtc",
                table: "MOVIMIENTOSINSUMOS");

            migrationBuilder.DropIndex(
                name: "IX_MOVIMIENTOSINSUMOS_WarehouseTransferId",
                table: "MOVIMIENTOSINSUMOS");

            migrationBuilder.DropColumn(
                name: "CancellationReason",
                table: "WarehouseTransfers");

            migrationBuilder.DropColumn(
                name: "CancelledAtUtc",
                table: "WarehouseTransfers");

            migrationBuilder.DropColumn(
                name: "CancelledByUserId",
                table: "WarehouseTransfers");

            migrationBuilder.DropColumn(
                name: "HasDiscrepancies",
                table: "WarehouseTransfers");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "WarehouseTransfers");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "WarehouseTransfers");

            migrationBuilder.DropColumn(
                name: "ShippedAtUtc",
                table: "WarehouseTransfers");

            migrationBuilder.DropColumn(
                name: "ShippedByUserId",
                table: "WarehouseTransfers");

            migrationBuilder.DropColumn(
                name: "DiscrepancyNotes",
                table: "WarehouseTransferLines");

            migrationBuilder.DropColumn(
                name: "OfficeSupplyId",
                table: "WarehouseTransferLines");

            migrationBuilder.DropColumn(
                name: "ReceivedQuantity",
                table: "WarehouseTransferLines");

            migrationBuilder.DropColumn(
                name: "ShippedQuantity",
                table: "WarehouseTransferLines");

            migrationBuilder.DropColumn(
                name: "UnitCost",
                table: "WarehouseTransferLines");

            migrationBuilder.DropColumn(
                name: "QuantityInTransit",
                table: "WAREHOUSESTOCKS");

            migrationBuilder.DropColumn(
                name: "WarehouseId",
                table: "MOVIMIENTOSINSUMOS");

            migrationBuilder.DropColumn(
                name: "WarehouseTransferId",
                table: "MOVIMIENTOSINSUMOS");
        }
    }
}
