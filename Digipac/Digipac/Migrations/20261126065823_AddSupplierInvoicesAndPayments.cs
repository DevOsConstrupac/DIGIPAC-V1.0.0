using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddSupplierInvoicesAndPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FACTURASPROVEEDOR",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplierId = table.Column<int>(type: "int", nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    FolioPrefix = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    CaptureMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Uuid = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: true),
                    Series = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    SupplierFolio = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    IssuerRfc = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ReceiverRfc = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IssueDate = table.Column<DateTime>(type: "date", nullable: false),
                    DueDate = table.Column<DateTime>(type: "date", nullable: false),
                    PaymentMethodCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    PaymentFormCode = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Discount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    WithheldVat = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    WithheldIsr = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalMxn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Balance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MatchStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OrderedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ReceivedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ReceivedAmountMxn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MatchVariance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MatchVariancePercent = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    ManualJustification = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AuthorizationReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PaidAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    XmlContent = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FACTURASPROVEEDOR", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FACTURASPROVEEDOR_SUPPLIERS_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "SUPPLIERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FACTURASPROVEEDOR_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PAGOSPROVEEDOR",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplierId = table.Column<int>(type: "int", nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    FolioPrefix = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    PaymentDate = table.Column<DateTime>(type: "date", nullable: false),
                    Method = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AmountMxn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    SourceAccount = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CancelledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PAGOSPROVEEDOR", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PAGOSPROVEEDOR_SUPPLIERS_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "SUPPLIERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PAGOSPROVEEDOR_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FACTURAPROVEEDORRECEPCIONES",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplierInvoiceId = table.Column<int>(type: "int", nullable: false),
                    PurchaseReceiptId = table.Column<int>(type: "int", nullable: false),
                    OrderedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ReceivedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ReceivedAmountMxn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FACTURAPROVEEDORRECEPCIONES", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FACTURAPROVEEDORRECEPCIONES_FACTURASPROVEEDOR_SupplierInvoiceId",
                        column: x => x.SupplierInvoiceId,
                        principalTable: "FACTURASPROVEEDOR",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FACTURAPROVEEDORRECEPCIONES_RECEPCIONESCOMPRA_PurchaseReceiptId",
                        column: x => x.PurchaseReceiptId,
                        principalTable: "RECEPCIONESCOMPRA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "APLICACIONESPAGOPROVEEDOR",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplierPaymentId = table.Column<int>(type: "int", nullable: false),
                    SupplierInvoiceId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PreviousBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NewBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AmountMxnAtInvoiceRate = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AmountMxnAtPaymentRate = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ExchangeDifferenceMxn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_APLICACIONESPAGOPROVEEDOR", x => x.Id);
                    table.ForeignKey(
                        name: "FK_APLICACIONESPAGOPROVEEDOR_FACTURASPROVEEDOR_SupplierInvoiceId",
                        column: x => x.SupplierInvoiceId,
                        principalTable: "FACTURASPROVEEDOR",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_APLICACIONESPAGOPROVEEDOR_PAGOSPROVEEDOR_SupplierPaymentId",
                        column: x => x.SupplierPaymentId,
                        principalTable: "PAGOSPROVEEDOR",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_APLICACIONESPAGOPROVEEDOR_SupplierInvoiceId",
                table: "APLICACIONESPAGOPROVEEDOR",
                column: "SupplierInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_APLICACIONESPAGOPROVEEDOR_SupplierPaymentId",
                table: "APLICACIONESPAGOPROVEEDOR",
                column: "SupplierPaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_FACTURAPROVEEDORRECEPCIONES_SupplierInvoiceId",
                table: "FACTURAPROVEEDORRECEPCIONES",
                column: "SupplierInvoiceId");

            migrationBuilder.CreateIndex(
                name: "UX_FACTURAPROVEEDORRECEPCIONES_ReceiptActive",
                table: "FACTURAPROVEEDORRECEPCIONES",
                column: "PurchaseReceiptId",
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASPROVEEDOR_SupplierId_Series_SupplierFolio",
                table: "FACTURASPROVEEDOR",
                columns: new[] { "SupplierId", "Series", "SupplierFolio" });

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASPROVEEDOR_SupplierId_Status_DueDate",
                table: "FACTURASPROVEEDOR",
                columns: new[] { "SupplierId", "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASPROVEEDOR_Uuid",
                table: "FACTURASPROVEEDOR",
                column: "Uuid",
                unique: true,
                filter: "[Uuid] IS NOT NULL AND [Status] <> 'Cancelled' AND [Status] <> 'Rejected'");

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASPROVEEDOR_WarehouseId_Status_DueDate",
                table: "FACTURASPROVEEDOR",
                columns: new[] { "WarehouseId", "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_PAGOSPROVEEDOR_SupplierId_PaymentDate",
                table: "PAGOSPROVEEDOR",
                columns: new[] { "SupplierId", "PaymentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_PAGOSPROVEEDOR_WarehouseId_PaymentDate",
                table: "PAGOSPROVEEDOR",
                columns: new[] { "WarehouseId", "PaymentDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "APLICACIONESPAGOPROVEEDOR");

            migrationBuilder.DropTable(
                name: "FACTURAPROVEEDORRECEPCIONES");

            migrationBuilder.DropTable(
                name: "PAGOSPROVEEDOR");

            migrationBuilder.DropTable(
                name: "FACTURASPROVEEDOR");
        }
    }
}
