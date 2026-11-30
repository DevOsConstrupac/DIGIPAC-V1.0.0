using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddCashShifts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAtUtc",
                table: "CORTECAJA",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovedByUserId",
                table: "CORTECAJA",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CardDifference",
                table: "CORTECAJA",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CashierUserId",
                table: "CORTECAJA",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DeclaredCard",
                table: "CORTECAJA",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DeclaredTransfer",
                table: "CORTECAJA",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DifferenceReason",
                table: "CORTECAJA",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ExpectedCash",
                table: "CORTECAJA",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OpenedByUserId",
                table: "CORTECAJA",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "OpeningFloat",
                table: "CORTECAJA",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TransferDifference",
                table: "CORTECAJA",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ARQUEOSCAJA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CashRegisterCutId = table.Column<int>(type: "int", nullable: false),
                    DenominationsJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CountedTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CountedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CountedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ARQUEOSCAJA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ARQUEOSCAJA_CORTECAJA_CashRegisterCutId",
                        column: x => x.CashRegisterCutId,
                        principalTable: "CORTECAJA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MOVIMIENTOSCAJA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CashRegisterCutId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    TreasuryAccountId = table.Column<int>(type: "int", nullable: true),
                    TreasuryMovementId = table.Column<int>(type: "int", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MOVIMIENTOSCAJA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MOVIMIENTOSCAJA_CORTECAJA_CashRegisterCutId",
                        column: x => x.CashRegisterCutId,
                        principalTable: "CORTECAJA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MOVIMIENTOSCAJA_CUENTASTESORERIA_TreasuryAccountId",
                        column: x => x.TreasuryAccountId,
                        principalTable: "CUENTASTESORERIA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MOVIMIENTOSCAJA_MOVIMIENTOSTESORERIA_TreasuryMovementId",
                        column: x => x.TreasuryMovementId,
                        principalTable: "MOVIMIENTOSTESORERIA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UX_CORTECAJA_CashierOpen",
                table: "CORTECAJA",
                column: "CashierUserId",
                unique: true,
                filter: "[CashierUserId] IS NOT NULL AND [Status] = 'Open'");

            migrationBuilder.CreateIndex(
                name: "IX_ARQUEOSCAJA_CashRegisterCutId",
                table: "ARQUEOSCAJA",
                column: "CashRegisterCutId");

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMIENTOSCAJA_CashRegisterCutId",
                table: "MOVIMIENTOSCAJA",
                column: "CashRegisterCutId");

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMIENTOSCAJA_TreasuryAccountId",
                table: "MOVIMIENTOSCAJA",
                column: "TreasuryAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMIENTOSCAJA_TreasuryMovementId",
                table: "MOVIMIENTOSCAJA",
                column: "TreasuryMovementId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ARQUEOSCAJA");

            migrationBuilder.DropTable(
                name: "MOVIMIENTOSCAJA");

            migrationBuilder.DropIndex(
                name: "UX_CORTECAJA_CashierOpen",
                table: "CORTECAJA");

            migrationBuilder.DropColumn(
                name: "ApprovedAtUtc",
                table: "CORTECAJA");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "CORTECAJA");

            migrationBuilder.DropColumn(
                name: "CardDifference",
                table: "CORTECAJA");

            migrationBuilder.DropColumn(
                name: "CashierUserId",
                table: "CORTECAJA");

            migrationBuilder.DropColumn(
                name: "DeclaredCard",
                table: "CORTECAJA");

            migrationBuilder.DropColumn(
                name: "DeclaredTransfer",
                table: "CORTECAJA");

            migrationBuilder.DropColumn(
                name: "DifferenceReason",
                table: "CORTECAJA");

            migrationBuilder.DropColumn(
                name: "ExpectedCash",
                table: "CORTECAJA");

            migrationBuilder.DropColumn(
                name: "OpenedByUserId",
                table: "CORTECAJA");

            migrationBuilder.DropColumn(
                name: "OpeningFloat",
                table: "CORTECAJA");

            migrationBuilder.DropColumn(
                name: "TransferDifference",
                table: "CORTECAJA");
        }
    }
}
