-- Migración 20261124195517_AddWarehouseFolioPrefixAndTraceability (Etapa 1 · prefijo de almacén y trazabilidad).
-- Folios con prefijo de almacén {PREFIJO}-{TIPO}-{000000} (MER-VENTA-000123, MER-TR-000045, MER-OC-000010, MER-MOV-000981)
-- para identificar ventas, compras, traspasos, devoluciones, cotizaciones, cargas y movimientos de kárdex en auditoría.
--
-- SOLO ADITIVA: agrega columnas NULL e índices; no modifica cantidades, saldos ni folios ya emitidos.
--   WAREHOUSES.FolioPrefix             nvarchar(5) NULL, índice único filtrado (2–5, letra inicial, A–Z/0–9)
--   INVENTORYMOVEMENTS.WarehousePrefix nvarchar(5) NULL   prefijo congelado al momento del movimiento
--   INVENTORYMOVEMENTS.DocumentFolio   nvarchar(100) NULL folio del documento origen (índice)
--   COTIZACIONES / DEVOLUCIONESVENTA / LOADS.FolioPrefix nvarchar(5) NULL   prefijo congelado (solo documentos nuevos)
-- Relleno de datos:
--   * Prefijo sugerido para cada almacén existente (primeras 3 letras/dígitos de la clave; si se repite MER2…MER9,
--     MERA…MERZ, MER10…MER99). Revisar y ajustar en Almacenes / Sucursales antes de operar (consulta al final).
--   * Kárdex histórico: WarehousePrefix y DocumentFolio (venta base, OC/SOL/REQ, TR). Las cotizaciones, devoluciones y
--     cargas históricas NO reciben prefijo, para no cambiar su folio visible.
--
-- Estado (24/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre007.bak' WITH COPY_ONLY, INIT, CHECKSUM;
-- NO aplicar en LOGAPI_CON.
-- La migración EF hace lo mismo y la API la aplica al arrancar: en una base donde ya se corrió este script queda
-- registrada y EF no la repite.
-- Ejecución manual (QUOTED_IDENTIFIER ON, sqlcmd -I; -b detiene en el primer error y la transacción se revierte):
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/007_AddWarehouseFolioPrefixAndTraceability.sql
-- Lotes separados con GO: el relleno se compila cuando las columnas nuevas ya existen (evita Msg 207).
-- Idempotente: cada lote se omite si la migración ya está en __EFMigrationsHistory.
-- Requiere 20261123120000_AddCreditHistoryReviews aplicada. Reversión: 007_AddWarehouseFolioPrefixAndTraceability_Rollback.sql.
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRANSACTION;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124195517_AddWarehouseFolioPrefixAndTraceability')
BEGIN
    ALTER TABLE [WAREHOUSES] ADD [FolioPrefix] nvarchar(5) NULL;
    ALTER TABLE [LOADS] ADD [FolioPrefix] nvarchar(5) NULL;
    ALTER TABLE [INVENTORYMOVEMENTS] ADD [DocumentFolio] nvarchar(100) NULL;
    ALTER TABLE [INVENTORYMOVEMENTS] ADD [WarehousePrefix] nvarchar(5) NULL;
    ALTER TABLE [DEVOLUCIONESVENTA] ADD [FolioPrefix] nvarchar(5) NULL;
    ALTER TABLE [COTIZACIONES] ADD [FolioPrefix] nvarchar(5) NULL;
END;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124195517_AddWarehouseFolioPrefixAndTraceability')
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_WAREHOUSES_FolioPrefix] ON [WAREHOUSES] ([FolioPrefix]) WHERE [FolioPrefix] IS NOT NULL');
    EXEC(N'CREATE INDEX [IX_INVENTORYMOVEMENTS_DocumentFolio] ON [INVENTORYMOVEMENTS] ([DocumentFolio])');
END;
GO

-- Prefijos sugeridos (mismo orden que Folios.Candidates en la API).
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124195517_AddWarehouseFolioPrefixAndTraceability')
BEGIN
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
END;
GO

-- Trazabilidad del kárdex histórico (solo columnas nuevas).
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261124195517_AddWarehouseFolioPrefixAndTraceability')
BEGIN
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

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261124195517_AddWarehouseFolioPrefixAndTraceability', N'10.0.12');
END;
GO

COMMIT;
GO

-- Revisión (solo lectura): prefijos asignados y cobertura del kárdex.
SELECT [Id], [Code], [Name], [Type], [FolioPrefix], [IsActive] FROM [WAREHOUSES] ORDER BY [Type], [Name];
SELECT COUNT(*) AS [Movimientos],
       SUM(CASE WHEN [WarehousePrefix] IS NOT NULL THEN 1 ELSE 0 END) AS [ConPrefijo],
       SUM(CASE WHEN [DocumentFolio] IS NOT NULL THEN 1 ELSE 0 END) AS [ConFolioDocumento]
FROM [INVENTORYMOVEMENTS];
GO
