-- REVERSIÓN de 20261126193731_AddTreasuryAndExpenses (vuelve a 20261126065823).
-- DESTRUCTIVO para lo nuevo de la Etapa 3: elimina CUENTASTESORERIA, MOVIMIENTOSTESORERIA (libro y saldos),
-- CATEGORIASGASTO, GASTOS (con su XML y la referencia a los comprobantes) y CONCILIACIONESTESORERIA, y la columna
-- PAGOSPROVEEDOR.TreasuryAccountId (los pagos conservan su cuenta en texto en SourceAccount).
-- NO se tocan: pagos a proveedor, facturas, conciliaciones de cobros (CONCILIACIONES), los archivos en
-- App_Data/expenses (borrarlos a mano si se desea) ni las pólizas POLIZASCONTABLES con SourceType = 'Expense',
-- 'Treasury' o 'TreasuryReversal' (quedan como constancia; revisarlas antes: sus documentos desaparecen).
-- Respaldar la base antes (COPY_ONLY). Idempotente.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 018_AddTreasuryAndExpenses_Rollback.sql
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126193731_AddTreasuryAndExpenses')
BEGIN
    IF OBJECT_ID(N'FK_PAGOSPROVEEDOR_CUENTASTESORERIA_TreasuryAccountId', N'F') IS NOT NULL
        ALTER TABLE [PAGOSPROVEEDOR] DROP CONSTRAINT [FK_PAGOSPROVEEDOR_CUENTASTESORERIA_TreasuryAccountId];
    IF EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'IX_PAGOSPROVEEDOR_TreasuryAccountId' AND [object_id] = OBJECT_ID(N'PAGOSPROVEEDOR'))
        DROP INDEX [IX_PAGOSPROVEEDOR_TreasuryAccountId] ON [PAGOSPROVEEDOR];
    IF COL_LENGTH(N'PAGOSPROVEEDOR', N'TreasuryAccountId') IS NOT NULL ALTER TABLE [PAGOSPROVEEDOR] DROP COLUMN [TreasuryAccountId];

    IF OBJECT_ID(N'CONCILIACIONESTESORERIA', N'U') IS NOT NULL DROP TABLE [CONCILIACIONESTESORERIA];
    IF OBJECT_ID(N'GASTOS', N'U') IS NOT NULL DROP TABLE [GASTOS];
    IF OBJECT_ID(N'MOVIMIENTOSTESORERIA', N'U') IS NOT NULL DROP TABLE [MOVIMIENTOSTESORERIA];
    IF OBJECT_ID(N'CATEGORIASGASTO', N'U') IS NOT NULL DROP TABLE [CATEGORIASGASTO];
    IF OBJECT_ID(N'CUENTASTESORERIA', N'U') IS NOT NULL DROP TABLE [CUENTASTESORERIA];

    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126193731_AddTreasuryAndExpenses';
END;

COMMIT;
GO

-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'CUENTASTESORERIA', N'MOVIMIENTOSTESORERIA', N'CATEGORIASGASTO', N'GASTOS',
            N'CONCILIACIONESTESORERIA')) AS [TablasRestantes],
       (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'PAGOSPROVEEDOR') AND [name] = N'TreasuryAccountId') AS [ColumnaPagos],
       (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'FACTURASPROVEEDOR', N'PAGOSPROVEEDOR')) AS [TablasEtapa2],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126193731_AddTreasuryAndExpenses') AS [Registrada];
GO
