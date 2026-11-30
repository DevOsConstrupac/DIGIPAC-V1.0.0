using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchesReturnsReconciliationAndBureauConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "InvoiceSerie",
                table: "WAREHOUSES",
                type: "nvarchar(25)",
                maxLength: 25,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MainWarehouseId",
                table: "WAREHOUSES",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsRefund",
                table: "SALESPAYMENTS",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                table: "FACTURASCFDI",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SalesReturnId",
                table: "FACTURASCFDI",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RefundedAmount",
                table: "DELIVERYORDER",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ReturnedAmount",
                table: "DELIVERYORDER",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "AUTORIZACIONESBURO",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GrantedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CapturedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AUTORIZACIONESBURO", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AUTORIZACIONESBURO_CUSTOMERS_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "CUSTOMERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CIERRESPERIODO",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    ClosedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ClosedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReconciledPayments = table.Column<int>(type: "int", nullable: false),
                    ReconciledAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    BankDifferences = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CIERRESPERIODO", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DEVOLUCIONESVENTA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeliveryOrderId = table.Column<int>(type: "int", nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: true),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IepsAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AppliedToReceivable = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    RefundAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    RefundMethod = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RefundReference = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    RefundPaymentId = table.Column<int>(type: "int", nullable: true),
                    CreditNoteInvoiceId = table.Column<int>(type: "int", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DEVOLUCIONESVENTA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DEVOLUCIONESVENTA_DELIVERYORDER_DeliveryOrderId",
                        column: x => x.DeliveryOrderId,
                        principalTable: "DELIVERYORDER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DEVOLUCIONESVENTA_FACTURASCFDI_CreditNoteInvoiceId",
                        column: x => x.CreditNoteInvoiceId,
                        principalTable: "FACTURASCFDI",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DEVOLUCIONESVENTA_SALESPAYMENTS_RefundPaymentId",
                        column: x => x.RefundPaymentId,
                        principalTable: "SALESPAYMENTS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MOVIMIENTOSBANCARIOS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BankAccount = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    PostedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Fingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Difference = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ImportedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ImportedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MatchedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MatchedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MOVIMIENTOSBANCARIOS", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PARTIDASDEVOLUCION",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SalesReturnId = table.Column<int>(type: "int", nullable: false),
                    SalesOrderLineId = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    SourceKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UnitOfMeasure = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TaxRate = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IepsRate = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IepsAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    RestockedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    ReleasedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PARTIDASDEVOLUCION", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PARTIDASDEVOLUCION_DEVOLUCIONESVENTA_SalesReturnId",
                        column: x => x.SalesReturnId,
                        principalTable: "DEVOLUCIONESVENTA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PARTIDASDEVOLUCION_SALESORDERLINES_SalesOrderLineId",
                        column: x => x.SalesOrderLineId,
                        principalTable: "SALESORDERLINES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CONCILIACIONES",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BankStatementLineId = table.Column<int>(type: "int", nullable: false),
                    SalesPaymentId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CONCILIACIONES", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CONCILIACIONES_MOVIMIENTOSBANCARIOS_BankStatementLineId",
                        column: x => x.BankStatementLineId,
                        principalTable: "MOVIMIENTOSBANCARIOS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CONCILIACIONES_SALESPAYMENTS_SalesPaymentId",
                        column: x => x.SalesPaymentId,
                        principalTable: "SALESPAYMENTS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WAREHOUSES_MainWarehouseId",
                table: "WAREHOUSES",
                column: "MainWarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASCFDI_IdempotencyKey",
                table: "FACTURASCFDI",
                column: "IdempotencyKey",
                unique: true,
                filter: "[IdempotencyKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASCFDI_SalesReturnId",
                table: "FACTURASCFDI",
                column: "SalesReturnId");

            migrationBuilder.CreateIndex(
                name: "IX_AUTORIZACIONESBURO_CustomerId_GrantedAtUtc",
                table: "AUTORIZACIONESBURO",
                columns: new[] { "CustomerId", "GrantedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CIERRESPERIODO_Year_Month",
                table: "CIERRESPERIODO",
                columns: new[] { "Year", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CONCILIACIONES_BankStatementLineId",
                table: "CONCILIACIONES",
                column: "BankStatementLineId");

            migrationBuilder.CreateIndex(
                name: "IX_CONCILIACIONES_SalesPaymentId",
                table: "CONCILIACIONES",
                column: "SalesPaymentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DEVOLUCIONESVENTA_CreatedAtUtc",
                table: "DEVOLUCIONESVENTA",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_DEVOLUCIONESVENTA_CreditNoteInvoiceId",
                table: "DEVOLUCIONESVENTA",
                column: "CreditNoteInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_DEVOLUCIONESVENTA_DeliveryOrderId",
                table: "DEVOLUCIONESVENTA",
                column: "DeliveryOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_DEVOLUCIONESVENTA_RefundPaymentId",
                table: "DEVOLUCIONESVENTA",
                column: "RefundPaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMIENTOSBANCARIOS_Fingerprint",
                table: "MOVIMIENTOSBANCARIOS",
                column: "Fingerprint",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMIENTOSBANCARIOS_PostedDate_Status",
                table: "MOVIMIENTOSBANCARIOS",
                columns: new[] { "PostedDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASDEVOLUCION_SalesOrderLineId",
                table: "PARTIDASDEVOLUCION",
                column: "SalesOrderLineId");

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASDEVOLUCION_SalesReturnId",
                table: "PARTIDASDEVOLUCION",
                column: "SalesReturnId");

            migrationBuilder.AddForeignKey(
                name: "FK_WAREHOUSES_WAREHOUSES_MainWarehouseId",
                table: "WAREHOUSES",
                column: "MainWarehouseId",
                principalTable: "WAREHOUSES",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WAREHOUSES_WAREHOUSES_MainWarehouseId",
                table: "WAREHOUSES");

            migrationBuilder.DropTable(
                name: "AUTORIZACIONESBURO");

            migrationBuilder.DropTable(
                name: "CIERRESPERIODO");

            migrationBuilder.DropTable(
                name: "CONCILIACIONES");

            migrationBuilder.DropTable(
                name: "PARTIDASDEVOLUCION");

            migrationBuilder.DropTable(
                name: "MOVIMIENTOSBANCARIOS");

            migrationBuilder.DropTable(
                name: "DEVOLUCIONESVENTA");

            migrationBuilder.DropIndex(
                name: "IX_WAREHOUSES_MainWarehouseId",
                table: "WAREHOUSES");

            migrationBuilder.DropIndex(
                name: "IX_FACTURASCFDI_IdempotencyKey",
                table: "FACTURASCFDI");

            migrationBuilder.DropIndex(
                name: "IX_FACTURASCFDI_SalesReturnId",
                table: "FACTURASCFDI");

            migrationBuilder.DropColumn(
                name: "InvoiceSerie",
                table: "WAREHOUSES");

            migrationBuilder.DropColumn(
                name: "MainWarehouseId",
                table: "WAREHOUSES");

            migrationBuilder.DropColumn(
                name: "IsRefund",
                table: "SALESPAYMENTS");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "FACTURASCFDI");

            migrationBuilder.DropColumn(
                name: "SalesReturnId",
                table: "FACTURASCFDI");

            migrationBuilder.DropColumn(
                name: "RefundedAmount",
                table: "DELIVERYORDER");

            migrationBuilder.DropColumn(
                name: "ReturnedAmount",
                table: "DELIVERYORDER");
        }
    }
}
