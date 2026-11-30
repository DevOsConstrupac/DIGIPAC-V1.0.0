using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddDepartmentsAndSupplyReplenishment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId",
                table: "EXISTENCIASINSUMOS");

            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "MOVIMIENTOSINSUMOS",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OfficeSupplyRequestId",
                table: "MOVIMIENTOSINSUMOS",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "EXISTENCIASINSUMOS",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ReorderPoint",
                table: "EXISTENCIASINSUMOS",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TargetQuantity",
                table: "EXISTENCIASINSUMOS",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "DEPARTAMENTOS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    ManagerUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DEPARTAMENTOS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DEPARTAMENTOS_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SOLICITUDESINSUMOS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequestedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DecidedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DecidedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecisionNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FulfilledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FolioPrefix = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SOLICITUDESINSUMOS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SOLICITUDESINSUMOS_DEPARTAMENTOS_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "DEPARTAMENTOS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SOLICITUDESINSUMOS_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PARTIDASSOLICITUDINSUMOS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OfficeSupplyRequestId = table.Column<int>(type: "int", nullable: false),
                    OfficeSupplyId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    FulfilledQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PARTIDASSOLICITUDINSUMOS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PARTIDASSOLICITUDINSUMOS_INSUMOSOFICINA_OfficeSupplyId",
                        column: x => x.OfficeSupplyId,
                        principalTable: "INSUMOSOFICINA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PARTIDASSOLICITUDINSUMOS_SOLICITUDESINSUMOS_OfficeSupplyRequestId",
                        column: x => x.OfficeSupplyRequestId,
                        principalTable: "SOLICITUDESINSUMOS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMIENTOSINSUMOS_DepartmentId_CreatedAtUtc",
                table: "MOVIMIENTOSINSUMOS",
                columns: new[] { "DepartmentId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_EXISTENCIASINSUMOS_DepartmentId",
                table: "EXISTENCIASINSUMOS",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId",
                table: "EXISTENCIASINSUMOS",
                columns: new[] { "OfficeSupplyId", "WarehouseId" },
                unique: true,
                filter: "[DepartmentId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId_DepartmentId",
                table: "EXISTENCIASINSUMOS",
                columns: new[] { "OfficeSupplyId", "WarehouseId", "DepartmentId" },
                unique: true,
                filter: "[DepartmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DEPARTAMENTOS_ManagerUserId",
                table: "DEPARTAMENTOS",
                column: "ManagerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DEPARTAMENTOS_WarehouseId_Code",
                table: "DEPARTAMENTOS",
                columns: new[] { "WarehouseId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASSOLICITUDINSUMOS_OfficeSupplyId",
                table: "PARTIDASSOLICITUDINSUMOS",
                column: "OfficeSupplyId");

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASSOLICITUDINSUMOS_OfficeSupplyRequestId",
                table: "PARTIDASSOLICITUDINSUMOS",
                column: "OfficeSupplyRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_SOLICITUDESINSUMOS_DepartmentId_Status",
                table: "SOLICITUDESINSUMOS",
                columns: new[] { "DepartmentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SOLICITUDESINSUMOS_WarehouseId_Status",
                table: "SOLICITUDESINSUMOS",
                columns: new[] { "WarehouseId", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_EXISTENCIASINSUMOS_DEPARTAMENTOS_DepartmentId",
                table: "EXISTENCIASINSUMOS",
                column: "DepartmentId",
                principalTable: "DEPARTAMENTOS",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MOVIMIENTOSINSUMOS_DEPARTAMENTOS_DepartmentId",
                table: "MOVIMIENTOSINSUMOS",
                column: "DepartmentId",
                principalTable: "DEPARTAMENTOS",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EXISTENCIASINSUMOS_DEPARTAMENTOS_DepartmentId",
                table: "EXISTENCIASINSUMOS");

            migrationBuilder.DropForeignKey(
                name: "FK_MOVIMIENTOSINSUMOS_DEPARTAMENTOS_DepartmentId",
                table: "MOVIMIENTOSINSUMOS");

            migrationBuilder.DropTable(
                name: "PARTIDASSOLICITUDINSUMOS");

            migrationBuilder.DropTable(
                name: "SOLICITUDESINSUMOS");

            migrationBuilder.DropTable(
                name: "DEPARTAMENTOS");

            migrationBuilder.DropIndex(
                name: "IX_MOVIMIENTOSINSUMOS_DepartmentId_CreatedAtUtc",
                table: "MOVIMIENTOSINSUMOS");

            migrationBuilder.DropIndex(
                name: "IX_EXISTENCIASINSUMOS_DepartmentId",
                table: "EXISTENCIASINSUMOS");

            migrationBuilder.DropIndex(
                name: "IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId",
                table: "EXISTENCIASINSUMOS");

            migrationBuilder.DropIndex(
                name: "IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId_DepartmentId",
                table: "EXISTENCIASINSUMOS");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "MOVIMIENTOSINSUMOS");

            migrationBuilder.DropColumn(
                name: "OfficeSupplyRequestId",
                table: "MOVIMIENTOSINSUMOS");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "EXISTENCIASINSUMOS");

            migrationBuilder.DropColumn(
                name: "ReorderPoint",
                table: "EXISTENCIASINSUMOS");

            migrationBuilder.DropColumn(
                name: "TargetQuantity",
                table: "EXISTENCIASINSUMOS");

            migrationBuilder.CreateIndex(
                name: "IX_EXISTENCIASINSUMOS_OfficeSupplyId_WarehouseId",
                table: "EXISTENCIASINSUMOS",
                columns: new[] { "OfficeSupplyId", "WarehouseId" },
                unique: true);
        }
    }
}
