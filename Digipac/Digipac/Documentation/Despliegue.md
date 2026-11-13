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
| `ForwardedHeaders:KnownNetworks` | `ForwardedHeaders__KnownNetworks__0`, `__1`… | vacío (solo se confía en loopback) |

> ⚠️ **La contraseña por defecto es pública** (está en este documento y en el código). Úsala solo para el primer
> inicio de sesión y cámbiala de inmediato, o mejor aún define `Auth__BootstrapUser__Password` antes del primer
> arranque. Cuando se usa la contraseña por defecto, la bitácora lo advierte con un `Warning`. Cambiar la variable
> después **no** cambia la contraseña de una cuenta ya creada.

## IP real del cliente detrás del proxy

En Docker, Nginx (`frontend`) recibe todas las peticiones y las reenvía a la API; sin ajuste, la API vería siempre
la IP de Nginx y los límites por IP (login, restablecer contraseña, portal público, errores del cliente) serían
**uno solo para toda la red**. `Program.cs` llama a `app.UseForwardedHeaders()` antes que cualquier otro middleware
(`Security/ForwardedHeadersSetup.cs`):

- Lee `X-Forwarded-For` y `X-Forwarded-Proto` **solo** si la petición viene de loopback o de una red listada en
  `ForwardedHeaders:KnownNetworks` (CIDR). En compose es la subred fija `DIGIPAC_SUBNET` (por defecto `172.30.10.0/24`).
- `ForwardLimit = 1`: toma solo la última IP agregada por Nginx; un `X-Forwarded-For` falsificado por el cliente se ignora.
- Una red mal escrita detiene el arranque con un error claro.

Si hay otro proxy delante de Nginx (balanceador, Cloudflare), la IP del cliente sería la de ese proxy: hay que
configurar Nginx con `real_ip_header`/`set_real_ip_from` para ese proxy.

## Ejemplo (docker compose)

El archivo completo es `docker-compose.yml` en la raíz del repositorio; las variables están en `.env.example`
(`cp .env.example .env`). Fragmento con lo esencial del arranque:

```yaml
services:
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      ACCEPT_EULA: "Y"
      MSSQL_SA_PASSWORD: ${MSSQL_SA_PASSWORD:?Define MSSQL_SA_PASSWORD en .env}
    volumes:
      - sqlserver-data:/var/opt/mssql
    healthcheck:
      test: ["CMD-SHELL", "/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P \"$${MSSQL_SA_PASSWORD}\" -C -b -Q \"SELECT 1\" -o /dev/null"]

  backend:
    build: ./Digipac/Digipac
    depends_on:
      sqlserver:
        condition: service_healthy
    environment:
      ConnectionStrings__DefaultConnection: "Server=sqlserver,1433;Database=${DB_NAME:-LOGAPI_CON};User Id=sa;Password=${MSSQL_SA_PASSWORD};TrustServerCertificate=True;Encrypt=True"
      Auth__Jwt__SigningKey: ${JWT_SIGNING_KEY:?Define JWT_SIGNING_KEY en .env}
      Auth__BootstrapUser__Password: ${BOOTSTRAP_ADMIN_PASSWORD:?Define BOOTSTRAP_ADMIN_PASSWORD en .env}
      ForwardedHeaders__KnownNetworks__0: ${DIGIPAC_SUBNET:-172.30.10.0/24}
    volumes:
      - backend-evidence:/app/App_Data

  frontend:
    build: ./Digipac/Digipac-Front   # Nginx: SPA + proxy /api y /hubs -> backend:8080
    depends_on:
      backend:
        condition: service_healthy
    ports:
      - "${FRONTEND_PORT:-8080}:80"
```

## Pruebas

`Digipac.Tests/DatabaseInitializerTests.cs`: ejecutar la siembra dos veces no duplica, no sobrescribe una
contraseña cambiada, no reactiva una cuenta desactivada, respeta un IT/Administrador existente, y los reintentos
solo aplican a errores de conexión.

`Digipac.Tests/ForwardedHeadersTests.cs`: detrás del proxy de confianza cada cliente conserva su IP, un remitente
fuera de la red no puede falsificarla, las entradas añadidas por el cliente se ignoran y una red inválida falla al arrancar.
