using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LOGAPI_CON.Migrations
{
    /// <inheritdoc />
    public partial class AddMultiLineSalesAndPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AmountPaid",
                table: "DELIVERYORDER",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "CustomerPhone",
                table: "DELIVERYORDER",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentMethod",
                table: "DELIVERYORDER",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentStatus",
                table: "DELIVERYORDER",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SalesWarehouseId",
                table: "DELIVERYORDER",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Subtotal",
                table: "DELIVERYORDER",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxAmount",
                table: "DELIVERYORDER",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Total",
                table: "DELIVERYORDER",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "SALESORDERLINES",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeliveryOrderId = table.Column<int>(type: "int", nullable: false),
                    LineNumber = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: false),
                    SourceKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UnitOfMeasure = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TaxRate = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FulfillmentAction = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    SoldAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALESORDERLINES", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SALESORDERLINES_DELIVERYORDER_DeliveryOrderId",
                        column: x => x.DeliveryOrderId,
                        principalTable: "DELIVERYORDER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SALESORDERLINES_MATERIALS_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "MATERIALS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALESORDERLINES_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SALESPAYMENTS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeliveryOrderId = table.Column<int>(type: "int", nullable: false),
                    Instrument = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AmountTendered = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    ChangeGiven = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Reference = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ReceivedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALESPAYMENTS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SALESPAYMENTS_DELIVERYORDER_DeliveryOrderId",
                        column: x => x.DeliveryOrderId,
                        principalTable: "DELIVERYORDER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DELIVERYORDER_CustomerPhone",
                table: "DELIVERYORDER",
                column: "CustomerPhone");

            migrationBuilder.CreateIndex(
                name: "IX_DELIVERYORDER_SalesWarehouseId",
                table: "DELIVERYORDER",
                column: "SalesWarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_SALESORDERLINES_DeliveryOrderId",
                table: "SALESORDERLINES",
                column: "DeliveryOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SALESORDERLINES_MaterialId_SoldAtUtc",
                table: "SALESORDERLINES",
                columns: new[] { "MaterialId", "SoldAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SALESORDERLINES_SoldAtUtc",
                table: "SALESORDERLINES",
                column: "SoldAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_SALESORDERLINES_WarehouseId_SoldAtUtc",
                table: "SALESORDERLINES",
                columns: new[] { "WarehouseId", "SoldAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SALESPAYMENTS_DeliveryOrderId",
                table: "SALESPAYMENTS",
                column: "DeliveryOrderId");

            migrationBuilder.AddForeignKey(
                name: "FK_DELIVERYORDER_WAREHOUSES_SalesWarehouseId",
                table: "DELIVERYORDER",
                column: "SalesWarehouseId",
                principalTable: "WAREHOUSES",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DELIVERYORDER_WAREHOUSES_SalesWarehouseId",
                table: "DELIVERYORDER");

            migrationBuilder.DropTable(
                name: "SALESORDERLINES");

            migrationBuilder.DropTable(
                name: "SALESPAYMENTS");

            migrationBuilder.DropIndex(
                name: "IX_DELIVERYORDER_CustomerPhone",
                table: "DELIVERYORDER");

            migrationBuilder.DropIndex(
                name: "IX_DELIVERYORDER_SalesWarehouseId",
                table: "DELIVERYORDER");

            migrationBuilder.DropColumn(
                name: "AmountPaid",
                table: "DELIVERYORDER");

            migrationBuilder.DropColumn(
                name: "CustomerPhone",
                table: "DELIVERYORDER");

            migrationBuilder.DropColumn(
                name: "PaymentMethod",
                table: "DELIVERYORDER");

            migrationBuilder.DropColumn(
                name: "PaymentStatus",
                table: "DELIVERYORDER");

            migrationBuilder.DropColumn(
                name: "SalesWarehouseId",
                table: "DELIVERYORDER");

            migrationBuilder.DropColumn(
                name: "Subtotal",
                table: "DELIVERYORDER");

            migrationBuilder.DropColumn(
                name: "TaxAmount",
                table: "DELIVERYORDER");

            migrationBuilder.DropColumn(
                name: "Total",
                table: "DELIVERYORDER");
        }
    }
}
