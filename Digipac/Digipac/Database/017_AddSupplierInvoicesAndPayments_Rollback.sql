-- REVERSIÓN de 20261126065823_AddSupplierInvoicesAndPayments (vuelve a 20261126035516).
-- DESTRUCTIVO para lo nuevo de la Etapa 2 de compras: elimina FACTURASPROVEEDOR (facturas, XML CFDI, conciliación de
-- 3 vías, autorizaciones), FACTURAPROVEEDORRECEPCIONES, PAGOSPROVEEDOR y APLICACIONESPAGOPROVEEDOR (saldos de CxP).
-- NO se tocan: recepciones REC, kárdex, OC ni las pólizas POLIZASCONTABLES con SourceType = 'SupplierInvoice' /
-- 'SupplierPayment' (quedan como constancia; su SourceId apuntaba al documento eliminado y 201.01 quedaría con saldo
-- sin documento: revisarlas antes).
-- Respaldar la base antes (COPY_ONLY). Idempotente.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 017_AddSupplierInvoicesAndPayments_Rollback.sql
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126065823_AddSupplierInvoicesAndPayments')
BEGIN
    IF OBJECT_ID(N'APLICACIONESPAGOPROVEEDOR', N'U') IS NOT NULL DROP TABLE [APLICACIONESPAGOPROVEEDOR];
    IF OBJECT_ID(N'FACTURAPROVEEDORRECEPCIONES', N'U') IS NOT NULL DROP TABLE [FACTURAPROVEEDORRECEPCIONES];
    IF OBJECT_ID(N'PAGOSPROVEEDOR', N'U') IS NOT NULL DROP TABLE [PAGOSPROVEEDOR];
    IF OBJECT_ID(N'FACTURASPROVEEDOR', N'U') IS NOT NULL DROP TABLE [FACTURASPROVEEDOR];

    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126065823_AddSupplierInvoicesAndPayments';
END;

COMMIT;
GO

-- Revisión (solo lectura).
SELECT (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'FACTURASPROVEEDOR', N'PAGOSPROVEEDOR',
            N'FACTURAPROVEEDORRECEPCIONES', N'APLICACIONESPAGOPROVEEDOR')) AS [TablasRestantes],
       (SELECT COUNT(*) FROM sys.tables WHERE [name] IN (N'RECEPCIONESCOMPRA', N'PARTIDASRECEPCION')) AS [TablasEtapa1],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261126065823_AddSupplierInvoicesAndPayments') AS [Registrada];
GO
