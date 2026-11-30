using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddTimeClockAndSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RELOJCHECADOR",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: true),
                    BusinessDate = table.Column<DateTime>(type: "date", nullable: false),
                    ClockInAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ClockOutAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastActivityAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastSeenAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActiveSeconds = table.Column<int>(type: "int", nullable: false),
                    IdleSeconds = table.Column<int>(type: "int", nullable: false),
                    IdleThresholdMinutes = table.Column<int>(type: "int", nullable: false),
                    ActivityCount = table.Column<int>(type: "int", nullable: false),
                    HeartbeatCount = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    CloseReason = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RELOJCHECADOR", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RELOJCHECADOR_AUTHUSERS_UserId",
                        column: x => x.UserId,
                        principalTable: "AUTHUSERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RELOJCHECADOR_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SESIONESUSUARIO",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TokenExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MaxExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastRefreshAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RefreshCount = table.Column<int>(type: "int", nullable: false),
                    EndedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SESIONESUSUARIO", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SESIONESUSUARIO_AUTHUSERS_UserId",
                        column: x => x.UserId,
                        principalTable: "AUTHUSERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RELOJCHECADOR_BusinessDate_WarehouseId",
                table: "RELOJCHECADOR",
                columns: new[] { "BusinessDate", "WarehouseId" });

            migrationBuilder.CreateIndex(
                name: "IX_RELOJCHECADOR_UserId_BusinessDate",
                table: "RELOJCHECADOR",
                columns: new[] { "UserId", "BusinessDate" });

            migrationBuilder.CreateIndex(
                name: "IX_RELOJCHECADOR_WarehouseId",
                table: "RELOJCHECADOR",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "UX_RELOJCHECADOR_UserOpen",
                table: "RELOJCHECADOR",
                column: "UserId",
                unique: true,
                filter: "[Status] = N'Open'");

            migrationBuilder.CreateIndex(
                name: "IX_SESIONESUSUARIO_UserId_EndedAtUtc",
                table: "SESIONESUSUARIO",
                columns: new[] { "UserId", "EndedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RELOJCHECADOR");

            migrationBuilder.DropTable(
                name: "SESIONESUSUARIO");
        }
    }
}
