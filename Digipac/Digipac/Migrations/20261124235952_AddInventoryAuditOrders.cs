using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryAuditOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ORDENESAUDITORIA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    MaterialGroup = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ScheduledDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AuditorUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StartedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SubmittedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ClosedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AdjustmentsApplied = table.Column<bool>(type: "bit", nullable: false),
                    ClosingNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReminderSentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OverdueNotifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FolioPrefix = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ORDENESAUDITORIA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ORDENESAUDITORIA_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PARTIDASAUDITORIA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InventoryAuditOrderId = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: true),
                    OfficeSupplyId = table.Column<int>(type: "int", nullable: true),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    ItemKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    UnitOfMeasure = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SystemQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    CountedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    CountedByUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CountedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FindingText = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FindingId = table.Column<int>(type: "int", nullable: true),
                    AdjustedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PARTIDASAUDITORIA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PARTIDASAUDITORIA_DEPARTAMENTOS_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "DEPARTAMENTOS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PARTIDASAUDITORIA_HALLAZGOS_FindingId",
                        column: x => x.FindingId,
                        principalTable: "HALLAZGOS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PARTIDASAUDITORIA_INSUMOSOFICINA_OfficeSupplyId",
                        column: x => x.OfficeSupplyId,
                        principalTable: "INSUMOSOFICINA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PARTIDASAUDITORIA_MATERIALS_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "MATERIALS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PARTIDASAUDITORIA_ORDENESAUDITORIA_InventoryAuditOrderId",
                        column: x => x.InventoryAuditOrderId,
                        principalTable: "ORDENESAUDITORIA",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ORDENESAUDITORIA_Status_ScheduledDate",
                table: "ORDENESAUDITORIA",
                columns: new[] { "Status", "ScheduledDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ORDENESAUDITORIA_WarehouseId_Status",
                table: "ORDENESAUDITORIA",
                columns: new[] { "WarehouseId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASAUDITORIA_DepartmentId",
                table: "PARTIDASAUDITORIA",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASAUDITORIA_FindingId",
                table: "PARTIDASAUDITORIA",
                column: "FindingId");

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASAUDITORIA_InventoryAuditOrderId",
                table: "PARTIDASAUDITORIA",
                column: "InventoryAuditOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASAUDITORIA_MaterialId",
                table: "PARTIDASAUDITORIA",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_PARTIDASAUDITORIA_OfficeSupplyId",
                table: "PARTIDASAUDITORIA",
                column: "OfficeSupplyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PARTIDASAUDITORIA");

            migrationBuilder.DropTable(
                name: "ORDENESAUDITORIA");
        }
    }
}
