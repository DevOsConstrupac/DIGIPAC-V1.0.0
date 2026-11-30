-- Migración EF 20261119014513_AddBranchesReturnsReconciliationAndBureauConsent (sucursales, devoluciones,
-- notas de crédito, conciliación bancaria, cierres de periodo y autorizaciones de buró).
-- Generado con: dotnet ef migrations script 20261117192609_AddQuotesCustomerCreditAndOfficeSupplies
--               20261119014513_AddBranchesReturnsReconciliationAndBureauConsent --idempotent (EF Core 10.0.12)
-- Idempotente: cada bloque se omite si la migración ya está en __EFMigrationsHistory; una sola transacción.
-- Requiere la migración 20261117192609 aplicada. Ejecutar con QUOTED_IDENTIFIER ON (sqlcmd -I):
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -E -C -I -b -d LOGAPI_CON -i Database\005_AddBranchesReturnsReconciliationAndBureauConsent.sql
-- Verificado 2026-11-19 en una BD desechable: aplicar, re-aplicar (no-op), revertir y aplicar de nuevo.
-- Ver Documentation/ValidacionYPruebas.md §9.
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    ALTER TABLE [WAREHOUSES] ADD [InvoiceSerie] nvarchar(25) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    ALTER TABLE [WAREHOUSES] ADD [MainWarehouseId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    ALTER TABLE [SALESPAYMENTS] ADD [IsRefund] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    ALTER TABLE [FACTURASCFDI] ADD [IdempotencyKey] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    ALTER TABLE [FACTURASCFDI] ADD [SalesReturnId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [RefundedAmount] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    ALTER TABLE [DELIVERYORDER] ADD [ReturnedAmount] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE TABLE [AUTORIZACIONESBURO] (
        [Id] int NOT NULL IDENTITY,
        [CustomerId] int NOT NULL,
        [Reference] nvarchar(100) NOT NULL,
        [Channel] nvarchar(20) NOT NULL,
        [GrantedAtUtc] datetime2 NOT NULL,
        [CapturedByUserId] nvarchar(100) NOT NULL,
        [ExpiresAtUtc] datetime2 NOT NULL,
        [RevokedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_AUTORIZACIONESBURO] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AUTORIZACIONESBURO_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE TABLE [CIERRESPERIODO] (
        [Id] int NOT NULL IDENTITY,
        [Year] int NOT NULL,
        [Month] int NOT NULL,
        [ClosedAtUtc] datetime2 NOT NULL,
        [ClosedByUserId] nvarchar(100) NOT NULL,
        [ReconciledPayments] int NOT NULL,
        [ReconciledAmount] decimal(18,2) NOT NULL,
        [BankDifferences] decimal(18,2) NOT NULL,
        [Notes] nvarchar(500) NULL,
        CONSTRAINT [PK_CIERRESPERIODO] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE TABLE [DEVOLUCIONESVENTA] (
        [Id] int NOT NULL IDENTITY,
        [DeliveryOrderId] int NOT NULL,
        [WarehouseId] int NOT NULL,
        [CustomerId] int NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [IepsAmount] decimal(18,2) NOT NULL,
        [Total] decimal(18,2) NOT NULL,
        [AppliedToReceivable] decimal(18,2) NOT NULL,
        [RefundAmount] decimal(18,2) NOT NULL,
        [RefundMethod] nvarchar(30) NOT NULL,
        [RefundReference] nvarchar(60) NULL,
        [RefundPaymentId] int NULL,
        [CreditNoteInvoiceId] int NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] nvarchar(100) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_DEVOLUCIONESVENTA] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DEVOLUCIONESVENTA_DELIVERYORDER_DeliveryOrderId] FOREIGN KEY ([DeliveryOrderId]) REFERENCES [DELIVERYORDER] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DEVOLUCIONESVENTA_FACTURASCFDI_CreditNoteInvoiceId] FOREIGN KEY ([CreditNoteInvoiceId]) REFERENCES [FACTURASCFDI] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DEVOLUCIONESVENTA_SALESPAYMENTS_RefundPaymentId] FOREIGN KEY ([RefundPaymentId]) REFERENCES [SALESPAYMENTS] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE TABLE [MOVIMIENTOSBANCARIOS] (
        [Id] int NOT NULL IDENTITY,
        [BankAccount] nvarchar(40) NOT NULL,
        [PostedDate] datetime2 NOT NULL,
        [Description] nvarchar(300) NOT NULL,
        [Reference] nvarchar(100) NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Fingerprint] nvarchar(64) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Difference] decimal(18,2) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [ImportedAtUtc] datetime2 NOT NULL,
        [ImportedByUserId] nvarchar(100) NOT NULL,
        [MatchedAtUtc] datetime2 NULL,
        [MatchedByUserId] nvarchar(100) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_MOVIMIENTOSBANCARIOS] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE TABLE [PARTIDASDEVOLUCION] (
        [Id] int NOT NULL IDENTITY,
        [SalesReturnId] int NOT NULL,
        [SalesOrderLineId] int NOT NULL,
        [MaterialId] int NOT NULL,
        [WarehouseId] int NOT NULL,
        [SourceKey] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [UnitOfMeasure] nvarchar(50) NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [UnitPrice] decimal(18,4) NOT NULL,
        [TaxRate] decimal(5,2) NOT NULL,
        [IepsRate] decimal(5,2) NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [IepsAmount] decimal(18,2) NOT NULL,
        [Total] decimal(18,2) NOT NULL,
        [RestockedQuantity] decimal(18,3) NOT NULL,
        [ReleasedQuantity] decimal(18,3) NOT NULL,
        CONSTRAINT [PK_PARTIDASDEVOLUCION] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PARTIDASDEVOLUCION_DEVOLUCIONESVENTA_SalesReturnId] FOREIGN KEY ([SalesReturnId]) REFERENCES [DEVOLUCIONESVENTA] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_PARTIDASDEVOLUCION_SALESORDERLINES_SalesOrderLineId] FOREIGN KEY ([SalesOrderLineId]) REFERENCES [SALESORDERLINES] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE TABLE [CONCILIACIONES] (
        [Id] int NOT NULL IDENTITY,
        [BankStatementLineId] int NOT NULL,
        [SalesPaymentId] int NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_CONCILIACIONES] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CONCILIACIONES_MOVIMIENTOSBANCARIOS_BankStatementLineId] FOREIGN KEY ([BankStatementLineId]) REFERENCES [MOVIMIENTOSBANCARIOS] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CONCILIACIONES_SALESPAYMENTS_SalesPaymentId] FOREIGN KEY ([SalesPaymentId]) REFERENCES [SALESPAYMENTS] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE INDEX [IX_WAREHOUSES_MainWarehouseId] ON [WAREHOUSES] ([MainWarehouseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FACTURASCFDI_IdempotencyKey] ON [FACTURASCFDI] ([IdempotencyKey]) WHERE [IdempotencyKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE INDEX [IX_FACTURASCFDI_SalesReturnId] ON [FACTURASCFDI] ([SalesReturnId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE INDEX [IX_AUTORIZACIONESBURO_CustomerId_GrantedAtUtc] ON [AUTORIZACIONESBURO] ([CustomerId], [GrantedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CIERRESPERIODO_Year_Month] ON [CIERRESPERIODO] ([Year], [Month]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE INDEX [IX_CONCILIACIONES_BankStatementLineId] ON [CONCILIACIONES] ([BankStatementLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CONCILIACIONES_SalesPaymentId] ON [CONCILIACIONES] ([SalesPaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE INDEX [IX_DEVOLUCIONESVENTA_CreatedAtUtc] ON [DEVOLUCIONESVENTA] ([CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE INDEX [IX_DEVOLUCIONESVENTA_CreditNoteInvoiceId] ON [DEVOLUCIONESVENTA] ([CreditNoteInvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE INDEX [IX_DEVOLUCIONESVENTA_DeliveryOrderId] ON [DEVOLUCIONESVENTA] ([DeliveryOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE INDEX [IX_DEVOLUCIONESVENTA_RefundPaymentId] ON [DEVOLUCIONESVENTA] ([RefundPaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MOVIMIENTOSBANCARIOS_Fingerprint] ON [MOVIMIENTOSBANCARIOS] ([Fingerprint]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE INDEX [IX_MOVIMIENTOSBANCARIOS_PostedDate_Status] ON [MOVIMIENTOSBANCARIOS] ([PostedDate], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE INDEX [IX_PARTIDASDEVOLUCION_SalesOrderLineId] ON [PARTIDASDEVOLUCION] ([SalesOrderLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    CREATE INDEX [IX_PARTIDASDEVOLUCION_SalesReturnId] ON [PARTIDASDEVOLUCION] ([SalesReturnId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    ALTER TABLE [WAREHOUSES] ADD CONSTRAINT [FK_WAREHOUSES_WAREHOUSES_MainWarehouseId] FOREIGN KEY ([MainWarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119014513_AddBranchesReturnsReconciliationAndBureauConsent', N'10.0.12');
END;

COMMIT;
GO

