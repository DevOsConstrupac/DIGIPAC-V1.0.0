using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddMaterialHolds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "APARTADOS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: false),
                    DeliveryOrderId = table.Column<int>(type: "int", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    WarehouseTransferId = table.Column<int>(type: "int", nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    CountedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ResponsibleUserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DocumentFolio = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FolioPrefix = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HeldAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReadyAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_APARTADOS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_APARTADOS_DELIVERYORDER_DeliveryOrderId",
                        column: x => x.DeliveryOrderId,
                        principalTable: "DELIVERYORDER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_APARTADOS_MATERIALS_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "MATERIALS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_APARTADOS_WAREHOUSES_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "WAREHOUSES",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_APARTADOS_WarehouseTransfers_WarehouseTransferId",
                        column: x => x.WarehouseTransferId,
                        principalTable: "WarehouseTransfers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "APARTADOSHISTORIAL",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaterialHoldId = table.Column<int>(type: "int", nullable: false),
                    FromStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ToStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_APARTADOSHISTORIAL", x => x.Id);
                    table.ForeignKey(
                        name: "FK_APARTADOSHISTORIAL_APARTADOS_MaterialHoldId",
                        column: x => x.MaterialHoldId,
                        principalTable: "APARTADOS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_APARTADOS_DeliveryOrderId_WarehouseId_MaterialId",
                table: "APARTADOS",
                columns: new[] { "DeliveryOrderId", "WarehouseId", "MaterialId" });

            migrationBuilder.CreateIndex(
                name: "IX_APARTADOS_DocumentFolio",
                table: "APARTADOS",
                column: "DocumentFolio");

            migrationBuilder.CreateIndex(
                name: "IX_APARTADOS_MaterialId",
                table: "APARTADOS",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_APARTADOS_WarehouseId_Status",
                table: "APARTADOS",
                columns: new[] { "WarehouseId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_APARTADOS_WarehouseTransferId",
                table: "APARTADOS",
                column: "WarehouseTransferId");

            migrationBuilder.CreateIndex(
                name: "IX_APARTADOSHISTORIAL_MaterialHoldId_CreatedAtUtc",
                table: "APARTADOSHISTORIAL",
                columns: new[] { "MaterialHoldId", "CreatedAtUtc" });

            migrationBuilder.Sql(BackfillOpenHolds);
        }

        /// <summary>
        /// Un apartado «Por apartar» por cada pedido × almacén × material con reserva vigente en el kárdex (misma regla que
        /// MaterialHoldSynchronizer). Origen Transfer si hay un traspaso activo del pedido saliendo de ese almacén
        /// (WarehouseTransfers.Status 1/2/3 = Requested/Approved/InTransit). Solo inserta; no toca el kárdex ni existencias.
        /// </summary>
        internal const string BackfillOpenHolds = """
            ;WITH ledger AS (
                SELECT TRY_CAST(m.[ReferenceId] AS int) AS [OrderId], m.[WarehouseId], m.[MaterialId],
                       SUM(CASE WHEN m.[MovementType] = N'SaleReservation' THEN ABS(m.[Quantity]) ELSE -ABS(m.[Quantity]) END) AS [Pending]
                FROM [INVENTORYMOVEMENTS] m
                WHERE m.[ReferenceType] = N'DeliveryOrder'
                  AND m.[MovementType] IN (N'SaleReservation', N'ReservationRelease', N'SaleDispatch')
                GROUP BY TRY_CAST(m.[ReferenceId] AS int), m.[WarehouseId], m.[MaterialId]
            )
            INSERT INTO [APARTADOS] ([WarehouseId], [MaterialId], [DeliveryOrderId], [Source], [WarehouseTransferId], [Quantity],
                                     [Status], [Notes], [DocumentFolio], [FolioPrefix], [CreatedAtUtc], [UpdatedAtUtc])
            SELECT l.[WarehouseId], l.[MaterialId], l.[OrderId],
                   CASE WHEN t.[Id] IS NULL THEN N'Sale' ELSE N'Transfer' END, t.[Id], l.[Pending], N'Pending',
                   N'Generado por la migración 008 a partir de la reserva vigente',
                   CASE
                       WHEN o.[ExternalFolio] IS NULL OR o.[ExternalFolio] LIKE N'TMP-%' THEN NULL
                       WHEN v.[Pos] > 0 AND (v.[Pos] = 1 OR SUBSTRING(o.[ExternalFolio], v.[Pos] - 1, 1) = N'-')
                            AND CHARINDEX(N'-', o.[ExternalFolio], v.[Pos] + 6) > 0
                           THEN LEFT(o.[ExternalFolio], CHARINDEX(N'-', o.[ExternalFolio], v.[Pos] + 6) - 1)
                       ELSE LEFT(o.[ExternalFolio], 100) END,
                   w.[FolioPrefix], SYSUTCDATETIME(), SYSUTCDATETIME()
            FROM ledger l
            INNER JOIN [DELIVERYORDER] o ON o.[Id] = l.[OrderId]
            INNER JOIN [WAREHOUSES] w ON w.[Id] = l.[WarehouseId]
            CROSS APPLY (SELECT CHARINDEX(N'VENTA-', ISNULL(o.[ExternalFolio], N'')) AS [Pos]) v
            OUTER APPLY (
                SELECT TOP (1) tr.[Id] FROM [WarehouseTransfers] tr
                WHERE tr.[DeliveryOrderId] = l.[OrderId] AND tr.[SourceWarehouseId] = l.[WarehouseId] AND tr.[Status] IN (1, 2, 3)
                ORDER BY tr.[Id] DESC) t
            WHERE l.[OrderId] IS NOT NULL AND l.[Pending] > 0
              AND NOT EXISTS (SELECT 1 FROM [APARTADOS] h
                              WHERE h.[DeliveryOrderId] = l.[OrderId] AND h.[WarehouseId] = l.[WarehouseId] AND h.[MaterialId] = l.[MaterialId]);

            INSERT INTO [APARTADOSHISTORIAL] ([MaterialHoldId], [FromStatus], [ToStatus], [Quantity], [Location], [UserId], [Notes], [CreatedAtUtc])
            SELECT h.[Id], NULL, N'Pending', h.[Quantity], NULL, N'migracion-008', h.[Notes], h.[CreatedAtUtc]
            FROM [APARTADOS] h
            WHERE NOT EXISTS (SELECT 1 FROM [APARTADOSHISTORIAL] e WHERE e.[MaterialHoldId] = h.[Id]);
            """;

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "APARTADOSHISTORIAL");

            migrationBuilder.DropTable(
                name: "APARTADOS");
        }
    }
}
