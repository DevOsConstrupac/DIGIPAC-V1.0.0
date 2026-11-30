using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryEvidencePolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeliveryMethod",
                table: "DELIVERYORDER",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Delivery");

            migrationBuilder.AddColumn<decimal>(
                name: "AccuracyMeters",
                table: "DELIVERYEVIDENCES",
                type: "decimal(9,2)",
                precision: 9,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConsolidationId",
                table: "DELIVERYEVIDENCES",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeviceCapturedAtUtc",
                table: "DELIVERYEVIDENCES",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Latitude",
                table: "DELIVERYEVIDENCES",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LoadId",
                table: "DELIVERYEVIDENCES",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Longitude",
                table: "DELIVERYEVIDENCES",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrderStatusAtUpload",
                table: "DELIVERYEVIDENCES",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Sha256",
                table: "DELIVERYEVIDENCES",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StopSequence",
                table: "DELIVERYEVIDENCES",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "INCIDENCIASLOGISTICA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OrderId = table.Column<int>(type: "int", nullable: true),
                    LoadId = table.Column<int>(type: "int", nullable: true),
                    WarehouseId = table.Column<int>(type: "int", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    RaisedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RaisedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResolvedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ResolvedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResolutionNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FolioPrefix = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_INCIDENCIASLOGISTICA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_INCIDENCIASLOGISTICA_DELIVERYORDER_OrderId",
                        column: x => x.OrderId,
                        principalTable: "DELIVERYORDER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_INCIDENCIASLOGISTICA_LOADS_LoadId",
                        column: x => x.LoadId,
                        principalTable: "LOADS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_INCIDENCIASLOGISTICA_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DELIVERYEVIDENCES_ConsolidationId",
                table: "DELIVERYEVIDENCES",
                column: "ConsolidationId");

            migrationBuilder.CreateIndex(
                name: "IX_DELIVERYEVIDENCES_LoadId",
                table: "DELIVERYEVIDENCES",
                column: "LoadId");

            migrationBuilder.CreateIndex(
                name: "IX_DELIVERYEVIDENCES_OrderId_UploadedAtUtc",
                table: "DELIVERYEVIDENCES",
                columns: new[] { "OrderId", "UploadedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DELIVERYEVIDENCES_Sha256",
                table: "DELIVERYEVIDENCES",
                column: "Sha256");

            migrationBuilder.CreateIndex(
                name: "IX_INCIDENCIASLOGISTICA_LoadId",
                table: "INCIDENCIASLOGISTICA",
                column: "LoadId");

            migrationBuilder.CreateIndex(
                name: "IX_INCIDENCIASLOGISTICA_OrderId_Type",
                table: "INCIDENCIASLOGISTICA",
                columns: new[] { "OrderId", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_INCIDENCIASLOGISTICA_Status_RaisedAtUtc",
                table: "INCIDENCIASLOGISTICA",
                columns: new[] { "Status", "RaisedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_INCIDENCIASLOGISTICA_WarehouseId",
                table: "INCIDENCIASLOGISTICA",
                column: "WarehouseId");

            migrationBuilder.AddForeignKey(
                name: "FK_DELIVERYEVIDENCES_CONSOLIDADOS_ConsolidationId",
                table: "DELIVERYEVIDENCES",
                column: "ConsolidationId",
                principalTable: "CONSOLIDADOS",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DELIVERYEVIDENCES_LOADS_LoadId",
                table: "DELIVERYEVIDENCES",
                column: "LoadId",
                principalTable: "LOADS",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DELIVERYEVIDENCES_CONSOLIDADOS_ConsolidationId",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropForeignKey(
                name: "FK_DELIVERYEVIDENCES_LOADS_LoadId",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropTable(
                name: "INCIDENCIASLOGISTICA");

            migrationBuilder.DropIndex(
                name: "IX_DELIVERYEVIDENCES_ConsolidationId",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropIndex(
                name: "IX_DELIVERYEVIDENCES_LoadId",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropIndex(
                name: "IX_DELIVERYEVIDENCES_OrderId_UploadedAtUtc",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropIndex(
                name: "IX_DELIVERYEVIDENCES_Sha256",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropColumn(
                name: "DeliveryMethod",
                table: "DELIVERYORDER");

            migrationBuilder.DropColumn(
                name: "AccuracyMeters",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropColumn(
                name: "ConsolidationId",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropColumn(
                name: "DeviceCapturedAtUtc",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropColumn(
                name: "LoadId",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropColumn(
                name: "OrderStatusAtUpload",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropColumn(
                name: "Sha256",
                table: "DELIVERYEVIDENCES");

            migrationBuilder.DropColumn(
                name: "StopSequence",
                table: "DELIVERYEVIDENCES");
        }
    }
}
