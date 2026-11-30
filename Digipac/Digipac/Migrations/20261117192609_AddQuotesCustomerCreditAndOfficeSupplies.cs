using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddQuotesCustomerCreditAndOfficeSupplies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MaskedCardNumber",
                table: "SALESPAYMENTS",
                type: "nvarchar(19)",
                maxLength: 19,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FrequentCustomersOnly",
                table: "PRICELISTS",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "FrequencyOverride",
                table: "CUSTOMERS",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FrequencyOverrideReason",
                table: "CUSTOMERS",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastBureauAtUtc",
                table: "CUSTOMERS",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LastBureauScore",
                table: "CUSTOMERS",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "COTIZACIONES",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    CustomerName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    CustomerPhone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ValidUntil = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ConvertedOrderId = table.Column<int>(type: "int", nullable: true),
                    ConvertedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_COTIZACIONES", x => x.Id);
                    table.ForeignKey(
                        name: "FK_COTIZACIONES_CUSTOMERS_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "CUSTOMERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_COTIZACIONES_DELIVERYORDER_ConvertedOrderId",
                        column: x => x.ConvertedOrderId,
                        principalTable: "DELIVERYORDER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_COTIZACIONES_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "INSUMOSOFICINA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    UnitOfMeasure = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    MinimumQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_INSUMOSOFICINA", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SOLICITUDESLINEACREDITO",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    Eligible = table.Column<bool>(type: "bit", nullable: false),
                    SuggestedLimit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SuggestedDays = table.Column<int>(type: "int", nullable: false),
                    RequestedLimit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    RequestedDays = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequestedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RequestedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SOLICITUDESLINEACREDITO", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SOLICITUDESLINEACREDITO_CUSTOMERS_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "CUSTOMERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PARTIDASCOTIZACION",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuoteId = table.Column<int>(type: "int", nullable: false),
                    LineNumber = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: false),
                    SourceKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UnitOfMeasure = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxRate = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PARTIDASCOTIZACION", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PARTIDASCOTIZACION_COTIZACIONES_QuoteId",
                        column: x => x.QuoteId,
                        principalTable: "COTIZACIONES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PARTIDASCOTIZACION_MATERIALS_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "MATERIALS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MOVIMIENTOSINSUMOS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OfficeSupplyId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Balance = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Area = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MOVIMIENTOSINSUMOS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MOVIMIENTOSINSUMOS_INSUMOSOFICINA_OfficeSupplyId",
                        column: x => x.OfficeSupplyId,
                        principalTable: "INSUMOSOFICINA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_COTIZACIONES_ConvertedOrderId",
                table: "COTIZACIONES",
                column: "ConvertedOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_COTIZACIONES_CustomerId",
                table: "COTIZACIONES",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_COTIZACIONES_Status_ValidUntil",
                table: "COTIZACIONES",
                columns: new[] { "Status", "ValidUntil" });

            migrationBuilder.CreateIndex(
                name: "IX_COTIZACIONES_WarehouseId",
                table: "COTIZACIONES",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_INSUMOSOFICINA_Code",
                table: "INSUMOSOFICINA",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMIENTOSINSUMOS_OfficeSupplyId_CreatedAtUtc",
                table: "MOVIMIENTOSINSUMOS",
                columns: new[] { "OfficeSupplyId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASCOTIZACION_MaterialId",
                table: "PARTIDASCOTIZACION",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASCOTIZACION_QuoteId",
                table: "PARTIDASCOTIZACION",
                column: "QuoteId");

            migrationBuilder.CreateIndex(
                name: "IX_SOLICITUDESLINEACREDITO_CustomerId",
                table: "SOLICITUDESLINEACREDITO",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_SOLICITUDESLINEACREDITO_Status_RequestedAtUtc",
                table: "SOLICITUDESLINEACREDITO",
                columns: new[] { "Status", "RequestedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MOVIMIENTOSINSUMOS");

            migrationBuilder.DropTable(
                name: "PARTIDASCOTIZACION");

            migrationBuilder.DropTable(
                name: "SOLICITUDESLINEACREDITO");

            migrationBuilder.DropTable(
                name: "INSUMOSOFICINA");

            migrationBuilder.DropTable(
                name: "COTIZACIONES");

            migrationBuilder.DropColumn(
                name: "MaskedCardNumber",
                table: "SALESPAYMENTS");

            migrationBuilder.DropColumn(
                name: "FrequentCustomersOnly",
                table: "PRICELISTS");

            migrationBuilder.DropColumn(
                name: "FrequencyOverride",
                table: "CUSTOMERS");

            migrationBuilder.DropColumn(
                name: "FrequencyOverrideReason",
                table: "CUSTOMERS");

            migrationBuilder.DropColumn(
                name: "LastBureauAtUtc",
                table: "CUSTOMERS");

            migrationBuilder.DropColumn(
                name: "LastBureauScore",
                table: "CUSTOMERS");
        }
    }
}
