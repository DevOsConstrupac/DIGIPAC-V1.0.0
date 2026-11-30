using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddSuppliersReceiptsAndCosts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "SUPPLIERS",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BankAccount",
                table: "SUPPLIERS",
                type: "nvarchar(34)",
                maxLength: 34,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BankName",
                table: "SUPPLIERS",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "SUPPLIERS",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "SUPPLIERS",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: false,
                defaultValue: "MX");

            migrationBuilder.AddColumn<int>(
                name: "CreditDays",
                table: "SUPPLIERS",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "CreditLimit",
                table: "SUPPLIERS",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "DeactivationReason",
                table: "SUPPLIERS",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DefaultCurrency",
                table: "SUPPLIERS",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "MXN");

            migrationBuilder.AddColumn<string>(
                name: "FiscalRegime",
                table: "SUPPLIERS",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsForeign",
                table: "SUPPLIERS",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "SUPPLIERS",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                table: "SUPPLIERS",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TradeName",
                table: "SUPPLIERS",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAtUtc",
                table: "SUPPLIERS",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedByUserId",
                table: "SUPPLIERS",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "PURCHASEORDERS",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "MXN");

            migrationBuilder.AddColumn<decimal>(
                name: "ExchangeRate",
                table: "PURCHASEORDERS",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.CreateTable(
                name: "RECEPCIONESCOMPRA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PurchaseOrderId = table.Column<int>(type: "int", nullable: false),
                    SupplierId = table.Column<int>(type: "int", nullable: true),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    FolioPrefix = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    SupplierDocument = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ExchangeRateSource = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SubtotalMxn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostVarianceReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReceivedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RECEPCIONESCOMPRA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RECEPCIONESCOMPRA_PURCHASEORDERS_PurchaseOrderId",
                        column: x => x.PurchaseOrderId,
                        principalTable: "PURCHASEORDERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RECEPCIONESCOMPRA_SUPPLIERS_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "SUPPLIERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RECEPCIONESCOMPRA_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PARTIDASRECEPCION",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PurchaseReceiptId = table.Column<int>(type: "int", nullable: false),
                    PurchaseOrderLineId = table.Column<int>(type: "int", nullable: false),
                    LineNumber = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: true),
                    PartNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DeliveredQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    AcceptedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    RejectedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    RejectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OrderedUnitCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitCostMxn = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalCostMxn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostVariancePercent = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    PreviousAverageCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    NewAverageCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    IsInventoryTracked = table.Column<bool>(type: "bit", nullable: false),
                    InventoryMovementId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PARTIDASRECEPCION", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PARTIDASRECEPCION_INVENTORYMOVEMENTS_InventoryMovementId",
                        column: x => x.InventoryMovementId,
                        principalTable: "INVENTORYMOVEMENTS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PARTIDASRECEPCION_MATERIALS_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "MATERIALS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PARTIDASRECEPCION_PURCHASEORDERLINES_PurchaseOrderLineId",
                        column: x => x.PurchaseOrderLineId,
                        principalTable: "PURCHASEORDERLINES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PARTIDASRECEPCION_RECEPCIONESCOMPRA_PurchaseReceiptId",
                        column: x => x.PurchaseReceiptId,
                        principalTable: "RECEPCIONESCOMPRA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASRECEPCION_InventoryMovementId",
                table: "PARTIDASRECEPCION",
                column: "InventoryMovementId");

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASRECEPCION_MaterialId_PurchaseReceiptId",
                table: "PARTIDASRECEPCION",
                columns: new[] { "MaterialId", "PurchaseReceiptId" });

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASRECEPCION_PurchaseOrderLineId",
                table: "PARTIDASRECEPCION",
                column: "PurchaseOrderLineId");

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASRECEPCION_PurchaseReceiptId",
                table: "PARTIDASRECEPCION",
                column: "PurchaseReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_RECEPCIONESCOMPRA_PurchaseOrderId",
                table: "RECEPCIONESCOMPRA",
                column: "PurchaseOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_RECEPCIONESCOMPRA_SupplierId_ReceivedAtUtc",
                table: "RECEPCIONESCOMPRA",
                columns: new[] { "SupplierId", "ReceivedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_RECEPCIONESCOMPRA_WarehouseId_ReceivedAtUtc",
                table: "RECEPCIONESCOMPRA",
                columns: new[] { "WarehouseId", "ReceivedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PARTIDASRECEPCION");

            migrationBuilder.DropTable(
                name: "RECEPCIONESCOMPRA");

            migrationBuilder.DropColumn(
                name: "Address",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "BankAccount",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "BankName",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "Country",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "CreditDays",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "CreditLimit",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "DeactivationReason",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "DefaultCurrency",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "FiscalRegime",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "IsForeign",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "PostalCode",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "TradeName",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                table: "SUPPLIERS");

            migrationBuilder.DropColumn(
                name: "Currency",
                table: "PURCHASEORDERS");

            migrationBuilder.DropColumn(
                name: "ExchangeRate",
                table: "PURCHASEORDERS");
        }
    }
}
