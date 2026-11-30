-- REVERSIÓN de 20261127001022_AddCashShifts (vuelve a 20261126193731).
-- DESTRUCTIVO para lo nuevo de la Etapa 4: elimina MOVIMIENTOSCAJA (ingresos y sangrías), ARQUEOSCAJA (conteos por
-- denominación) y las columnas de turno de CORTECAJA (cajero, fondo, esperado, declarados, diferencias, aprobación).
-- Los turnos ya registrados quedan como cortes «sucursal/día» con sus cobros; los que esperaban aprobación
-- ('PendingApproval', que el código anterior no conoce) se marcan como cerrados ('Closed') antes de quitar columnas.
-- NO se tocan: cobros (SalesPayments), pólizas ni movimientos de tesorería de las sangrías (quedan como depósitos).
-- Respaldar la base antes (COPY_ONLY). Idempotente.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 019_AddCashShifts_Rollback.sql
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261127001022_AddCashShifts')
BEGIN
    UPDATE [CORTECAJA] SET [Status] = N'Closed' WHERE [Status] = N'PendingApproval';

    IF EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'UX_CORTECAJA_CashierOpen' AND [object_id] = OBJECT_ID(N'CORTECAJA'))
        DROP INDEX [UX_CORTECAJA_CashierOpen] ON [CORTECAJA];
    IF OBJECT_ID(N'MOVIMIENTOSCAJA', N'U') IS NOT NULL DROP TABLE [MOVIMIENTOSCAJA];
    IF OBJECT_ID(N'ARQUEOSCAJA', N'U') IS NOT NULL DROP TABLE [ARQUEOSCAJA];

    DECLARE @columns TABLE ([ColumnName] sysname);
    INSERT INTO @columns VALUES (N'ApprovedAtUtc'), (N'ApprovedByUserId'), (N'CardDifference'), (N'CashierUserId'), (N'DeclaredCard'),
        (N'DeclaredTransfer'), (N'DifferenceReason'), (N'ExpectedCash'), (N'OpenedByUserId'), (N'OpeningFloat'), (N'TransferDifference');

    DECLARE @column sysname, @default sysname, @sql nvarchar(max);
    DECLARE pending CURSOR LOCAL FAST_FORWARD FOR SELECT [ColumnName] FROM @columns;
    OPEN pending;
    FETCH NEXT FROM pending INTO @column;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @default = (
            SELECT dc.[name] FROM sys.default_constraints dc
            JOIN sys.columns c ON c.[object_id] = dc.parent_object_id AND c.column_id = dc.parent_column_id
            WHERE dc.parent_object_id = OBJECT_ID(N'CORTECAJA') AND c.[name] = @column);
        IF @default IS NOT NULL
        BEGIN
            SET @sql = N'ALTER TABLE [CORTECAJA] DROP CONSTRAINT ' + QUOTENAME(@default) + N';';
            EXEC (@sql);
        END;

        IF COL_LENGTH(N'CORTECAJA', @column) IS NOT NULL
        BEGIN
            SET @sql = N'ALTER TABLE [CORTECAJA] DROP COLUMN ' + QUOTENAME(@column) + N';';
            EXEC (@sql);
        END;

        FETCH NEXT FROM pending INTO @column;
    END;
    CLOSE pending;
    DEALLOCATE pending;

    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261127001022_AddCashShifts';
END;

COMMIT;
GO

-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'MOVIMIENTOSCAJA', N'ARQUEOSCAJA')) AS [TablasRestantes],
       (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'CORTECAJA') AND [name] IN (N'CashierUserId', N'OpeningFloat', N'ExpectedCash')) AS [ColumnasCorte],
       (SELECT COUNT(*) FROM [CORTECAJA]) AS [Cortes],
       (SELECT COUNT(*) FROM [CORTECAJA] WHERE [Status] NOT IN (N'Open', N'Closed')) AS [EstatusDesconocidos],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261127001022_AddCashShifts') AS [Registrada];
GO
