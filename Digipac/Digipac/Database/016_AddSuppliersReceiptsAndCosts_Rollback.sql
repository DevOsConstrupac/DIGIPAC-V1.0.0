-- REVERSIÓN de 20261126035516_AddSuppliersReceiptsAndCosts (vuelve a 20261126002121).
-- DESTRUCTIVO para lo nuevo de la Etapa 1 de compras: elimina RECEPCIONESCOMPRA / PARTIDASRECEPCION (documentos REC,
-- rechazos, costos reales e historial de costos), los datos fiscales/bancarios/de crédito capturados en SUPPLIERS y la
-- moneda/tipo de cambio de PURCHASEORDERS (las OC en USD quedarían leídas como MXN: revisarlas antes).
-- NO se tocan: el kárdex (INVENTORYMOVEMENTS), existencias, cantidades recibidas de las OC ni las pólizas
-- POLIZASCONTABLES con SourceType = 'PurchaseReceipt' (quedan como constancia; su SourceId apuntaba al REC eliminado).
-- Respaldar la base antes (COPY_ONLY). Idempotente.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 016_AddSuppliersReceiptsAndCosts_Rollback.sql
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126035516_AddSuppliersReceiptsAndCosts')
BEGIN
    IF OBJECT_ID(N'PARTIDASRECEPCION', N'U') IS NOT NULL DROP TABLE [PARTIDASRECEPCION];
    IF OBJECT_ID(N'RECEPCIONESCOMPRA', N'U') IS NOT NULL DROP TABLE [RECEPCIONESCOMPRA];

    -- Columnas a retirar (tabla, columna). Los valores por omisión pueden tener nombre (este script) o venir
    -- autogenerados (migración EF): se buscan por columna.
    DECLARE @columns TABLE ([TableName] sysname, [ColumnName] sysname);
    INSERT INTO @columns VALUES
        (N'SUPPLIERS', N'Address'), (N'SUPPLIERS', N'BankAccount'), (N'SUPPLIERS', N'BankName'), (N'SUPPLIERS', N'Category'),
        (N'SUPPLIERS', N'Country'), (N'SUPPLIERS', N'CreditDays'), (N'SUPPLIERS', N'CreditLimit'),
        (N'SUPPLIERS', N'DeactivationReason'), (N'SUPPLIERS', N'DefaultCurrency'), (N'SUPPLIERS', N'FiscalRegime'),
        (N'SUPPLIERS', N'IsForeign'), (N'SUPPLIERS', N'Notes'), (N'SUPPLIERS', N'PostalCode'), (N'SUPPLIERS', N'TradeName'),
        (N'SUPPLIERS', N'UpdatedAtUtc'), (N'SUPPLIERS', N'UpdatedByUserId'),
        (N'PURCHASEORDERS', N'Currency'), (N'PURCHASEORDERS', N'ExchangeRate');

    DECLARE @table sysname, @column sysname, @default sysname, @sql nvarchar(max);
    DECLARE pending CURSOR LOCAL FAST_FORWARD FOR SELECT [TableName], [ColumnName] FROM @columns;
    OPEN pending;
    FETCH NEXT FROM pending INTO @table, @column;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @default = (
            SELECT dc.[name] FROM sys.default_constraints dc
            JOIN sys.columns c ON c.[object_id] = dc.parent_object_id AND c.column_id = dc.parent_column_id
            WHERE dc.parent_object_id = OBJECT_ID(@table) AND c.[name] = @column);
        IF @default IS NOT NULL
        BEGIN
            SET @sql = N'ALTER TABLE ' + QUOTENAME(@table) + N' DROP CONSTRAINT ' + QUOTENAME(@default) + N';';
            EXEC (@sql);
        END;

        IF COL_LENGTH(@table, @column) IS NOT NULL
        BEGIN
            SET @sql = N'ALTER TABLE ' + QUOTENAME(@table) + N' DROP COLUMN ' + QUOTENAME(@column) + N';';
            EXEC (@sql);
        END;

        FETCH NEXT FROM pending INTO @table, @column;
    END;
    CLOSE pending;
    DEALLOCATE pending;

    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126035516_AddSuppliersReceiptsAndCosts';
END;

COMMIT;
GO

-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'RECEPCIONESCOMPRA', N'PARTIDASRECEPCION')) AS [TablasRestantes],
       (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'SUPPLIERS') AND [name] IN (N'Country', N'BankAccount', N'DefaultCurrency')) AS [ColumnasProveedor],
       (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'PURCHASEORDERS') AND [name] IN (N'Currency', N'ExchangeRate')) AS [ColumnasOC],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126035516_AddSuppliersReceiptsAndCosts') AS [Registrada];
GO
