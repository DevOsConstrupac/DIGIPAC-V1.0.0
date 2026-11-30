using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddReturnGpsValidation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ReturnAccuracyMeters",
                table: "LOADS",
                type: "decimal(9,2)",
                precision: 9,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ReturnDistanceMeters",
                table: "LOADS",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReturnGpsCapturedAtUtc",
                table: "LOADS",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnGpsStatus",
                table: "LOADS",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnOverrideByUserId",
                table: "LOADS",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnOverrideReason",
                table: "LOADS",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnUndeliveredNotes",
                table: "LOADS",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnValidation",
                table: "LOADS",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReturnAccuracyMeters",
                table: "LOADS");

            migrationBuilder.DropColumn(
                name: "ReturnDistanceMeters",
                table: "LOADS");

            migrationBuilder.DropColumn(
                name: "ReturnGpsCapturedAtUtc",
                table: "LOADS");

            migrationBuilder.DropColumn(
                name: "ReturnGpsStatus",
                table: "LOADS");

            migrationBuilder.DropColumn(
                name: "ReturnOverrideByUserId",
                table: "LOADS");

            migrationBuilder.DropColumn(
                name: "ReturnOverrideReason",
                table: "LOADS");

            migrationBuilder.DropColumn(
                name: "ReturnUndeliveredNotes",
                table: "LOADS");

            migrationBuilder.DropColumn(
                name: "ReturnValidation",
                table: "LOADS");
        }
    }
}
