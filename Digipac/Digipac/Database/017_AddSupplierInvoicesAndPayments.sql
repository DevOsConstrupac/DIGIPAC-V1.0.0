-- Migración 20261126065823_AddSupplierInvoicesAndPayments (Compras · Etapa 2 · cuentas por pagar).
-- * FACTURASPROVEEDOR: factura del proveedor ({PREFIJO}-FPR-000000) capturada desde el XML CFDI (UUID único entre
--   facturas vigentes) o manual con justificación (extranjero / excepción, requiere autorización). Moneda y tipo de
--   cambio del documento, importes, retenciones, saldo, vencimiento y resultado de la conciliación de 3 vías
--   (OC pactado · recepción real · factura) con su diferencia; autorización, cancelación y el XML original.
-- * FACTURAPROVEEDORRECEPCIONES: recepciones REC que cubre cada factura. IsActive = 0 al cancelar/rechazar la factura
--   libera la recepción (índice único filtrado: una recepción solo puede estar en una factura vigente).
-- * PAGOSPROVEEDOR / APLICACIONESPAGOPROVEEDOR: pago ({PREFIJO}-PPR-000000) aplicado a una o varias facturas del mismo
--   proveedor y moneda, saldo antes/después e importe MXN al tipo de cambio de la factura y del pago (diferencia cambiaria).
--   Las pólizas (reclasificación 201.02 → 201.01 al registrar la factura, pago contra bancos/caja y diferencia cambiaria)
--   van en POLIZASCONTABLES (SourceType = 'SupplierInvoice' / 'SupplierPayment'): sin tabla nueva.
--
-- SOLO ADITIVA: 4 tablas nuevas, sin columnas en tablas existentes y sin relleno de datos.
--
-- Estado (26/11/2026): NO aplicada en ninguna base. Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre017.bak' WITH COPY_ONLY, INIT, CHECKSUM;
--   RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre017.bak' WITH CHECKSUM;
-- NO aplicar en LOGAPI_CON.
-- La migración EF hace lo mismo y la API la aplica al arrancar: en una base donde ya se corrió este script queda
-- registrada y EF no la repite.
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/017_AddSupplierInvoicesAndPayments.sql
-- Idempotente. Requiere 016. Reversión: 017_AddSupplierInvoicesAndPayments_Rollback.sql.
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

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126035516_AddSuppliersReceiptsAndCosts')
    THROW 50017, N'Falta la migración 016 (proveedores, recepciones y costos): aplica 016 primero.', 1;
GO

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126065823_AddSupplierInvoicesAndPayments')
BEGIN
    -- FACTURASPROVEEDOR
    IF OBJECT_ID(N'FACTURASPROVEEDOR', N'U') IS NULL
    BEGIN
        CREATE TABLE [FACTURASPROVEEDOR] (
            [Id] int NOT NULL IDENTITY,
            [SupplierId] int NOT NULL,
            [WarehouseId] int NOT NULL,
            [FolioPrefix] nvarchar(5) NULL,
            [CaptureMode] nvarchar(10) NOT NULL,
            [Uuid] nvarchar(36) NULL,
            [Series] nvarchar(25) NULL,
            [SupplierFolio] nvarchar(40) NOT NULL,
            [IssuerRfc] nvarchar(20) NOT NULL,
            [ReceiverRfc] nvarchar(20) NULL,
            [IssueDate] date NOT NULL,
            [DueDate] date NOT NULL,
            [PaymentMethodCode] nvarchar(3) NULL,
            [PaymentFormCode] nvarchar(2) NULL,
            [Currency] nvarchar(3) NOT NULL,
            [ExchangeRate] decimal(18,6) NOT NULL,
            [Subtotal] decimal(18,2) NOT NULL,
            [Discount] decimal(18,2) NOT NULL,
            [TaxAmount] decimal(18,2) NOT NULL,
            [WithheldVat] decimal(18,2) NOT NULL,
            [WithheldIsr] decimal(18,2) NOT NULL,
            [Total] decimal(18,2) NOT NULL,
            [TotalMxn] decimal(18,2) NOT NULL,
            [Balance] decimal(18,2) NOT NULL,
            [MatchStatus] nvarchar(20) NOT NULL,
            [OrderedAmount] decimal(18,2) NOT NULL,
            [ReceivedAmount] decimal(18,2) NOT NULL,
            [ReceivedAmountMxn] decimal(18,2) NOT NULL,
            [MatchVariance] decimal(18,2) NOT NULL,
            [MatchVariancePercent] decimal(9,2) NOT NULL,
            [ManualJustification] nvarchar(1000) NULL,
            [AuthorizationReason] nvarchar(1000) NULL,
            [ReviewedByUserId] nvarchar(100) NULL,
            [ReviewedAtUtc] datetime2 NULL,
            [ReviewNotes] nvarchar(500) NULL,
            [Status] nvarchar(30) NOT NULL,
            [PaidAtUtc] datetime2 NULL,
            [CancelledAtUtc] datetime2 NULL,
            [CancelledByUserId] nvarchar(100) NULL,
            [CancellationReason] nvarchar(500) NULL,
            [XmlContent] nvarchar(max) NULL,
            [Notes] nvarchar(500) NULL,
            [CreatedByUserId] nvarchar(100) NOT NULL,
            [CreatedAtUtc] datetime2 NOT NULL,
            [RowVersion] rowversion NOT NULL,
            CONSTRAINT [PK_FACTURASPROVEEDOR] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_FACTURASPROVEEDOR_SUPPLIERS_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [SUPPLIERS] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_FACTURASPROVEEDOR_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
        );
        CREATE INDEX [IX_FACTURASPROVEEDOR_SupplierId_Series_SupplierFolio] ON [FACTURASPROVEEDOR] ([SupplierId], [Series], [SupplierFolio]);
        CREATE INDEX [IX_FACTURASPROVEEDOR_SupplierId_Status_DueDate] ON [FACTURASPROVEEDOR] ([SupplierId], [Status], [DueDate]);
        CREATE UNIQUE INDEX [IX_FACTURASPROVEEDOR_Uuid] ON [FACTURASPROVEEDOR] ([Uuid])
            WHERE [Uuid] IS NOT NULL AND [Status] <> 'Cancelled' AND [Status] <> 'Rejected';
        CREATE INDEX [IX_FACTURASPROVEEDOR_WarehouseId_Status_DueDate] ON [FACTURASPROVEEDOR] ([WarehouseId], [Status], [DueDate]);
    END;

    -- PAGOSPROVEEDOR
    IF OBJECT_ID(N'PAGOSPROVEEDOR', N'U') IS NULL
    BEGIN
        CREATE TABLE [PAGOSPROVEEDOR] (
            [Id] int NOT NULL IDENTITY,
            [SupplierId] int NOT NULL,
            [WarehouseId] int NOT NULL,
            [FolioPrefix] nvarchar(5) NULL,
            [PaymentDate] date NOT NULL,
            [Method] nvarchar(20) NOT NULL,
            [Currency] nvarchar(3) NOT NULL,
            [ExchangeRate] decimal(18,6) NOT NULL,
            [Amount] decimal(18,2) NOT NULL,
            [AmountMxn] decimal(18,2) NOT NULL,
            [Reference] nvarchar(60) NULL,
            [SourceAccount] nvarchar(60) NULL,
            [Notes] nvarchar(500) NULL,
            [Status] nvarchar(20) NOT NULL,
            [CreatedByUserId] nvarchar(100) NOT NULL,
            [CreatedAtUtc] datetime2 NOT NULL,
            [CancelledAtUtc] datetime2 NULL,
            [CancelledByUserId] nvarchar(100) NULL,
            [CancellationReason] nvarchar(500) NULL,
            [RowVersion] rowversion NOT NULL,
            CONSTRAINT [PK_PAGOSPROVEEDOR] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_PAGOSPROVEEDOR_SUPPLIERS_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [SUPPLIERS] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_PAGOSPROVEEDOR_WAREHOUSES_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [WAREHOUSES] ([Id]) ON DELETE NO ACTION
        );
        CREATE INDEX [IX_PAGOSPROVEEDOR_SupplierId_PaymentDate] ON [PAGOSPROVEEDOR] ([SupplierId], [PaymentDate]);
        CREATE INDEX [IX_PAGOSPROVEEDOR_WarehouseId_PaymentDate] ON [PAGOSPROVEEDOR] ([WarehouseId], [PaymentDate]);
    END;

    -- FACTURAPROVEEDORRECEPCIONES
    IF OBJECT_ID(N'FACTURAPROVEEDORRECEPCIONES', N'U') IS NULL
    BEGIN
        CREATE TABLE [FACTURAPROVEEDORRECEPCIONES] (
            [Id] int NOT NULL IDENTITY,
            [SupplierInvoiceId] int NOT NULL,
            [PurchaseReceiptId] int NOT NULL,
            [OrderedAmount] decimal(18,2) NOT NULL,
            [ReceivedAmount] decimal(18,2) NOT NULL,
            [ReceivedAmountMxn] decimal(18,2) NOT NULL,
            [IsActive] bit NOT NULL,
            CONSTRAINT [PK_FACTURAPROVEEDORRECEPCIONES] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_FACTURAPROVEEDORRECEPCIONES_FACTURASPROVEEDOR_SupplierInvoiceId] FOREIGN KEY ([SupplierInvoiceId]) REFERENCES [FACTURASPROVEEDOR] ([Id]) ON DELETE CASCADE,
            CONSTRAINT [FK_FACTURAPROVEEDORRECEPCIONES_RECEPCIONESCOMPRA_PurchaseReceiptId] FOREIGN KEY ([PurchaseReceiptId]) REFERENCES [RECEPCIONESCOMPRA] ([Id]) ON DELETE NO ACTION
        );
        CREATE INDEX [IX_FACTURAPROVEEDORRECEPCIONES_SupplierInvoiceId] ON [FACTURAPROVEEDORRECEPCIONES] ([SupplierInvoiceId]);
        CREATE UNIQUE INDEX [UX_FACTURAPROVEEDORRECEPCIONES_ReceiptActive] ON [FACTURAPROVEEDORRECEPCIONES] ([PurchaseReceiptId])
            WHERE [IsActive] = 1;
    END;

    -- APLICACIONESPAGOPROVEEDOR
    IF OBJECT_ID(N'APLICACIONESPAGOPROVEEDOR', N'U') IS NULL
    BEGIN
        CREATE TABLE [APLICACIONESPAGOPROVEEDOR] (
            [Id] int NOT NULL IDENTITY,
            [SupplierPaymentId] int NOT NULL,
            [SupplierInvoiceId] int NOT NULL,
            [Amount] decimal(18,2) NOT NULL,
            [PreviousBalance] decimal(18,2) NOT NULL,
            [NewBalance] decimal(18,2) NOT NULL,
            [AmountMxnAtInvoiceRate] decimal(18,2) NOT NULL,
            [AmountMxnAtPaymentRate] decimal(18,2) NOT NULL,
            [ExchangeDifferenceMxn] decimal(18,2) NOT NULL,
            CONSTRAINT [PK_APLICACIONESPAGOPROVEEDOR] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_APLICACIONESPAGOPROVEEDOR_FACTURASPROVEEDOR_SupplierInvoiceId] FOREIGN KEY ([SupplierInvoiceId]) REFERENCES [FACTURASPROVEEDOR] ([Id]) ON DELETE NO ACTION,
            CONSTRAINT [FK_APLICACIONESPAGOPROVEEDOR_PAGOSPROVEEDOR_SupplierPaymentId] FOREIGN KEY ([SupplierPaymentId]) REFERENCES [PAGOSPROVEEDOR] ([Id]) ON DELETE CASCADE
        );
        CREATE INDEX [IX_APLICACIONESPAGOPROVEEDOR_SupplierInvoiceId] ON [APLICACIONESPAGOPROVEEDOR] ([SupplierInvoiceId]);
        CREATE INDEX [IX_APLICACIONESPAGOPROVEEDOR_SupplierPaymentId] ON [APLICACIONESPAGOPROVEEDOR] ([SupplierPaymentId]);
    END;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261126065823_AddSupplierInvoicesAndPayments', N'10.0.12');
END;

COMMIT;
GO

-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'FACTURASPROVEEDOR', N'PAGOSPROVEEDOR',
            N'FACTURAPROVEEDORRECEPCIONES', N'APLICACIONESPAGOPROVEEDOR')) AS [TablasNuevas],
       (SELECT COUNT(*) FROM sys.indexes WHERE [object_id] IN (OBJECT_ID(N'FACTURASPROVEEDOR'), OBJECT_ID(N'PAGOSPROVEEDOR'),
            OBJECT_ID(N'FACTURAPROVEEDORRECEPCIONES'), OBJECT_ID(N'APLICACIONESPAGOPROVEEDOR')) AND [type] = 2) AS [Indices],
       (SELECT COUNT(*) FROM sys.foreign_keys WHERE [parent_object_id] IN (OBJECT_ID(N'FACTURASPROVEEDOR'), OBJECT_ID(N'PAGOSPROVEEDOR'),
            OBJECT_ID(N'FACTURAPROVEEDORRECEPCIONES'), OBJECT_ID(N'APLICACIONESPAGOPROVEEDOR'))) AS [LlavesForaneas],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126065823_AddSupplierInvoicesAndPayments') AS [Registrada];
GO
