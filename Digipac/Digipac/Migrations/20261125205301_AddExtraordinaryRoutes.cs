using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddExtraordinaryRoutes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RouteKind",
                table: "LOADS",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Regular");

            migrationBuilder.CreateTable(
                name: "RUTASEXTRAORDINARIAS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LoadId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Justification = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: true),
                    RequestedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RequestedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ApprovalStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ApprovalDueDate = table.Column<DateTime>(type: "date", nullable: false),
                    DecidedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DecidedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecisionNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DecidedAfterDispatch = table.Column<bool>(type: "bit", nullable: false),
                    EstimatedKm = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: true),
                    FolioPrefix = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RUTASEXTRAORDINARIAS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RUTASEXTRAORDINARIAS_LOADS_LoadId",
                        column: x => x.LoadId,
                        principalTable: "LOADS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RUTASEXTRAORDINARIAS_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RUTASEXTRAORDINARIAS_ApprovalStatus_ApprovalDueDate",
                table: "RUTASEXTRAORDINARIAS",
                columns: new[] { "ApprovalStatus", "ApprovalDueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_RUTASEXTRAORDINARIAS_LoadId",
                table: "RUTASEXTRAORDINARIAS",
                column: "LoadId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RUTASEXTRAORDINARIAS_RequestedAtUtc",
                table: "RUTASEXTRAORDINARIAS",
                column: "RequestedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_RUTASEXTRAORDINARIAS_WarehouseId",
                table: "RUTASEXTRAORDINARIAS",
                column: "WarehouseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RUTASEXTRAORDINARIAS");

            migrationBuilder.DropColumn(
                name: "RouteKind",
                table: "LOADS");
        }
    }
}
