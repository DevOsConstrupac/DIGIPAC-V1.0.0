-- REVERSIÓN de 20261130195050_AddUserDepartment (vuelve a 20261130054305).
-- Elimina AUTHUSERS.DepartmentId con su índice y su llave: se pierde qué departamento tenía asignado cada usuario
-- (los KPIs por área vuelven a agrupar todo como «Sin departamento» y los encargados de departamento dejan de verlos).
-- No toca ninguna otra columna ni tabla. Respaldar antes (COPY_ONLY) si se quiere conservar la asignación. Idempotente.
--   sqlcmd ... -C -I -b -d DIGIPAC_PRUEBA -i 022_AddUserDepartment_Rollback.sql
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261130195050_AddUserDepartment')
BEGIN
    IF EXISTS (SELECT * FROM sys.foreign_keys WHERE [name] = N'FK_AUTHUSERS_DEPARTAMENTOS_DepartmentId')
        ALTER TABLE [AUTHUSERS] DROP CONSTRAINT [FK_AUTHUSERS_DEPARTAMENTOS_DepartmentId];
    IF EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'IX_AUTHUSERS_DepartmentId' AND [object_id] = OBJECT_ID(N'AUTHUSERS'))
        DROP INDEX [IX_AUTHUSERS_DepartmentId] ON [AUTHUSERS];
    IF COL_LENGTH(N'AUTHUSERS', N'DepartmentId') IS NOT NULL
        ALTER TABLE [AUTHUSERS] DROP COLUMN [DepartmentId];

    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261130195050_AddUserDepartment';
END;

COMMIT;
GO

-- Revisión (solo lectura): esperado 0 · 0.
SELECT (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'AUTHUSERS') AND [name] = N'DepartmentId') AS [ColumnaRestante],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261130195050_AddUserDepartment') AS [Registrada];
GO
