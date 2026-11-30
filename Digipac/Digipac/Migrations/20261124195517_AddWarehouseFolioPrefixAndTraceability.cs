using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Digipac.Migrations
{
    /// <inheritdoc />
    public partial class AddWarehouseFolioPrefixAndTraceability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FolioPrefix",
                table: "WAREHOUSES",
                type: "nvarchar(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FolioPrefix",
                table: "LOADS",
                type: "nvarchar(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DocumentFolio",
                table: "INVENTORYMOVEMENTS",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WarehousePrefix",
                table: "INVENTORYMOVEMENTS",
                type: "nvarchar(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FolioPrefix",
                table: "DEVOLUCIONESVENTA",
                type: "nvarchar(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FolioPrefix",
                table: "COTIZACIONES",
                type: "nvarchar(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WAREHOUSES_FolioPrefix",
                table: "WAREHOUSES",
                column: "FolioPrefix",
                unique: true,
                filter: "[FolioPrefix] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_INVENTORYMOVEMENTS_DocumentFolio",
                table: "INVENTORYMOVEMENTS",
                column: "DocumentFolio");

            migrationBuilder.Sql(BackfillWarehousePrefixes);
            migrationBuilder.Sql(BackfillMovementTraceability);
        }

        /// <summary>
        /// Prefijo sugerido para cada almacén existente, con el mismo orden que <c>Folios.Candidates</c>:
        /// primeras 3 letras/dígitos de la clave (MER), luego MER2…MER9, MERA…MERZ, MER10…MER99.
        /// Se revisa y ajusta desde Almacenes antes de operar.
        /// </summary>
        internal const string BackfillWarehousePrefixes = """
            DECLARE @Id int, @Code nvarchar(50), @Base nvarchar(5), @Candidate nvarchar(5), @Ch nchar(1), @I int, @N int;
            DECLARE warehouses CURSOR LOCAL FAST_FORWARD FOR
                SELECT [Id], UPPER([Code]) FROM [WAREHOUSES] WHERE [FolioPrefix] IS NULL ORDER BY [Id];
            OPEN warehouses;
            FETCH NEXT FROM warehouses INTO @Id, @Code;
            WHILE @@FETCH_STATUS = 0
            BEGIN
                SET @Base = N''; SET @I = 1;
                WHILE @I <= LEN(@Code) AND LEN(@Base) < 3
                BEGIN
                    SET @Ch = SUBSTRING(@Code, @I, 1);
                    IF @Ch LIKE N'[A-Z]' COLLATE Latin1_General_BIN OR (@Ch LIKE N'[0-9]' COLLATE Latin1_General_BIN AND LEN(@Base) > 0)
                        SET @Base = @Base + @Ch;
                    SET @I = @I + 1;
                END;
                WHILE LEN(@Base) < 2 SET @Base = @Base + N'X';

                SET @Candidate = @Base; SET @N = 1;
                WHILE EXISTS (SELECT 1 FROM [WAREHOUSES] WHERE [FolioPrefix] = @Candidate) AND @N < 125
                BEGIN
                    SET @N = @N + 1;
                    SET @Candidate = CASE
                        WHEN @N <= 9 THEN @Base + CAST(@N AS nvarchar(2))
                        WHEN @N <= 35 THEN @Base + NCHAR(65 + @N - 10)
                        ELSE @Base + CAST(@N - 26 AS nvarchar(3)) END;
                END;

                IF NOT EXISTS (SELECT 1 FROM [WAREHOUSES] WHERE [FolioPrefix] = @Candidate)
                    UPDATE [WAREHOUSES] SET [FolioPrefix] = @Candidate WHERE [Id] = @Id;

                FETCH NEXT FROM warehouses INTO @Id, @Code;
            END;
            CLOSE warehouses;
            DEALLOCATE warehouses;
            """;

        /// <summary>
        /// Kárdex histórico: prefijo del almacén y folio del documento origen (venta base, compra, traspaso). Solo llena
        /// columnas nuevas; no modifica cantidades, saldos ni los folios ya emitidos de los documentos.
        /// </summary>
        internal const string BackfillMovementTraceability = """
            UPDATE m SET [WarehousePrefix] = w.[FolioPrefix]
            FROM [INVENTORYMOVEMENTS] m INNER JOIN [WAREHOUSES] w ON w.[Id] = m.[WarehouseId]
            WHERE m.[WarehousePrefix] IS NULL AND w.[FolioPrefix] IS NOT NULL;

            UPDATE m SET [DocumentFolio] = LEFT(p.[Folio], 100)
            FROM [INVENTORYMOVEMENTS] m INNER JOIN [PURCHASEORDERS] p
                ON m.[ReferenceType] = N'PurchaseOrder' AND m.[ReferenceId] = CAST(p.[Id] AS nvarchar(100))
            WHERE m.[DocumentFolio] IS NULL AND p.[Folio] NOT LIKE N'TMP-%';

            UPDATE m SET [DocumentFolio] = LEFT(t.[Folio], 100)
            FROM [INVENTORYMOVEMENTS] m INNER JOIN [WarehouseTransfers] t
                ON m.[ReferenceType] = N'WarehouseTransfer' AND m.[ReferenceId] = CAST(t.[Id] AS nvarchar(100))
            WHERE m.[DocumentFolio] IS NULL;

            UPDATE m SET [DocumentFolio] = CASE
                    WHEN o.[ExternalFolio] LIKE N'VENTA-%' AND CHARINDEX(N'-', o.[ExternalFolio], 7) > 0
                        THEN LEFT(o.[ExternalFolio], CHARINDEX(N'-', o.[ExternalFolio], 7) - 1)
                    ELSE LEFT(o.[ExternalFolio], 100) END
            FROM [INVENTORYMOVEMENTS] m INNER JOIN [DELIVERYORDER] o
                ON m.[ReferenceType] = N'DeliveryOrder' AND m.[ReferenceId] = CAST(o.[Id] AS nvarchar(100))
            WHERE m.[DocumentFolio] IS NULL AND o.[ExternalFolio] IS NOT NULL AND o.[ExternalFolio] NOT LIKE N'TMP-%';
            """;

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WAREHOUSES_FolioPrefix",
                table: "WAREHOUSES");

            migrationBuilder.DropIndex(
                name: "IX_INVENTORYMOVEMENTS_DocumentFolio",
                table: "INVENTORYMOVEMENTS");

            migrationBuilder.DropColumn(
                name: "FolioPrefix",
                table: "WAREHOUSES");

            migrationBuilder.DropColumn(
                name: "FolioPrefix",
                table: "LOADS");

            migrationBuilder.DropColumn(
                name: "DocumentFolio",
                table: "INVENTORYMOVEMENTS");

            migrationBuilder.DropColumn(
                name: "WarehousePrefix",
                table: "INVENTORYMOVEMENTS");

            migrationBuilder.DropColumn(
                name: "FolioPrefix",
                table: "DEVOLUCIONESVENTA");

            migrationBuilder.DropColumn(
                name: "FolioPrefix",
                table: "COTIZACIONES");
        }
    }
}
