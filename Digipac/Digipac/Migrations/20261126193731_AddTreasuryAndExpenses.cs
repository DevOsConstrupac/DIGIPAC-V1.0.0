using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddTreasuryAndExpenses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TreasuryAccountId",
                table: "PAGOSPROVEEDOR",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CATEGORIASGASTO",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LedgerAccountCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LedgerAccountName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsDeductible = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CATEGORIASGASTO", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CUENTASTESORERIA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    BankName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BankAccount = table.Column<string>(type: "nvarchar(34)", maxLength: 34, nullable: true),
                    LedgerAccountCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LedgerAccountName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FundAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Balance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CustodianUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CUENTASTESORERIA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CUENTASTESORERIA_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GASTOS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    FolioPrefix = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ExpenseDate = table.Column<DateTime>(type: "date", nullable: false),
                    PayeeName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    PayeeRfc = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    WithheldVat = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    WithheldIsr = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalMxn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    VoucherKind = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Uuid = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: true),
                    XmlContent = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AttachmentPath = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AttachmentFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    AttachmentContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AttachmentSizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    AttachmentSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    IsDeductible = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RequiredApproval = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SubmittedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TreasuryAccountId = table.Column<int>(type: "int", nullable: true),
                    PaymentReference = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    PaidAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PaidByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CancelledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GASTOS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GASTOS_CATEGORIASGASTO_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "CATEGORIASGASTO",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GASTOS_CUENTASTESORERIA_TreasuryAccountId",
                        column: x => x.TreasuryAccountId,
                        principalTable: "CUENTASTESORERIA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GASTOS_DEPARTAMENTOS_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "DEPARTAMENTOS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GASTOS_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MOVIMIENTOSTESORERIA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TreasuryAccountId = table.Column<int>(type: "int", nullable: false),
                    FolioPrefix = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    MovementDate = table.Column<DateTime>(type: "date", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    CounterpartAccountCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CounterpartAccountName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    SourceType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SourceId = table.Column<int>(type: "int", nullable: true),
                    TransferGroup = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReversalOfId = table.Column<int>(type: "int", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MOVIMIENTOSTESORERIA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MOVIMIENTOSTESORERIA_CUENTASTESORERIA_TreasuryAccountId",
                        column: x => x.TreasuryAccountId,
                        principalTable: "CUENTASTESORERIA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MOVIMIENTOSTESORERIA_MOVIMIENTOSTESORERIA_ReversalOfId",
                        column: x => x.ReversalOfId,
                        principalTable: "MOVIMIENTOSTESORERIA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CONCILIACIONESTESORERIA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BankStatementLineId = table.Column<int>(type: "int", nullable: false),
                    TreasuryMovementId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CONCILIACIONESTESORERIA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CONCILIACIONESTESORERIA_MOVIMIENTOSBANCARIOS_BankStatementLineId",
                        column: x => x.BankStatementLineId,
                        principalTable: "MOVIMIENTOSBANCARIOS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CONCILIACIONESTESORERIA_MOVIMIENTOSTESORERIA_TreasuryMovementId",
                        column: x => x.TreasuryMovementId,
                        principalTable: "MOVIMIENTOSTESORERIA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "CATEGORIASGASTO",
                columns: new[] { "Id", "Code", "IsActive", "IsDeductible", "LedgerAccountCode", "LedgerAccountName", "Name" },
                values: new object[,]
                {
                    { 1, "PAPELERIA", true, true, "601.84", "Otros gastos generales", "Papelería y artículos de oficina" },
                    { 2, "COMBUSTIBLE", true, true, "601.84", "Otros gastos generales", "Combustibles y lubricantes" },
                    { 3, "MANTENIMIENTO", true, true, "601.84", "Otros gastos generales", "Mantenimiento y conservación" },
                    { 4, "FLETES", true, true, "601.84", "Otros gastos generales", "Fletes y acarreos" },
                    { 5, "VIATICOS", true, true, "601.84", "Otros gastos generales", "Viáticos y gastos de viaje" },
                    { 6, "SERVICIOS", true, true, "601.84", "Otros gastos generales", "Luz, agua, teléfono e internet" },
                    { 7, "HONORARIOS", true, true, "601.84", "Otros gastos generales", "Honorarios" },
                    { 8, "ARRENDAMIENTO", true, true, "601.84", "Otros gastos generales", "Arrendamiento" },
                    { 9, "COMISIONES", true, true, "601.84", "Otros gastos generales", "Comisiones bancarias" },
                    { 10, "NODEDUCIBLE", true, false, "601.84", "Otros gastos generales", "Gastos no deducibles" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_PAGOSPROVEEDOR_TreasuryAccountId",
                table: "PAGOSPROVEEDOR",
                column: "TreasuryAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CATEGORIASGASTO_Code",
                table: "CATEGORIASGASTO",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CONCILIACIONESTESORERIA_BankStatementLineId",
                table: "CONCILIACIONESTESORERIA",
                column: "BankStatementLineId");

            migrationBuilder.CreateIndex(
                name: "IX_CONCILIACIONESTESORERIA_TreasuryMovementId",
                table: "CONCILIACIONESTESORERIA",
                column: "TreasuryMovementId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CUENTASTESORERIA_Code",
                table: "CUENTASTESORERIA",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CUENTASTESORERIA_Kind_WarehouseId",
                table: "CUENTASTESORERIA",
                columns: new[] { "Kind", "WarehouseId" });

            migrationBuilder.CreateIndex(
                name: "IX_CUENTASTESORERIA_WarehouseId",
                table: "CUENTASTESORERIA",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_GASTOS_AttachmentSha256",
                table: "GASTOS",
                column: "AttachmentSha256");

            migrationBuilder.CreateIndex(
                name: "IX_GASTOS_CategoryId",
                table: "GASTOS",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_GASTOS_DepartmentId_ExpenseDate",
                table: "GASTOS",
                columns: new[] { "DepartmentId", "ExpenseDate" });

            migrationBuilder.CreateIndex(
                name: "IX_GASTOS_Status_RequiredApproval",
                table: "GASTOS",
                columns: new[] { "Status", "RequiredApproval" });

            migrationBuilder.CreateIndex(
                name: "IX_GASTOS_TreasuryAccountId",
                table: "GASTOS",
                column: "TreasuryAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_GASTOS_Uuid",
                table: "GASTOS",
                column: "Uuid",
                unique: true,
                filter: "[Uuid] IS NOT NULL AND [Status] <> 'Cancelled' AND [Status] <> 'Rejected'");

            migrationBuilder.CreateIndex(
                name: "IX_GASTOS_WarehouseId_Status_ExpenseDate",
                table: "GASTOS",
                columns: new[] { "WarehouseId", "Status", "ExpenseDate" });

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMIENTOSTESORERIA_ReversalOfId",
                table: "MOVIMIENTOSTESORERIA",
                column: "ReversalOfId",
                unique: true,
                filter: "[ReversalOfId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMIENTOSTESORERIA_SourceType_SourceId",
                table: "MOVIMIENTOSTESORERIA",
                columns: new[] { "SourceType", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMIENTOSTESORERIA_TransferGroup",
                table: "MOVIMIENTOSTESORERIA",
                column: "TransferGroup");

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMIENTOSTESORERIA_TreasuryAccountId_MovementDate_Id",
                table: "MOVIMIENTOSTESORERIA",
                columns: new[] { "TreasuryAccountId", "MovementDate", "Id" });

            migrationBuilder.AddForeignKey(
                name: "FK_PAGOSPROVEEDOR_CUENTASTESORERIA_TreasuryAccountId",
                table: "PAGOSPROVEEDOR",
                column: "TreasuryAccountId",
                principalTable: "CUENTASTESORERIA",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PAGOSPROVEEDOR_CUENTASTESORERIA_TreasuryAccountId",
                table: "PAGOSPROVEEDOR");

            migrationBuilder.DropTable(
                name: "CONCILIACIONESTESORERIA");

            migrationBuilder.DropTable(
                name: "GASTOS");

            migrationBuilder.DropTable(
                name: "MOVIMIENTOSTESORERIA");

            migrationBuilder.DropTable(
                name: "CATEGORIASGASTO");

            migrationBuilder.DropTable(
                name: "CUENTASTESORERIA");

            migrationBuilder.DropIndex(
                name: "IX_PAGOSPROVEEDOR_TreasuryAccountId",
                table: "PAGOSPROVEEDOR");

            migrationBuilder.DropColumn(
                name: "TreasuryAccountId",
                table: "PAGOSPROVEEDOR");
        }
    }
}
