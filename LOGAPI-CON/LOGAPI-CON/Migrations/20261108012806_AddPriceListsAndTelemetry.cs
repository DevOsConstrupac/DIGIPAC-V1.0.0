using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LOGAPI_CON.Migrations
{
    /// <inheritdoc />
    public partial class AddPriceListsAndTelemetry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GpsDeviceId",
                table: "VEHICLES",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PRICELISTS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: true),
                    CustomerId = table.Column<int>(type: "int", nullable: true),
                    SeasonName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ValidFrom = table.Column<DateTime>(type: "date", nullable: true),
                    ValidTo = table.Column<DateTime>(type: "date", nullable: true),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PRICELISTS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PRICELISTS_CUSTOMERS_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "CUSTOMERS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PRICELISTS_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VEHICLEPOSITIONS",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VehicleId = table.Column<int>(type: "int", nullable: false),
                    LoadId = table.Column<int>(type: "int", nullable: true),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    SpeedKmh = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    HeadingDegrees = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    AccuracyMeters = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DeviceId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RecordedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VEHICLEPOSITIONS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VEHICLEPOSITIONS_VEHICLES_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "VEHICLES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PRICELISTITEMS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PriceListId = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    MinQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PRICELISTITEMS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PRICELISTITEMS_MATERIALS_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "MATERIALS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PRICELISTITEMS_PRICELISTS_PriceListId",
                        column: x => x.PriceListId,
                        principalTable: "PRICELISTS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VEHICLES_GpsDeviceId",
                table: "VEHICLES",
                column: "GpsDeviceId",
                unique: true,
                filter: "[GpsDeviceId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PRICELISTITEMS_MaterialId",
                table: "PRICELISTITEMS",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_PRICELISTITEMS_PriceListId_MaterialId_MinQuantity",
                table: "PRICELISTITEMS",
                columns: new[] { "PriceListId", "MaterialId", "MinQuantity" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PRICELISTS_Code",
                table: "PRICELISTS",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PRICELISTS_CustomerId",
                table: "PRICELISTS",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_PRICELISTS_IsActive_ValidFrom_ValidTo",
                table: "PRICELISTS",
                columns: new[] { "IsActive", "ValidFrom", "ValidTo" });

            migrationBuilder.CreateIndex(
                name: "IX_PRICELISTS_WarehouseId",
                table: "PRICELISTS",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_VEHICLEPOSITIONS_LoadId",
                table: "VEHICLEPOSITIONS",
                column: "LoadId");

            migrationBuilder.CreateIndex(
                name: "IX_VEHICLEPOSITIONS_VehicleId_RecordedAtUtc",
                table: "VEHICLEPOSITIONS",
                columns: new[] { "VehicleId", "RecordedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PRICELISTITEMS");

            migrationBuilder.DropTable(
                name: "VEHICLEPOSITIONS");

            migrationBuilder.DropTable(
                name: "PRICELISTS");

            migrationBuilder.DropIndex(
                name: "IX_VEHICLES_GpsDeviceId",
                table: "VEHICLES");

            migrationBuilder.DropColumn(
                name: "GpsDeviceId",
                table: "VEHICLES");
        }
    }
}
