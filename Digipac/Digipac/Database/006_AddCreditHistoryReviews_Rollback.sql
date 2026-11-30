-- REVERSIÓN de 20261123120000_AddCreditHistoryReviews (vuelve a 20261119014513).
-- DESTRUCTIVO: elimina la tabla HISTORIALESCREDITICIOS con sus registros y la columna
-- EVALUACIONCREDITICIA.CreditHistoryReviewId. Los PDF en App_Data/credit-history no se borran (hacerlo a mano si aplica).
-- Respaldar la base antes. Idempotente: solo actúa si la migración está registrada.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 006_AddCreditHistoryReviews_Rollback.sql
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261123120000_AddCreditHistoryReviews')
BEGIN
    ALTER TABLE [EVALUACIONCREDITICIA] DROP CONSTRAINT [FK_EVALUACIONCREDITICIA_HISTORIALESCREDITICIOS_CreditHistoryReviewId];
END;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261123120000_AddCreditHistoryReviews')
BEGIN
    DROP INDEX [IX_EVALUACIONCREDITICIA_CreditHistoryReviewId] ON [EVALUACIONCREDITICIA];
END;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261123120000_AddCreditHistoryReviews')
BEGIN
    ALTER TABLE [EVALUACIONCREDITICIA] DROP COLUMN [CreditHistoryReviewId];
END;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261123120000_AddCreditHistoryReviews')
BEGIN
    DROP TABLE [HISTORIALESCREDITICIOS];
END;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261123120000_AddCreditHistoryReviews')
BEGIN
    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261123120000_AddCreditHistoryReviews';
END;

COMMIT;
GO
