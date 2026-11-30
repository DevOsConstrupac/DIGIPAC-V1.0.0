-- Migración 20261123120000_AddCreditHistoryReviews: historial crediticio ENTREGADO POR EL CLIENTE (sin consulta
-- automática al buró). Contabilidad o Ventas registran el documento revisado (tipo, folio, fecha del reporte, score
-- opcional, deuda mensual externa, dictamen y PDF opcional en App_Data); la evaluación de crédito de la venta usa el
-- historial vigente y la línea de crédito la sigue autorizando Dirección (cuatro ojos).
--
-- SOLO ADITIVA: crea la tabla HISTORIALESCREDITICIOS y agrega la columna nula EVALUACIONCREDITICIA.CreditHistoryReviewId
-- (qué historial respaldó cada evaluación). No modifica ni borra datos existentes.
--
-- Estado (23/11/2026): aplicada SOLO en DIGIPAC_PRUEBA (ciclo aplicar / re-aplicar / revertir / aplicar en verde).
-- La migración EF 20261123120000_AddCreditHistoryReviews hace lo mismo y la API la aplica al arrancar: en una base donde
-- ya se corrió este script queda registrada y EF no la repite. NO se ha aplicado en LOGAPI_CON.
-- Ejecución manual (QUOTED_IDENTIFIER ON, sqlcmd -I):
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/006_AddCreditHistoryReviews.sql
-- Idempotente: cada bloque se omite si la migración ya está en __EFMigrationsHistory; una sola transacción.
-- Requiere la migración 20261119014513 aplicada. Reversión: 006_AddCreditHistoryReviews_Rollback.sql.
--
-- Mapeo previsto en EF (Models/CreditHistoryReview + AppDbContext):
--   DocumentType   nvarchar(40)   CustomerReport | CirculoReport | CommercialReferences | BankStatements | Other
--   Verdict        nvarchar(20)   Favorable | Unfavorable
--   Score          int NULL       300–850 cuando el documento lo trae (opcional)
--   Attachment*    NULL           PDF opcional en App_Data/credit-history/{CustomerId}/{guid}.pdf (volumen de evidencias)
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261123120000_AddCreditHistoryReviews')
BEGIN
    CREATE TABLE [HISTORIALESCREDITICIOS] (
        [Id] int NOT NULL IDENTITY(1, 1),
        [CustomerId] int NOT NULL,
        [DocumentType] nvarchar(40) NOT NULL,
        [DocumentReference] nvarchar(100) NOT NULL,
        [ReportDate] date NOT NULL,
        [Score] int NULL,
        [ExternalMonthlyDebt] decimal(18,2) NOT NULL CONSTRAINT [DF_HISTORIALESCREDITICIOS_ExternalMonthlyDebt] DEFAULT 0.0,
        [Verdict] nvarchar(20) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [AttachmentPath] nvarchar(400) NULL,
        [AttachmentFileName] nvarchar(255) NULL,
        [AttachmentSizeBytes] bigint NULL,
        [AttachmentSha256] nvarchar(64) NULL,
        [ReviewedByUserId] nvarchar(100) NOT NULL,
        [ReviewedAtUtc] datetime2 NOT NULL,
        [ExpiresAtUtc] datetime2 NOT NULL,
        [RevokedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_HISTORIALESCREDITICIOS] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HISTORIALESCREDITICIOS_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [CK_HISTORIALESCREDITICIOS_Score] CHECK ([Score] IS NULL OR [Score] BETWEEN 300 AND 850),
        CONSTRAINT [CK_HISTORIALESCREDITICIOS_ExternalMonthlyDebt] CHECK ([ExternalMonthlyDebt] >= 0)
    );
END;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261123120000_AddCreditHistoryReviews')
BEGIN
    CREATE INDEX [IX_HISTORIALESCREDITICIOS_CustomerId_ReviewedAtUtc] ON [HISTORIALESCREDITICIOS] ([CustomerId], [ReviewedAtUtc]);
END;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261123120000_AddCreditHistoryReviews')
BEGIN
    ALTER TABLE [EVALUACIONCREDITICIA] ADD [CreditHistoryReviewId] int NULL;
END;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261123120000_AddCreditHistoryReviews')
BEGIN
    EXEC(N'CREATE INDEX [IX_EVALUACIONCREDITICIA_CreditHistoryReviewId] ON [EVALUACIONCREDITICIA] ([CreditHistoryReviewId]);');
END;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261123120000_AddCreditHistoryReviews')
BEGIN
    EXEC(N'ALTER TABLE [EVALUACIONCREDITICIA] ADD CONSTRAINT [FK_EVALUACIONCREDITICIA_HISTORIALESCREDITICIOS_CreditHistoryReviewId]
        FOREIGN KEY ([CreditHistoryReviewId]) REFERENCES [HISTORIALESCREDITICIOS] ([Id]) ON DELETE NO ACTION;');
END;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261123120000_AddCreditHistoryReviews')
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123120000_AddCreditHistoryReviews', N'10.0.12');
END;

COMMIT;
GO
