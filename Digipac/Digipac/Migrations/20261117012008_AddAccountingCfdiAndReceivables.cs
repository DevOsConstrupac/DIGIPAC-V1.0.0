using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountingCfdiAndReceivables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CashRegisterCutId",
                table: "SALESPAYMENTS",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                table: "SALESORDERLINES",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IepsAmount",
                table: "SALESORDERLINES",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IepsRate",
                table: "SALESORDERLINES",
                type: "decimal(7,4)",
                precision: 7,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IepsRate",
                table: "MATERIALS",
                type: "decimal(7,4)",
                precision: 7,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                table: "DELIVERYORDER",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IepsAmount",
                table: "DELIVERYORDER",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "CfdiUse",
                table: "CUSTOMERS",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreditDays",
                table: "CUSTOMERS",
                type: "int",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<decimal>(
                name: "CreditLimit",
                table: "CUSTOMERS",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DeclaredMonthlyIncome",
                table: "CUSTOMERS",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FiscalPostalCode",
                table: "CUSTOMERS",
                type: "nvarchar(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FiscalRegime",
                table: "CUSTOMERS",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCreditCandidate",
                table: "CUSTOMERS",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "CORTECAJA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    BusinessDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OpenedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ClosedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CashTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreditCardTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DebitCardTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TransferTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    WalletTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    GrandTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PaymentsCount = table.Column<int>(type: "int", nullable: false),
                    CountedCash = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CashDifference = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CORTECAJA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CORTECAJA_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EVALUACIONCREDITICIA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    RequestedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DeclaredMonthlyIncome = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    MinimumScore = table.Column<int>(type: "int", nullable: false),
                    BureauProvider = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    BureauReference = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    ExternalDebt = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CurrentOpenBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PaymentCapacity = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MaxApprovedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Decision = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reasons = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    EvaluatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EvaluatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConsumedByOrderId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EVALUACIONCREDITICIA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EVALUACIONCREDITICIA_CUSTOMERS_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "CUSTOMERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "POLIZASCONTABLES",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EntryDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Concept = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SourceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DeliveryOrderId = table.Column<int>(type: "int", nullable: true),
                    WarehouseId = table.Column<int>(type: "int", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_POLIZASCONTABLES", x => x.Id);
                    table.ForeignKey(
                        name: "FK_POLIZASCONTABLES_DELIVERYORDER_DeliveryOrderId",
                        column: x => x.DeliveryOrderId,
                        principalTable: "DELIVERYORDER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_POLIZASCONTABLES_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CUENTASPORCOBRAR",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeliveryOrderId = table.Column<int>(type: "int", nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: true),
                    CustomerName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    CustomerRfc = table.Column<string>(type: "nvarchar(13)", maxLength: 13, nullable: true),
                    WarehouseId = table.Column<int>(type: "int", nullable: true),
                    CreditEvaluationId = table.Column<int>(type: "int", nullable: true),
                    OriginalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Balance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreditDays = table.Column<int>(type: "int", nullable: false),
                    DueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PaidAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CUENTASPORCOBRAR", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CUENTASPORCOBRAR_CUSTOMERS_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "CUSTOMERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CUENTASPORCOBRAR_DELIVERYORDER_DeliveryOrderId",
                        column: x => x.DeliveryOrderId,
                        principalTable: "DELIVERYORDER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CUENTASPORCOBRAR_EVALUACIONCREDITICIA_CreditEvaluationId",
                        column: x => x.CreditEvaluationId,
                        principalTable: "EVALUACIONCREDITICIA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CUENTASPORCOBRAR_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "POLIZASCONTABLESDETALLE",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountingEntryId = table.Column<int>(type: "int", nullable: false),
                    LineNumber = table.Column<int>(type: "int", nullable: false),
                    AccountCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AccountName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Debit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Credit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_POLIZASCONTABLESDETALLE", x => x.Id);
                    table.ForeignKey(
                        name: "FK_POLIZASCONTABLESDETALLE_POLIZASCONTABLES_AccountingEntryId",
                        column: x => x.AccountingEntryId,
                        principalTable: "POLIZASCONTABLES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ABONOSCREDITO",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountReceivableId = table.Column<int>(type: "int", nullable: false),
                    SalesPaymentId = table.Column<int>(type: "int", nullable: true),
                    PartialityNumber = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PreviousBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NewBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Instrument = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PaymentFormCode = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    PaidAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReceivedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ABONOSCREDITO", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ABONOSCREDITO_CUENTASPORCOBRAR_AccountReceivableId",
                        column: x => x.AccountReceivableId,
                        principalTable: "CUENTASPORCOBRAR",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ABONOSCREDITO_SALESPAYMENTS_SalesPaymentId",
                        column: x => x.SalesPaymentId,
                        principalTable: "SALESPAYMENTS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FACTURASCFDI",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Serie = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    DeliveryOrderId = table.Column<int>(type: "int", nullable: true),
                    AccountReceivableId = table.Column<int>(type: "int", nullable: true),
                    RelatedInvoiceId = table.Column<int>(type: "int", nullable: true),
                    CreditPaymentId = table.Column<int>(type: "int", nullable: true),
                    WarehouseId = table.Column<int>(type: "int", nullable: true),
                    PaymentMethodCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    PaymentFormCode = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    IssuerRfc = table.Column<string>(type: "nvarchar(13)", maxLength: 13, nullable: false),
                    IssuerName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    IssuerFiscalRegime = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ExpeditionPostalCode = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    ReceiverRfc = table.Column<string>(type: "nvarchar(13)", maxLength: 13, nullable: false),
                    ReceiverName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ReceiverFiscalRegime = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ReceiverPostalCode = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    CfdiUse = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Discount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IvaAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IepsAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Uuid = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: true),
                    StampedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SatCertificateNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PacProvider = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    StampAttempts = table.Column<int>(type: "int", nullable: false),
                    LastAttemptAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ErrorKind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LastError = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Xml = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    CancelledByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FACTURASCFDI", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FACTURASCFDI_ABONOSCREDITO_CreditPaymentId",
                        column: x => x.CreditPaymentId,
                        principalTable: "ABONOSCREDITO",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FACTURASCFDI_CUENTASPORCOBRAR_AccountReceivableId",
                        column: x => x.AccountReceivableId,
                        principalTable: "CUENTASPORCOBRAR",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FACTURASCFDI_DELIVERYORDER_DeliveryOrderId",
                        column: x => x.DeliveryOrderId,
                        principalTable: "DELIVERYORDER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FACTURASCFDI_FACTURASCFDI_RelatedInvoiceId",
                        column: x => x.RelatedInvoiceId,
                        principalTable: "FACTURASCFDI",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FACTURASCFDI_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SALESPAYMENTS_CashRegisterCutId",
                table: "SALESPAYMENTS",
                column: "CashRegisterCutId");

            migrationBuilder.CreateIndex(
                name: "IX_SALESPAYMENTS_ReceivedAtUtc",
                table: "SALESPAYMENTS",
                column: "ReceivedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_ABONOSCREDITO_AccountReceivableId",
                table: "ABONOSCREDITO",
                column: "AccountReceivableId");

            migrationBuilder.CreateIndex(
                name: "IX_ABONOSCREDITO_PaidAtUtc",
                table: "ABONOSCREDITO",
                column: "PaidAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_ABONOSCREDITO_SalesPaymentId",
                table: "ABONOSCREDITO",
                column: "SalesPaymentId",
                unique: true,
                filter: "[SalesPaymentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CORTECAJA_WarehouseId_BusinessDate_Sequence",
                table: "CORTECAJA",
                columns: new[] { "WarehouseId", "BusinessDate", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CUENTASPORCOBRAR_CreditEvaluationId",
                table: "CUENTASPORCOBRAR",
                column: "CreditEvaluationId");

            migrationBuilder.CreateIndex(
                name: "IX_CUENTASPORCOBRAR_CustomerId",
                table: "CUENTASPORCOBRAR",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CUENTASPORCOBRAR_DeliveryOrderId",
                table: "CUENTASPORCOBRAR",
                column: "DeliveryOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CUENTASPORCOBRAR_Status_DueDate",
                table: "CUENTASPORCOBRAR",
                columns: new[] { "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CUENTASPORCOBRAR_WarehouseId",
                table: "CUENTASPORCOBRAR",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_EVALUACIONCREDITICIA_CustomerId_EvaluatedAtUtc",
                table: "EVALUACIONCREDITICIA",
                columns: new[] { "CustomerId", "EvaluatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASCFDI_AccountReceivableId",
                table: "FACTURASCFDI",
                column: "AccountReceivableId");

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASCFDI_CreatedAtUtc",
                table: "FACTURASCFDI",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASCFDI_CreditPaymentId",
                table: "FACTURASCFDI",
                column: "CreditPaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASCFDI_DeliveryOrderId",
                table: "FACTURASCFDI",
                column: "DeliveryOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASCFDI_RelatedInvoiceId",
                table: "FACTURASCFDI",
                column: "RelatedInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASCFDI_Status_Type",
                table: "FACTURASCFDI",
                columns: new[] { "Status", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASCFDI_Uuid",
                table: "FACTURASCFDI",
                column: "Uuid",
                unique: true,
                filter: "[Uuid] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FACTURASCFDI_WarehouseId",
                table: "FACTURASCFDI",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_POLIZASCONTABLES_DeliveryOrderId",
                table: "POLIZASCONTABLES",
                column: "DeliveryOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_POLIZASCONTABLES_EntryDate",
                table: "POLIZASCONTABLES",
                column: "EntryDate");

            migrationBuilder.CreateIndex(
                name: "IX_POLIZASCONTABLES_SourceType_SourceId",
                table: "POLIZASCONTABLES",
                columns: new[] { "SourceType", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_POLIZASCONTABLES_WarehouseId",
                table: "POLIZASCONTABLES",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_POLIZASCONTABLESDETALLE_AccountCode",
                table: "POLIZASCONTABLESDETALLE",
                column: "AccountCode");

            migrationBuilder.CreateIndex(
                name: "IX_POLIZASCONTABLESDETALLE_AccountingEntryId",
                table: "POLIZASCONTABLESDETALLE",
                column: "AccountingEntryId");

            migrationBuilder.AddForeignKey(
                name: "FK_SALESPAYMENTS_CORTECAJA_CashRegisterCutId",
                table: "SALESPAYMENTS",
                column: "CashRegisterCutId",
                principalTable: "CORTECAJA",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SALESPAYMENTS_CORTECAJA_CashRegisterCutId",
                table: "SALESPAYMENTS");

            migrationBuilder.DropTable(
                name: "CORTECAJA");

            migrationBuilder.DropTable(
                name: "FACTURASCFDI");

            migrationBuilder.DropTable(
                name: "POLIZASCONTABLESDETALLE");

            migrationBuilder.DropTable(
                name: "ABONOSCREDITO");

            migrationBuilder.DropTable(
                name: "POLIZASCONTABLES");

            migrationBuilder.DropTable(
                name: "CUENTASPORCOBRAR");

            migrationBuilder.DropTable(
                name: "EVALUACIONCREDITICIA");

            migrationBuilder.DropIndex(
                name: "IX_SALESPAYMENTS_CashRegisterCutId",
                table: "SALESPAYMENTS");

            migrationBuilder.DropIndex(
                name: "IX_SALESPAYMENTS_ReceivedAtUtc",
                table: "SALESPAYMENTS");

            migrationBuilder.DropColumn(
                name: "CashRegisterCutId",
                table: "SALESPAYMENTS");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                table: "SALESORDERLINES");

            migrationBuilder.DropColumn(
                name: "IepsAmount",
                table: "SALESORDERLINES");

            migrationBuilder.DropColumn(
                name: "IepsRate",
                table: "SALESORDERLINES");

            migrationBuilder.DropColumn(
                name: "IepsRate",
                table: "MATERIALS");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                table: "DELIVERYORDER");

            migrationBuilder.DropColumn(
                name: "IepsAmount",
                table: "DELIVERYORDER");

            migrationBuilder.DropColumn(
                name: "CfdiUse",
                table: "CUSTOMERS");

            migrationBuilder.DropColumn(
                name: "CreditDays",
                table: "CUSTOMERS");

            migrationBuilder.DropColumn(
                name: "CreditLimit",
                table: "CUSTOMERS");

            migrationBuilder.DropColumn(
                name: "DeclaredMonthlyIncome",
                table: "CUSTOMERS");

            migrationBuilder.DropColumn(
                name: "FiscalPostalCode",
                table: "CUSTOMERS");

            migrationBuilder.DropColumn(
                name: "FiscalRegime",
                table: "CUSTOMERS");

            migrationBuilder.DropColumn(
                name: "IsCreditCandidate",
                table: "CUSTOMERS");
        }
    }
}
