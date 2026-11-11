using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LOGAPI_CON.Migrations
{
    /// <inheritdoc />
    public partial class AddSystemIncidentTickets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQL Server no permite ALTER COLUMN sobre una columna con índice o llave foránea: se quitan y se recrean.
            migrationBuilder.DropForeignKey(
                name: "FK_TICKETS_AUTHUSERS_ReportedByUserId",
                table: "TICKETS");

            migrationBuilder.DropIndex(
                name: "IX_TICKETS_ReportedByUserId",
                table: "TICKETS");

            migrationBuilder.AlterColumn<string>(
                name: "ReportedByUserId",
                table: "TICKETS",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.CreateIndex(
                name: "IX_TICKETS_ReportedByUserId",
                table: "TICKETS",
                column: "ReportedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_TICKETS_AUTHUSERS_ReportedByUserId",
                table: "TICKETS",
                column: "ReportedByUserId",
                principalTable: "AUTHUSERS",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);


            migrationBuilder.AddColumn<string>(
                name: "CorrelationId",
                table: "TICKETS",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ErrorFingerprint",
                table: "TICKETS",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ErrorPath",
                table: "TICKETS",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExceptionType",
                table: "TICKETS",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastOccurredAtUtc",
                table: "TICKETS",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OccurrenceCount",
                table: "TICKETS",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Source",
                table: "TICKETS",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "TraceId",
                table: "TICKETS",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TICKETS_CorrelationId",
                table: "TICKETS",
                column: "CorrelationId");

            migrationBuilder.CreateIndex(
                name: "IX_TICKETS_ErrorFingerprint_Status",
                table: "TICKETS",
                columns: new[] { "ErrorFingerprint", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TICKETS_CorrelationId",
                table: "TICKETS");

            migrationBuilder.DropIndex(
                name: "IX_TICKETS_ErrorFingerprint_Status",
                table: "TICKETS");

            migrationBuilder.DropColumn(
                name: "CorrelationId",
                table: "TICKETS");

            migrationBuilder.DropColumn(
                name: "ErrorFingerprint",
                table: "TICKETS");

            migrationBuilder.DropColumn(
                name: "ErrorPath",
                table: "TICKETS");

            migrationBuilder.DropColumn(
                name: "ExceptionType",
                table: "TICKETS");

            migrationBuilder.DropColumn(
                name: "LastOccurredAtUtc",
                table: "TICKETS");

            migrationBuilder.DropColumn(
                name: "OccurrenceCount",
                table: "TICKETS");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "TICKETS");

            migrationBuilder.DropColumn(
                name: "TraceId",
                table: "TICKETS");

            migrationBuilder.DropForeignKey(
                name: "FK_TICKETS_AUTHUSERS_ReportedByUserId",
                table: "TICKETS");

            migrationBuilder.DropIndex(
                name: "IX_TICKETS_ReportedByUserId",
                table: "TICKETS");

            // Los incidentes automáticos sin usuario no caben en la columna obligatoria anterior.
            migrationBuilder.Sql("DELETE FROM [TICKETS] WHERE [ReportedByUserId] IS NULL;");

            migrationBuilder.AlterColumn<string>(
                name: "ReportedByUserId",
                table: "TICKETS",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TICKETS_ReportedByUserId",
                table: "TICKETS",
                column: "ReportedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_TICKETS_AUTHUSERS_ReportedByUserId",
                table: "TICKETS",
                column: "ReportedByUserId",
                principalTable: "AUTHUSERS",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

        }
    }
}
