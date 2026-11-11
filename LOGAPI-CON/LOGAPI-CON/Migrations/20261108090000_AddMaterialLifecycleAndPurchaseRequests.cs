using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LOGAPI_CON.Migrations
{
    /// <summary>
    /// Material obsoleto (baja lógica reversible) y flujo de solicitudes de compra:
    /// proveedor opcional en solicitudes, conversión SOL→OC y cancelación con motivo.
    /// Se aplica a mano (Database:ApplyMigrationsOnStartup = false).
    /// </summary>
    public partial class AddMaterialLifecycleAndPurchaseRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---- MATERIALS: obsoleto
            migrationBuilder.AddColumn<bool>(
                name: "IsObsolete",
                table: "MATERIALS",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ObsoletedAtUtc",
                table: "MATERIALS",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ObsoletedByUserId",
                table: "MATERIALS",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ObsoleteReason",
                table: "MATERIALS",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MATERIALS_IsObsolete",
                table: "MATERIALS",
                column: "IsObsolete");

            // ---- PURCHASEORDERS: proveedor opcional en solicitudes
            migrationBuilder.DropForeignKey(
                name: "FK_PURCHASEORDERS_SUPPLIERS_SupplierId",
                table: "PURCHASEORDERS");

            migrationBuilder.AlterColumn<int>(
                name: "SupplierId",
                table: "PURCHASEORDERS",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddForeignKey(
                name: "FK_PURCHASEORDERS_SUPPLIERS_SupplierId",
                table: "PURCHASEORDERS",
                column: "SupplierId",
                principalTable: "SUPPLIERS",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "PURCHASEORDERS",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequestFolio",
                table: "PURCHASEORDERS",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConvertedByUserId",
                table: "PURCHASEORDERS",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ConvertedAtUtc",
                table: "PURCHASEORDERS",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelledByUserId",
                table: "PURCHASEORDERS",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAtUtc",
                table: "PURCHASEORDERS",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                table: "PURCHASEORDERS",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_MATERIALS_IsObsolete", table: "MATERIALS");
            migrationBuilder.DropColumn(name: "IsObsolete", table: "MATERIALS");
            migrationBuilder.DropColumn(name: "ObsoletedAtUtc", table: "MATERIALS");
            migrationBuilder.DropColumn(name: "ObsoletedByUserId", table: "MATERIALS");
            migrationBuilder.DropColumn(name: "ObsoleteReason", table: "MATERIALS");

            migrationBuilder.DropColumn(name: "Notes", table: "PURCHASEORDERS");
            migrationBuilder.DropColumn(name: "RequestFolio", table: "PURCHASEORDERS");
            migrationBuilder.DropColumn(name: "ConvertedByUserId", table: "PURCHASEORDERS");
            migrationBuilder.DropColumn(name: "ConvertedAtUtc", table: "PURCHASEORDERS");
            migrationBuilder.DropColumn(name: "CancelledByUserId", table: "PURCHASEORDERS");
            migrationBuilder.DropColumn(name: "CancelledAtUtc", table: "PURCHASEORDERS");
            migrationBuilder.DropColumn(name: "CancellationReason", table: "PURCHASEORDERS");

            migrationBuilder.DropForeignKey(
                name: "FK_PURCHASEORDERS_SUPPLIERS_SupplierId",
                table: "PURCHASEORDERS");

            // Revertir exige que ninguna solicitud quede sin proveedor.
            migrationBuilder.AlterColumn<int>(
                name: "SupplierId",
                table: "PURCHASEORDERS",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_PURCHASEORDERS_SUPPLIERS_SupplierId",
                table: "PURCHASEORDERS",
                column: "SupplierId",
                principalTable: "SUPPLIERS",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
