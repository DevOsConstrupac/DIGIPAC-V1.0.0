using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddCreditHistoryReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CreditHistoryReviewId",
                table: "EVALUACIONCREDITICIA",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "HISTORIALESCREDITICIOS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    DocumentType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DocumentReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReportDate = table.Column<DateTime>(type: "date", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: true),
                    ExternalMonthlyDebt = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    Verdict = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AttachmentPath = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    AttachmentFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    AttachmentSizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    AttachmentSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HISTORIALESCREDITICIOS", x => x.Id);
                    table.CheckConstraint("CK_HISTORIALESCREDITICIOS_ExternalMonthlyDebt", "[ExternalMonthlyDebt] >= 0");
                    table.CheckConstraint("CK_HISTORIALESCREDITICIOS_Score", "[Score] IS NULL OR [Score] BETWEEN 300 AND 850");
                    table.ForeignKey(
                        name: "FK_HISTORIALESCREDITICIOS_CUSTOMERS_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "CUSTOMERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EVALUACIONCREDITICIA_CreditHistoryReviewId",
                table: "EVALUACIONCREDITICIA",
                column: "CreditHistoryReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_HISTORIALESCREDITICIOS_CustomerId_ReviewedAtUtc",
                table: "HISTORIALESCREDITICIOS",
                columns: new[] { "CustomerId", "ReviewedAtUtc" });

            migrationBuilder.AddForeignKey(
                name: "FK_EVALUACIONCREDITICIA_HISTORIALESCREDITICIOS_CreditHistoryReviewId",
                table: "EVALUACIONCREDITICIA",
                column: "CreditHistoryReviewId",
                principalTable: "HISTORIALESCREDITICIOS",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EVALUACIONCREDITICIA_HISTORIALESCREDITICIOS_CreditHistoryReviewId",
                table: "EVALUACIONCREDITICIA");

            migrationBuilder.DropTable(
                name: "HISTORIALESCREDITICIOS");

            migrationBuilder.DropIndex(
                name: "IX_EVALUACIONCREDITICIA_CreditHistoryReviewId",
                table: "EVALUACIONCREDITICIA");

            migrationBuilder.DropColumn(
                name: "CreditHistoryReviewId",
                table: "EVALUACIONCREDITICIA");
        }
    }
}
