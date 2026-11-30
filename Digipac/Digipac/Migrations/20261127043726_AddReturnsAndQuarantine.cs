using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddReturnsAndQuarantine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Condition",
                table: "PARTIDASDEVOLUCION",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Good");

            migrationBuilder.AddColumn<decimal>(
                name: "QuarantinedQuantity",
                table: "PARTIDASDEVOLUCION",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ReasonCode",
                table: "DEVOLUCIONESVENTA",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CUARENTENA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: false),
                    SalesReturnLineId = table.Column<int>(type: "int", nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ResolutionNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ResolvedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ResolvedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CUARENTENA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CUARENTENA_MATERIALS_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "MATERIALS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CUARENTENA_PARTIDASDEVOLUCION_SalesReturnLineId",
                        column: x => x.SalesReturnLineId,
                        principalTable: "PARTIDASDEVOLUCION",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CUARENTENA_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DEVOLUCIONESPROVEEDOR",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FolioPrefix = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    SupplierId = table.Column<int>(type: "int", nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    PurchaseReceiptId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    CreditAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SettledAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    RequestedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RequestedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ApprovedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DEVOLUCIONESPROVEEDOR", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DEVOLUCIONESPROVEEDOR_RECEPCIONESCOMPRA_PurchaseReceiptId",
                        column: x => x.PurchaseReceiptId,
                        principalTable: "RECEPCIONESCOMPRA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DEVOLUCIONESPROVEEDOR_SUPPLIERS_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "SUPPLIERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DEVOLUCIONESPROVEEDOR_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "APLICACIONESDEVOLUCIONPROVEEDOR",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplierReturnId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SupplierInvoiceId = table.Column<int>(type: "int", nullable: true),
                    TreasuryMovementId = table.Column<int>(type: "int", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_APLICACIONESDEVOLUCIONPROVEEDOR", x => x.Id);
                    table.ForeignKey(
                        name: "FK_APLICACIONESDEVOLUCIONPROVEEDOR_DEVOLUCIONESPROVEEDOR_SupplierReturnId",
                        column: x => x.SupplierReturnId,
                        principalTable: "DEVOLUCIONESPROVEEDOR",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_APLICACIONESDEVOLUCIONPROVEEDOR_FACTURASPROVEEDOR_SupplierInvoiceId",
                        column: x => x.SupplierInvoiceId,
                        principalTable: "FACTURASPROVEEDOR",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_APLICACIONESDEVOLUCIONPROVEEDOR_MOVIMIENTOSTESORERIA_TreasuryMovementId",
                        column: x => x.TreasuryMovementId,
                        principalTable: "MOVIMIENTOSTESORERIA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PARTIDASDEVOLUCIONPROVEEDOR",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplierReturnId = table.Column<int>(type: "int", nullable: false),
                    PurchaseReceiptLineId = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitCostMxn = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalMxn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    InventoryMovementId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PARTIDASDEVOLUCIONPROVEEDOR", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PARTIDASDEVOLUCIONPROVEEDOR_DEVOLUCIONESPROVEEDOR_SupplierReturnId",
                        column: x => x.SupplierReturnId,
                        principalTable: "DEVOLUCIONESPROVEEDOR",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PARTIDASDEVOLUCIONPROVEEDOR_INVENTORYMOVEMENTS_InventoryMovementId",
                        column: x => x.InventoryMovementId,
                        principalTable: "INVENTORYMOVEMENTS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PARTIDASDEVOLUCIONPROVEEDOR_MATERIALS_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "MATERIALS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PARTIDASDEVOLUCIONPROVEEDOR_PARTIDASRECEPCION_PurchaseReceiptLineId",
                        column: x => x.PurchaseReceiptLineId,
                        principalTable: "PARTIDASRECEPCION",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_APLICACIONESDEVOLUCIONPROVEEDOR_SupplierInvoiceId",
                table: "APLICACIONESDEVOLUCIONPROVEEDOR",
                column: "SupplierInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_APLICACIONESDEVOLUCIONPROVEEDOR_SupplierReturnId",
                table: "APLICACIONESDEVOLUCIONPROVEEDOR",
                column: "SupplierReturnId");

            migrationBuilder.CreateIndex(
                name: "IX_APLICACIONESDEVOLUCIONPROVEEDOR_TreasuryMovementId",
                table: "APLICACIONESDEVOLUCIONPROVEEDOR",
                column: "TreasuryMovementId");

            migrationBuilder.CreateIndex(
                name: "IX_CUARENTENA_MaterialId",
                table: "CUARENTENA",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_CUARENTENA_SalesReturnLineId",
                table: "CUARENTENA",
                column: "SalesReturnLineId");

            migrationBuilder.CreateIndex(
                name: "IX_CUARENTENA_WarehouseId_Status",
                table: "CUARENTENA",
                columns: new[] { "WarehouseId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_DEVOLUCIONESPROVEEDOR_PurchaseReceiptId",
                table: "DEVOLUCIONESPROVEEDOR",
                column: "PurchaseReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_DEVOLUCIONESPROVEEDOR_SupplierId_Status",
                table: "DEVOLUCIONESPROVEEDOR",
                columns: new[] { "SupplierId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_DEVOLUCIONESPROVEEDOR_WarehouseId",
                table: "DEVOLUCIONESPROVEEDOR",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASDEVOLUCIONPROVEEDOR_InventoryMovementId",
                table: "PARTIDASDEVOLUCIONPROVEEDOR",
                column: "InventoryMovementId");

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASDEVOLUCIONPROVEEDOR_MaterialId",
                table: "PARTIDASDEVOLUCIONPROVEEDOR",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASDEVOLUCIONPROVEEDOR_PurchaseReceiptLineId",
                table: "PARTIDASDEVOLUCIONPROVEEDOR",
                column: "PurchaseReceiptLineId");

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASDEVOLUCIONPROVEEDOR_SupplierReturnId",
                table: "PARTIDASDEVOLUCIONPROVEEDOR",
                column: "SupplierReturnId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "APLICACIONESDEVOLUCIONPROVEEDOR");

            migrationBuilder.DropTable(
                name: "CUARENTENA");

            migrationBuilder.DropTable(
                name: "PARTIDASDEVOLUCIONPROVEEDOR");

            migrationBuilder.DropTable(
                name: "DEVOLUCIONESPROVEEDOR");

            migrationBuilder.DropColumn(
                name: "Condition",
                table: "PARTIDASDEVOLUCION");

            migrationBuilder.DropColumn(
                name: "QuarantinedQuantity",
                table: "PARTIDASDEVOLUCION");

            migrationBuilder.DropColumn(
                name: "ReasonCode",
                table: "DEVOLUCIONESVENTA");
        }
    }
}
