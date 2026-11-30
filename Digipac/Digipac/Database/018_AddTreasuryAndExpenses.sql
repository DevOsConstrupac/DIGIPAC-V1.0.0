-- Migración 20261126193731_AddTreasuryAndExpenses (Compras · Etapa 3 · tesorería y gastos).
-- * CUENTASTESORERIA: bancos (MXN/USD, CLABE enmascarada en la API y oculta en bitácora), caja chica por sucursal con
--   fondo fijo y fondo de caja; cuenta contable de cada una (102.01 / 102.02 / 101.01) y saldo con RowVersion.
-- * MOVIMIENTOSTESORERIA ({PREFIJO}-TES-000000): libro inmutable con saldo resultante; traspasos y reposiciones de caja
--   chica (dos patas con el mismo TransferGroup), depósitos/retiros manuales con su contrapartida contable, salidas de
--   pagos a proveedor y gastos; los errores se corrigen con un Reversal (índice único: un movimiento se revierte una vez).
-- * CATEGORIASGASTO: 10 categorías iniciales en 601.84 (Contabilidad asigna la subcuenta definitiva), deducible o no.
-- * GASTOS ({PREFIJO}-GTO-000000): sucursal, departamento, categoría, comprobante (XML CFDI con UUID único entre gastos
--   vigentes, o foto/PDF con SHA-256 en App_Data/expenses), Borrador → Enviado → Aprobado/Rechazado → Pagado, nivel de
--   aprobación por monto (Expenses:DirectionThresholdMxn = 5,000) y la cuenta de tesorería con la que se pagó.
-- * CONCILIACIONESTESORERIA: cargos y abonos del estado de cuenta conciliados contra movimientos de tesorería.
-- * PAGOSPROVEEDOR.TreasuryAccountId (NULL): cuenta de la que salió el pago; los pagos anteriores quedan en NULL.
--   Las pólizas (gastos, traspasos, manuales y sus reversas) van en POLIZASCONTABLES: sin tabla nueva.
--
-- SOLO ADITIVA: 5 tablas nuevas, 1 columna NULL y 10 filas de catálogo. Sin relleno de datos existentes.
--
-- Estado (26/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre018.bak' WITH COPY_ONLY, INIT, CHECKSUM;
--   RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre018.bak' WITH CHECKSUM;
-- NO aplicar en LOGAPI_CON.
-- La migración EF hace lo mismo y la API la aplica al arrancar: en una base donde ya se corrió este script queda
-- registrada y EF no la repite.
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/018_AddTreasuryAndExpenses.sql
-- Idempotente. Requiere 017. Reversión: 018_AddTreasuryAndExpenses_Rollback.sql.
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126065823_AddSupplierInvoicesAndPayments')
    THROW 50018, N'Falta la migración 017 (cuentas por pagar): aplica 017 primero.', 1;
GO

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126193731_AddTreasuryAndExpenses')
BEGIN
    -- PAGOSPROVEEDOR
    IF COL_LENGTH(N'PAGOSPROVEEDOR', N'TreasuryAccountId') IS NULL ALTER TABLE [PAGOSPROVEEDOR] ADD [TreasuryAccountId] int NULL;

    -- CATEGORIASGASTO
    IF OBJECT_ID(N'CATEGORIASGASTO', N'U') IS NULL
    BEGIN
        CREATE TABLE [CATEGORIASGASTO] (
            [Id] int NOT NULL IDENTITY,
            [Code] nvarchar(20) NOT NULL,
            [Name] nvarchar(100) NOT NULL,
            [LedgerAccountCode] nvarchar(20) NOT NULL,
            [LedgerAccountName] nvarchar(150) NOT NULL,
            [IsDeductible] bit NOT NULL,
            [IsActive] bit NOT NULL,
            CONSTRAINT [PK_CATEGORIASGASTO] PRIMARY KEY ([Id])
        );
        CREATE UNIQUE INDEX [IX_CATEGORIASGASTO_Code] ON [CATEGORIASGASTO] ([Code]);
    END;

    -- CUENTASTESORERIA
    IF OBJECT_ID(N'CUENTASTESORERIA', N'U') IS NULL
    BEGIN
        CREATE TABLE [CUENTASTESORERIA] (
            [Id] int NOT NULL IDENTITY,
            [Code] nvarchar(20) NOT NULL,
            [Name] nvarchar(150) NOT NULL,
            [Kind] nvarchar(20) NOT NULL,
            [WarehouseId] int NULL,
            [Currency] nvarchar(3) NOT NULL,
            [BankName] nvarchar(100) NULL,
            [BankAccount] nvarchar(34) NULL,
            [LedgerAccountCode] nvarchar(20) NOT NULL,
            [LedgerAccountName] nvarchar(150) NOT NULL,
            [FundAmount] decimal(18,2) NOT NULL,
            [Balance] decimal(18,2) NOT NULL,
            [CustodianUserId] nvarchar(100) NULL,
            [Notes] nvarchar(500) NULL,
            [IsActive] bit NOT NULL,
            [CreatedByUserId] nvarchar(100) NOT NULL,
            [CreatedAtUtc] datetime2 NOT NULL,
            [UpdatedAtUtc] datetime2 NULL,
            [RowVersion] rowversion NOT NULL,
            CONSTRAINT [PK_CUENTASTESORERIA] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_CUENTASTESORERIA_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
        );
        CREATE UNIQUE INDEX [IX_CUENTASTESORERIA_Code] ON [CUENTASTESORERIA] ([Code]);
        CREATE INDEX [IX_CUENTASTESORERIA_Kind_WarehouseId] ON [CUENTASTESORERIA] ([Kind], [WarehouseId]);
        CREATE INDEX [IX_CUENTASTESORERIA_WarehouseId] ON [CUENTASTESORERIA] ([WarehouseId]);
    END;

    -- GASTOS
    IF OBJECT_ID(N'GASTOS', N'U') IS NULL
    BEGIN
        CREATE TABLE [GASTOS] (
            [Id] int NOT NULL IDENTITY,
            [WarehouseId] int NOT NULL,
            [DepartmentId] int NULL,
            [CategoryId] int NOT NULL,
            [FolioPrefix] nvarchar(5) NULL,
            [Description] nvarchar(500) NOT NULL,
            [ExpenseDate] date NOT NULL,
            [PayeeName] nvarchar(250) NOT NULL,
            [PayeeRfc] nvarchar(20) NULL,
            [Currency] nvarchar(3) NOT NULL,
            [ExchangeRate] decimal(18,6) NOT NULL,
            [Subtotal] decimal(18,2) NOT NULL,
            [TaxAmount] decimal(18,2) NOT NULL,
            [WithheldVat] decimal(18,2) NOT NULL,
            [WithheldIsr] decimal(18,2) NOT NULL,
            [Total] decimal(18,2) NOT NULL,
            [TotalMxn] decimal(18,2) NOT NULL,
            [VoucherKind] nvarchar(10) NOT NULL,
            [Uuid] nvarchar(36) NULL,
            [XmlContent] nvarchar(max) NULL,
            [AttachmentPath] nvarchar(300) NULL,
            [AttachmentFileName] nvarchar(255) NULL,
            [AttachmentContentType] nvarchar(100) NULL,
            [AttachmentSizeBytes] bigint NULL,
            [AttachmentSha256] nvarchar(64) NULL,
            [IsDeductible] bit NOT NULL,
            [Status] nvarchar(20) NOT NULL,
            [RequiredApproval] nvarchar(20) NOT NULL,
            [SubmittedAtUtc] datetime2 NULL,
            [SubmittedByUserId] nvarchar(100) NULL,
            [ReviewedByUserId] nvarchar(100) NULL,
            [ReviewedAtUtc] datetime2 NULL,
            [ReviewNotes] nvarchar(500) NULL,
            [TreasuryAccountId] int NULL,
            [PaymentReference] nvarchar(60) NULL,
            [PaidAtUtc] datetime2 NULL,
            [PaidByUserId] nvarchar(100) NULL,
            [Notes] nvarchar(500) NULL,
            [CreatedByUserId] nvarchar(100) NOT NULL,
            [CreatedAtUtc] datetime2 NOT NULL,
            [CancelledAtUtc] datetime2 NULL,
            [CancelledByUserId] nvarchar(100) NULL,
            [CancellationReason] nvarchar(500) NULL,
            [RowVersion] rowversion NOT NULL,
            CONSTRAINT [PK_GASTOS] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_GASTOS_CATEGORIASGASTO_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [CATEGORIASGASTO] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_GASTOS_CUENTASTESORERIA_TreasuryAccountId] FOREIGN KEY ([TreasuryAccountId]) REFERENCES [CUENTASTESORERIA] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_GASTOS_DEPARTAMENTOS_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [DEPARTAMENTOS] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_GASTOS_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
        );
        CREATE INDEX [IX_GASTOS_AttachmentSha256] ON [GASTOS] ([AttachmentSha256]);
        CREATE INDEX [IX_GASTOS_CategoryId] ON [GASTOS] ([CategoryId]);
        CREATE INDEX [IX_GASTOS_DepartmentId_ExpenseDate] ON [GASTOS] ([DepartmentId], [ExpenseDate]);
        CREATE INDEX [IX_GASTOS_Status_RequiredApproval] ON [GASTOS] ([Status], [RequiredApproval]);
        CREATE INDEX [IX_GASTOS_TreasuryAccountId] ON [GASTOS] ([TreasuryAccountId]);
        CREATE UNIQUE INDEX [IX_GASTOS_Uuid] ON [GASTOS] ([Uuid])
            WHERE [Uuid] IS NOT NULL AND [Status] <> 'Cancelled' AND [Status] <> 'Rejected';
        CREATE INDEX [IX_GASTOS_WarehouseId_Status_ExpenseDate] ON [GASTOS] ([WarehouseId], [Status], [ExpenseDate]);
    END;

    -- MOVIMIENTOSTESORERIA
    IF OBJECT_ID(N'MOVIMIENTOSTESORERIA', N'U') IS NULL
    BEGIN
        CREATE TABLE [MOVIMIENTOSTESORERIA] (
            [Id] int NOT NULL IDENTITY,
            [TreasuryAccountId] int NOT NULL,
            [FolioPrefix] nvarchar(5) NULL,
            [MovementDate] date NOT NULL,
            [Kind] nvarchar(20) NOT NULL,
            [Amount] decimal(18,2) NOT NULL,
            [BalanceAfter] decimal(18,2) NOT NULL,
            [Currency] nvarchar(3) NOT NULL,
            [Reference] nvarchar(60) NULL,
            [Description] nvarchar(300) NOT NULL,
            [CounterpartAccountCode] nvarchar(20) NULL,
            [CounterpartAccountName] nvarchar(150) NULL,
            [SourceType] nvarchar(30) NULL,
            [SourceId] int NULL,
            [TransferGroup] uniqueidentifier NULL,
            [ReversalOfId] int NULL,
            [CreatedByUserId] nvarchar(100) NOT NULL,
            [CreatedAtUtc] datetime2 NOT NULL,
            CONSTRAINT [PK_MOVIMIENTOSTESORERIA] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_MOVIMIENTOSTESORERIA_CUENTASTESORERIA_TreasuryAccountId] FOREIGN KEY ([TreasuryAccountId]) REFERENCES [CUENTASTESORERIA] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_MOVIMIENTOSTESORERIA_MOVIMIENTOSTESORERIA_ReversalOfId] FOREIGN KEY ([ReversalOfId]) REFERENCES [MOVIMIENTOSTESORERIA] ([Id]) ON DELETE NO ACTION
        );
        CREATE UNIQUE INDEX [IX_MOVIMIENTOSTESORERIA_ReversalOfId] ON [MOVIMIENTOSTESORERIA] ([ReversalOfId]) WHERE [ReversalOfId] IS NOT NULL;
        CREATE INDEX [IX_MOVIMIENTOSTESORERIA_SourceType_SourceId] ON [MOVIMIENTOSTESORERIA] ([SourceType], [SourceId]);
        CREATE INDEX [IX_MOVIMIENTOSTESORERIA_TransferGroup] ON [MOVIMIENTOSTESORERIA] ([TransferGroup]);
        CREATE INDEX [IX_MOVIMIENTOSTESORERIA_TreasuryAccountId_MovementDate_Id] ON [MOVIMIENTOSTESORERIA] ([TreasuryAccountId], [MovementDate], [Id]);
    END;

    -- CONCILIACIONESTESORERIA
    IF OBJECT_ID(N'CONCILIACIONESTESORERIA', N'U') IS NULL
    BEGIN
        CREATE TABLE [CONCILIACIONESTESORERIA] (
            [Id] int NOT NULL IDENTITY,
            [BankStatementLineId] int NOT NULL,
            [TreasuryMovementId] int NOT NULL,
            [Amount] decimal(18,2) NOT NULL,
            CONSTRAINT [PK_CONCILIACIONESTESORERIA] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_CONCILIACIONESTESORERIA_MOVIMIENTOSBANCARIOS_BankStatementLineId] FOREIGN KEY ([BankStatementLineId]) REFERENCES [MOVIMIENTOSBANCARIOS] ([Id]) ON DELETE CASCADE,
            CONSTRAINT [FK_CONCILIACIONESTESORERIA_MOVIMIENTOSTESORERIA_TreasuryMovementId] FOREIGN KEY ([TreasuryMovementId]) REFERENCES [MOVIMIENTOSTESORERIA] ([Id]) ON DELETE NO ACTION
        );
        CREATE INDEX [IX_CONCILIACIONESTESORERIA_BankStatementLineId] ON [CONCILIACIONESTESORERIA] ([BankStatementLineId]);
        CREATE UNIQUE INDEX [IX_CONCILIACIONESTESORERIA_TreasuryMovementId] ON [CONCILIACIONESTESORERIA] ([TreasuryMovementId]);
    END;

    -- Catálogo inicial (mismos Ids que ExpenseCategorySeed / HasData).
    IF NOT EXISTS (SELECT * FROM [CATEGORIASGASTO])
    BEGIN
        SET IDENTITY_INSERT [CATEGORIASGASTO] ON;
        INSERT INTO [CATEGORIASGASTO] ([Id], [Code], [IsActive], [IsDeductible], [LedgerAccountCode], [LedgerAccountName], [Name]) VALUES
            (1, N'PAPELERIA', CAST(1 AS bit), CAST(1 AS bit), N'601.84', N'Otros gastos generales', N'Papelería y artículos de oficina'),
            (2, N'COMBUSTIBLE', CAST(1 AS bit), CAST(1 AS bit), N'601.84', N'Otros gastos generales', N'Combustibles y lubricantes'),
            (3, N'MANTENIMIENTO', CAST(1 AS bit), CAST(1 AS bit), N'601.84', N'Otros gastos generales', N'Mantenimiento y conservación'),
            (4, N'FLETES', CAST(1 AS bit), CAST(1 AS bit), N'601.84', N'Otros gastos generales', N'Fletes y acarreos'),
            (5, N'VIATICOS', CAST(1 AS bit), CAST(1 AS bit), N'601.84', N'Otros gastos generales', N'Viáticos y gastos de viaje'),
            (6, N'SERVICIOS', CAST(1 AS bit), CAST(1 AS bit), N'601.84', N'Otros gastos generales', N'Luz, agua, teléfono e internet'),
            (7, N'HONORARIOS', CAST(1 AS bit), CAST(1 AS bit), N'601.84', N'Otros gastos generales', N'Honorarios'),
            (8, N'ARRENDAMIENTO', CAST(1 AS bit), CAST(1 AS bit), N'601.84', N'Otros gastos generales', N'Arrendamiento'),
            (9, N'COMISIONES', CAST(1 AS bit), CAST(1 AS bit), N'601.84', N'Otros gastos generales', N'Comisiones bancarias'),
            (10, N'NODEDUCIBLE', CAST(1 AS bit), CAST(0 AS bit), N'601.84', N'Otros gastos generales', N'Gastos no deducibles');
        SET IDENTITY_INSERT [CATEGORIASGASTO] OFF;
    END;

    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'IX_PAGOSPROVEEDOR_TreasuryAccountId' AND [object_id] = OBJECT_ID(N'PAGOSPROVEEDOR'))
        CREATE INDEX [IX_PAGOSPROVEEDOR_TreasuryAccountId] ON [PAGOSPROVEEDOR] ([TreasuryAccountId]);
    IF OBJECT_ID(N'FK_PAGOSPROVEEDOR_CUENTASTESORERIA_TreasuryAccountId', N'F') IS NULL
        ALTER TABLE [PAGOSPROVEEDOR] ADD CONSTRAINT [FK_PAGOSPROVEEDOR_CUENTASTESORERIA_TreasuryAccountId]
            FOREIGN KEY ([TreasuryAccountId]) REFERENCES [CUENTASTESORERIA] ([Id]) ON DELETE NO ACTION;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261126193731_AddTreasuryAndExpenses', N'10.0.12');
END;

COMMIT;
GO

-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'CUENTASTESORERIA', N'MOVIMIENTOSTESORERIA', N'CATEGORIASGASTO', N'GASTOS',
            N'CONCILIACIONESTESORERIA')) AS [TablasNuevas],
       (SELECT COUNT(*) FROM sys.indexes WHERE [type] = 2 AND [object_id] IN (OBJECT_ID(N'CUENTASTESORERIA'), OBJECT_ID(N'MOVIMIENTOSTESORERIA'),
            OBJECT_ID(N'CATEGORIASGASTO'), OBJECT_ID(N'GASTOS'), OBJECT_ID(N'CONCILIACIONESTESORERIA'), OBJECT_ID(N'PAGOSPROVEEDOR'))
            AND [name] NOT LIKE N'IX_PAGOSPROVEEDOR_S%' AND [name] NOT LIKE N'IX_PAGOSPROVEEDOR_W%') AS [Indices],
       (SELECT COUNT(*) FROM sys.foreign_keys WHERE [parent_object_id] IN (OBJECT_ID(N'CUENTASTESORERIA'), OBJECT_ID(N'MOVIMIENTOSTESORERIA'),
            OBJECT_ID(N'GASTOS'), OBJECT_ID(N'CONCILIACIONESTESORERIA')) OR [name] = N'FK_PAGOSPROVEEDOR_CUENTASTESORERIA_TreasuryAccountId') AS [LlavesForaneas],
       (SELECT COUNT(*) FROM [CATEGORIASGASTO]) AS [Categorias],
       (SELECT COUNT(*) FROM [PAGOSPROVEEDOR] WHERE [TreasuryAccountId] IS NOT NULL) AS [PagosConCuenta],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126193731_AddTreasuryAndExpenses') AS [Registrada];
GO
