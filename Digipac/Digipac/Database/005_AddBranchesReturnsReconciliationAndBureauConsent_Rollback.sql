-- REVERSIÓN de 20261119014513_AddBranchesReturnsReconciliationAndBureauConsent (vuelve a 20261117192609).
-- DESTRUCTIVO: elimina las tablas DEVOLUCIONESVENTA, PARTIDASDEVOLUCION, CONCILIACIONES, MOVIMIENTOSBANCARIOS,
-- CIERRESPERIODO y AUTORIZACIONESBURO y sus datos. Respaldar la base antes. Idempotente (solo actúa si la
-- migración está registrada). Generado con dotnet ef migrations script ... --idempotent (EF Core 10.0.12).
BEGIN TRANSACTION;
IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    ALTER TABLE [WAREHOUSES] DROP CONSTRAINT [FK_WAREHOUSES_WAREHOUSES_MainWarehouseId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DROP TABLE [AUTORIZACIONESBURO];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DROP TABLE [CIERRESPERIODO];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DROP TABLE [CONCILIACIONES];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DROP TABLE [PARTIDASDEVOLUCION];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DROP TABLE [MOVIMIENTOSBANCARIOS];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DROP TABLE [DEVOLUCIONESVENTA];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DROP INDEX [IX_WAREHOUSES_MainWarehouseId] ON [WAREHOUSES];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DROP INDEX [IX_FACTURASCFDI_IdempotencyKey] ON [FACTURASCFDI];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DROP INDEX [IX_FACTURASCFDI_SalesReturnId] ON [FACTURASCFDI];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[WAREHOUSES]') AND [c].[name] = N'InvoiceSerie');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [WAREHOUSES] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [WAREHOUSES] DROP COLUMN [InvoiceSerie];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[WAREHOUSES]') AND [c].[name] = N'MainWarehouseId');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [WAREHOUSES] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [WAREHOUSES] DROP COLUMN [MainWarehouseId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[SALESPAYMENTS]') AND [c].[name] = N'IsRefund');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [SALESPAYMENTS] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [SALESPAYMENTS] DROP COLUMN [IsRefund];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[FACTURASCFDI]') AND [c].[name] = N'IdempotencyKey');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [FACTURASCFDI] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [FACTURASCFDI] DROP COLUMN [IdempotencyKey];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[FACTURASCFDI]') AND [c].[name] = N'SalesReturnId');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [FACTURASCFDI] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [FACTURASCFDI] DROP COLUMN [SalesReturnId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[DELIVERYORDER]') AND [c].[name] = N'RefundedAmount');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [DELIVERYORDER] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [DELIVERYORDER] DROP COLUMN [RefundedAmount];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DECLARE @var6 nvarchar(max);
    SELECT @var6 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[DELIVERYORDER]') AND [c].[name] = N'ReturnedAmount');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [DELIVERYORDER] DROP CONSTRAINT ' + @var6 + ';');
    ALTER TABLE [DELIVERYORDER] DROP COLUMN [ReturnedAmount];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    DELETE FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent';
END;

COMMIT;
GO

