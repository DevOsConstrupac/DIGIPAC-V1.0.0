# Despliegue autónomo de la API Digipac

Al arrancar, la API deja la base lista por sí sola (`Data/DatabaseInitializer.cs`, invocado desde `Program.cs`
antes de `app.Run()`). Es seguro reiniciar el contenedor o levantar varias réplicas sobre la misma base.

## Qué hace en cada arranque

1. **Migraciones** — `Database.MigrateAsync()`: crea la base y las tablas si no existen y aplica solo las
   migraciones pendientes (incluidas las de almacenes). EF Core toma un candado de migración en la base, así que
   dos réplicas simultáneas no las aplican dos veces.
2. **Reintentos** — si SQL Server aún no acepta conexiones (típico en `docker compose up`), reintenta con espera
   exponencial (2 s, 4 s, 8 s … hasta 30 s) un máximo de 10 intentos. Solo reintenta errores de conexión; un error
   de la migración falla de inmediato y la API no arranca (queda en la bitácora como `Critical`).
3. **Catálogo de materiales** — importa `Database/002_ImportMaterials.sql` solo si la tabla está vacía.
4. **Datos de demostración** — solo con `Database:SeedSampleData = true` (desarrollo).
5. **Usuario IT inicial** — se crea **solo** si no existe una cuenta con ese usuario/correo **y** no hay ningún
   usuario activo con rol IT (un Administrador no cuenta: es de solo lectura y no puede dar de alta usuarios). Nunca modifica usuarios existentes: no cambia contraseñas, no reactiva
   cuentas desactivadas, no duplica.

Los **roles** no son registros de la base: son las constantes de `Security/AppRoles.cs` (Administrator, Direction, IT,
Logistics, Supervisor, Sales, Inventory, Purchasing, Warehouse, Driver). Existen siempre; no hay nada que sembrar.

## Configuración

| Clave (`appsettings`) | Variable de entorno | Por defecto |
|---|---|---|
| `Database:ApplyMigrationsOnStartup` | `Database__ApplyMigrationsOnStartup` | `true` (`false` = solo verifica y se niega a arrancar si faltan migraciones) |
| `Database:StartupRetry:MaxAttempts` | `Database__StartupRetry__MaxAttempts` | `10` |
| `Database:StartupRetry:DelaySeconds` | `Database__StartupRetry__DelaySeconds` | `2` |
| `Auth:BootstrapUser:Username` | `Auth__BootstrapUser__Username` | `it@digipac.com` |
| `Auth:BootstrapUser:Email` | `Auth__BootstrapUser__Email` | el usuario, si es un correo |
| `Auth:BootstrapUser:Password` | `Auth__BootstrapUser__Password` | `Digipac#Inicio2026` ⚠️ |

> ⚠️ **La contraseña por defecto es pública** (está en este documento y en el código). Úsala solo para el primer
> inicio de sesión y cámbiala de inmediato, o mejor aún define `Auth__BootstrapUser__Password` antes del primer
> arranque. Cuando se usa la contraseña por defecto, la bitácora lo advierte con un `Warning`. Cambiar la variable
> después **no** cambia la contraseña de una cuenta ya creada.

## Ejemplo (docker compose)

```yaml
services:
  api:
    image: digipac-api
    environment:
      ConnectionStrings__DefaultConnection: "Server=sql;Database=Digipac;User Id=sa;Password=${SQL_PASSWORD};TrustServerCertificate=True"
      Auth__BootstrapUser__Password: "${DIGIPAC_IT_PASSWORD}"
    depends_on: [sql]
  sql:
    image: mcr.microsoft.com/mssql/server:2022-latest
```

## Pruebas

`Digipac.Tests/DatabaseInitializerTests.cs`: ejecutar la siembra dos veces no duplica, no sobrescribe una
contraseña cambiada, no reactiva una cuenta desactivada, respeta un IT/Administrador existente, y los reintentos
solo aplican a errores de conexión.
