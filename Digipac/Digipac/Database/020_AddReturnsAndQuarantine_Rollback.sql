-- REVERSIÓN de 20261127043726_AddReturnsAndQuarantine (vuelve a 20261127001022).
-- DESTRUCTIVO para lo nuevo de la Etapa 5: elimina CUARENTENA (lo pendiente de revisar se pierde: revisarlo antes),
-- DEVOLUCIONESPROVEEDOR con sus partidas y aplicaciones, y las columnas ReasonCode / Condition / QuarantinedQuantity.
-- NO se tocan: kárdex (las salidas SupplierReturn quedan; el código anterior las muestra como tipo 12), existencias,
-- saldos de facturas ya compensados, movimientos de tesorería ni pólizas POLIZASCONTABLES con SourceType = 'SupplierReturn'.
-- Respaldar la base antes (COPY_ONLY). Idempotente.
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261127043726_AddReturnsAndQuarantine')
BEGIN
    IF OBJECT_ID(N'APLICACIONESDEVOLUCIONPROVEEDOR', N'U') IS NOT NULL DROP TABLE [APLICACIONESDEVOLUCIONPROVEEDOR];
    IF OBJECT_ID(N'PARTIDASDEVOLUCIONPROVEEDOR', N'U') IS NOT NULL DROP TABLE [PARTIDASDEVOLUCIONPROVEEDOR];
    IF OBJECT_ID(N'DEVOLUCIONESPROVEEDOR', N'U') IS NOT NULL DROP TABLE [DEVOLUCIONESPROVEEDOR];
    IF OBJECT_ID(N'CUARENTENA', N'U') IS NOT NULL DROP TABLE [CUARENTENA];

    DECLARE @columns TABLE ([TableName] sysname, [ColumnName] sysname);
    INSERT INTO @columns VALUES (N'PARTIDASDEVOLUCION', N'Condition'), (N'PARTIDASDEVOLUCION', N'QuarantinedQuantity'), (N'DEVOLUCIONESVENTA', N'ReasonCode');
    DECLARE @table sysname, @column sysname, @default sysname, @sql nvarchar(max);
    DECLARE pending CURSOR LOCAL FAST_FORWARD FOR SELECT [TableName], [ColumnName] FROM @columns;
    OPEN pending;
    FETCH NEXT FROM pending INTO @table, @column;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @default = (SELECT dc.[name] FROM sys.default_constraints dc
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

    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261127043726_AddReturnsAndQuarantine';
END;

COMMIT;
GO

SELECT (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'CUARENTENA', N'DEVOLUCIONESPROVEEDOR', N'PARTIDASDEVOLUCIONPROVEEDOR', N'APLICACIONESDEVOLUCIONPROVEEDOR')) AS [TablasRestantes],
       (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'PARTIDASDEVOLUCION') AND [name] IN (N'Condition', N'QuarantinedQuantity')) AS [ColumnasPartida],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261127043726_AddReturnsAndQuarantine') AS [Registrada];
GO
