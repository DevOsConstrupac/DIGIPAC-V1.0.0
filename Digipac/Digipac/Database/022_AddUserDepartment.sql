-- Migración 20261130195050_AddUserDepartment (1.2.0 · KPIs de jornada por área).
-- * AUTHUSERS.DepartmentId (int NULL): departamento o área (DEPARTAMENTOS) al que pertenece el usuario. Acota los KPIs del
--   reloj checador que ve el encargado del departamento (DEPARTAMENTOS.ManagerUserId). NULL = «Sin departamento».
--   Llave a DEPARTAMENTOS sin cascada (los departamentos se desactivan, no se borran) + índice IX_AUTHUSERS_DepartmentId.
--
-- SOLO ADITIVA: una columna NULL, un índice y una llave foránea. No rellena datos: IT asigna el departamento de cada
-- usuario en «Usuarios y roles».
--
-- Aplicar primero SOLO en DIGIPAC_PRUEBA, previo respaldo COPY_ONLY:
--   BACKUP DATABASE [DIGIPAC_PRUEBA] TO DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre022.bak' WITH COPY_ONLY, INIT, CHECKSUM;
--   RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre022.bak' WITH CHECKSUM;
-- En LOGAPI_CON solo con autorización explícita y siguiendo Documentation/PlanDespliegue_1.2.0.md.
--   docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
--     -d DIGIPAC_PRUEBA -i /ruta/022_AddUserDepartment.sql
-- Idempotente. Requiere 021. Reversión: 022_AddUserDepartment_Rollback.sql.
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

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261130054305_AddTimeClockAndSessions')
    THROW 50022, N'Falta la migración 021 (sesión y reloj checador): aplica 021 primero.', 1;
GO

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261130195050_AddUserDepartment')
BEGIN
    IF COL_LENGTH(N'AUTHUSERS', N'DepartmentId') IS NULL
        ALTER TABLE [AUTHUSERS] ADD [DepartmentId] int NULL;
END;

COMMIT;
GO

-- Lote aparte: la columna nueva ya existe al compilar estas sentencias.
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261130195050_AddUserDepartment')
BEGIN
    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE [name] = N'IX_AUTHUSERS_DepartmentId' AND [object_id] = OBJECT_ID(N'AUTHUSERS'))
        CREATE INDEX [IX_AUTHUSERS_DepartmentId] ON [AUTHUSERS] ([DepartmentId]);

    IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE [name] = N'FK_AUTHUSERS_DEPARTAMENTOS_DepartmentId')
        ALTER TABLE [AUTHUSERS] ADD CONSTRAINT [FK_AUTHUSERS_DEPARTAMENTOS_DepartmentId]
            FOREIGN KEY ([DepartmentId]) REFERENCES [DEPARTAMENTOS] ([Id]);

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130195050_AddUserDepartment', N'10.0.12');
END;

COMMIT;
GO

-- Revisión (solo lectura): esperado 1 · 1 · 1 · 1 · 0.
SELECT (SELECT COUNT(*) FROM sys.columns WHERE [object_id] = OBJECT_ID(N'AUTHUSERS') AND [name] = N'DepartmentId' AND [is_nullable] = 1) AS [ColumnaNula],
       (SELECT COUNT(*) FROM sys.indexes WHERE [name] = N'IX_AUTHUSERS_DepartmentId') AS [Indice],
       (SELECT COUNT(*) FROM sys.foreign_keys WHERE [name] = N'FK_AUTHUSERS_DEPARTAMENTOS_DepartmentId' AND [delete_referential_action] = 0) AS [LlaveSinCascada],
       (SELECT COUNT(*) FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261130195050_AddUserDepartment') AS [Registrada],
       (SELECT COUNT(*) FROM [AUTHUSERS] WHERE [DepartmentId] IS NOT NULL) AS [UsuariosConDepartamento];
GO
