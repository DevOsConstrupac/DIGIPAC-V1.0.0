using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LOGAPI_CON.Migrations
{
    /// <inheritdoc />
    public partial class AddWarehouseScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "WarehouseId",
                table: "VEHICLES",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WarehouseId",
                table: "AUTHUSERS",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_VEHICLES_WarehouseId",
                table: "VEHICLES",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_AUTHUSERS_WarehouseId",
                table: "AUTHUSERS",
                column: "WarehouseId");

            migrationBuilder.AddForeignKey(
                name: "FK_AUTHUSERS_WAREHOUSES_WarehouseId",
                table: "AUTHUSERS",
                column: "WarehouseId",
                principalTable: "WAREHOUSES",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_VEHICLES_WAREHOUSES_WarehouseId",
                table: "VEHICLES",
                column: "WarehouseId",
                principalTable: "WAREHOUSES",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AUTHUSERS_WAREHOUSES_WarehouseId",
                table: "AUTHUSERS");

            migrationBuilder.DropForeignKey(
                name: "FK_VEHICLES_WAREHOUSES_WarehouseId",
                table: "VEHICLES");

            migrationBuilder.DropIndex(
                name: "IX_VEHICLES_WarehouseId",
                table: "VEHICLES");

            migrationBuilder.DropIndex(
                name: "IX_AUTHUSERS_WarehouseId",
                table: "AUTHUSERS");

            migrationBuilder.DropColumn(
                name: "WarehouseId",
                table: "VEHICLES");

            migrationBuilder.DropColumn(
                name: "WarehouseId",
                table: "AUTHUSERS");
        }
    }
}
