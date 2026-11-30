# Despliegue autónomo de la API Digipac

> **Versión 1.0.1 Beta:** imágenes `digipac-api:1.0.1` y `digipac-front:1.0.1` (`APP_VERSION` en `.env`). Para actualizar
> sin tocar SQL Server: `docker compose build backend frontend` y `docker compose up -d --no-deps backend frontend`.
> Detalle, respaldo previo y reversión en [NotasDeVersion.md](NotasDeVersion.md).
> Entornos: producción local en **http://localhost:4200** (`LOGAPI_CON`) y demostración/pruebas en
> **http://localhost:4280** (`DIGIPAC_PRUEBA`); ver [Entornos y puertos](#entornos-y-puertos).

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
| `Pac:SandboxMode` | `PAC_SANDBOX_MODE` | `true` (UUID simulados, sin validez fiscal). Con `false` la API **no arranca** sin las tres siguientes |
| `Pac:ApiUrl` | `PAC_API_URL` | vacío (URL base del PAC) |
| `Pac:User` | `PAC_USER` | vacío |
| `Pac:Password` | `PAC_PASSWORD` | vacío · **secreto** |
| `Company:LegalName` · `Rfc` · `FiscalRegime` · `PostalCode` | `Company__LegalName`, `Company__Rfc`… | contribuyente de pruebas del SAT (`EKU9003173C9`, 601, 42501) |
| `Credit:MinimumScore` · `MaxDebtToIncomeRatio` · `DefaultCreditDays` | `Credit__MinimumScore`… | `600` · `1.0` · `30` |
| `Cfdi:RetryIntervalSeconds` | `Cfdi__RetryIntervalSeconds` | `60` (cola de reintento de timbrado) |
| `Cfdi:BackgroundStamping` | `Cfdi__BackgroundStamping` | `true`. El entorno de demo lo pone en `false` para que los CFDI con error sigan visibles hasta pulsar «Timbrar ahora». |
| `Credit:HistoryValidityDays` | `Credit__HistoryValidityDays` | `90`. Días que un historial crediticio entregado respalda evaluaciones. |
| `Credit:HistoryMaxReportAgeDays` | `Credit__HistoryMaxReportAgeDays` | `90`. Antigüedad máxima del documento al registrarlo. |
| `DemoData:Enabled` | `DemoData__Enabled` | `false` fuera de Development. Habilita `POST /api/dev/demo-data`; el entorno de demo lo activa. |
| `Auth:Session:AccessTokenMinutes` | `Auth__Session__AccessTokenMinutes` | `60` (5–240). Vida de cada token; con actividad se renueva en silencio, sin actividad vence (cierre por inactividad). 1.2.0. |
| `Auth:Session:MaxSessionHours` | `Auth__Session__MaxSessionHours` | `10` (1–16). Límite de jornada de la sesión; después hay que volver a iniciar sesión. |
| `Auth:Session:WarningMinutes` | `Auth__Session__WarningMinutes` | `5` (1–30). Aviso previo con «Seguir conectado». |
| `TimeClock:Enabled` | `TimeClock__Enabled` | `true`. Reloj checador (ver [NotasDeVersion.md](NotasDeVersion.md) 1.2.0 · 021). |
| `TimeClock:IdleThresholdMinutes` | `TimeClock__IdleThresholdMinutes` | `5` (1–60). Umbral activo / inactivo. |
| `TimeClock:HeartbeatSeconds` | `TimeClock__HeartbeatSeconds` | `60` (30–300). Latido del navegador. |
| `TimeClock:AutoClockOutMinutes` | `TimeClock__AutoClockOutMinutes` | `120`. Sin actividad por este tiempo, salida = última actividad. |

> Servidor nuevo con base limpia: [GuiaArranqueServidor_1.2.0.md](GuiaArranqueServidor_1.2.0.md) (script `000` + `001`…`022`).
> 1.2.0 sobre una base existente: seguir [PlanDespliegue_1.2.0.md](PlanDespliegue_1.2.0.md). Con `DB_APPLY_MIGRATIONS=true` (valor por
> omisión del compose) la API nueva aplicaría sola las migraciones 016–022 al arrancar; el plan las aplica a mano, con
> respaldo previo, y arranca la API con `DB_APPLY_MIGRATIONS=false`.

Detalle de facturación, crédito y CxC en [Contabilidad.md §7](Contabilidad.md#7-variables-de-entorno). La migración
`20261117012008_AddAccountingCfdiAndReceivables` se aplica sola en el siguiente arranque con
`Database__ApplyMigrationsOnStartup=true` (crea 7 tablas y agrega columnas nulas o con valor por omisión; no modifica
datos existentes).

> ⚠️ **La contraseña por defecto es pública** (está en este documento y en el código). Úsala solo para el primer
> inicio de sesión y cámbiala de inmediato, o mejor aún define `Auth__BootstrapUser__Password` antes del primer
> arranque. Cuando se usa la contraseña por defecto, la bitácora lo advierte con un `Warning`. Cambiar la variable
> después **no** cambia la contraseña de una cuenta ya creada.

**Sonda de vida:** `GET /api/health` (anónima) responde 200 `{"status":"Healthy","database":"Up",...}` o 503 si la base
no responde. Sirve para balanceadores y scripts; el detalle por componente está en `GET /api/system/health` (solo IT).

## Entornos y puertos

| | Producción local | Demostración / pruebas |
|---|---|---|
| URL | **http://localhost:4200** | **http://localhost:4280** o **http://127.0.0.1:4280** |
| Publicación del puerto | `0.0.0.0:4200` (`"4200:80"` en `docker-compose.yml`) | `127.0.0.1:4280` (solo este equipo) |
| Frontend (Nginx) | `digipac-frontend` (`digipac-front:1.0.1`) | `digipac-front-prueba` (`digipac-front:1.0.1` con `e2e/demo/digipac-prueba.conf` montado) |
| API | `digipac-backend` (`digipac-api:1.0.1`, 8080 solo dentro de `digipac-net`) | `digipac-api-prueba` (`digipac-api:1.0.1`, 8080 solo dentro de `digipac-net`) |
| Base de datos | `LOGAPI_CON` | `DIGIPAC_PRUEBA` |
| Cómo se levanta | `docker compose up -d --no-deps backend frontend` | `Digipac\e2e\demo\prueba_stack.ps1 up` |
| Configuración | `.env` de la raíz vía `docker-compose.yml` | `.env` de la raíz (JWT, SA, llaves de Google), con la base fija en `DIGIPAC_PRUEBA`, PAC Sandbox, `DemoData__Enabled=true` y `Cfdi__BackgroundStamping=false`. Sin `SMTP_*`. |

Notas:
- **SQL Server compartido:** `digipac-sqlserver` (publicado solo en `127.0.0.1:14333`) atiende a los dos entornos. Los
  scripts de demo nunca lo reinician; `reset_demo.ps1` restaura únicamente `DIGIPAC_PRUEBA`.
- **`DIGIPAC_E2E`:** es la base desechable de `e2e/run-accounting-e2e.ps1`. Se crea y se borra en cada corrida y no forma
  parte de la demo.
- **Mismo origen:** el frontend llama a la API por `/api` y a SignalR por `/hubs` en el mismo origen, a través del Nginx de cada
  entorno. Por eso no hace falta CORS adicional al abrir la app por IP o por `127.0.0.1`.
- **`.env.example`:** todavía trae `PUBLIC_URL=http://localhost:8080` y `FRONTEND_PORT=8080`. El `.env` vigente usa
  `PUBLIC_URL=http://localhost:4200`, y compose publica el 4200 fijo (Pendientes E-3).

### Entorno de demostración

Los scripts están en `Digipac/e2e/demo/`. Todos se niegan a trabajar fuera del entorno de pruebas.

| Archivo | Qué hace |
|---|---|
| `prueba_stack.ps1 up \| down` | Crea, recrea o elimina **solo** `digipac-api-prueba` y `digipac-front-prueba`. Usa las imágenes de pruebas `:1.0.1-dev` si existen (si no, `:1.0.1`); se puede forzar con `-ApiImage`/`-FrontImage`. `App_Data` vive en el volumen `digipac-prueba-appdata` (los PDF del historial crediticio sobreviven a cada `up`; `down` no lo borra). `up -PacOutage` simula una caída del PAC y solo se usa para sembrar CFDI con error. Desde 1.2.0 · 021 arranca la API con `Database__ApplyMigrationsOnStartup=false` (el esquema de `DIGIPAC_PRUEBA` solo cambia por script con respaldo previo; si falta una migración, la API no arranca y se muestra el log) y espera `GET /api/health` = 200. Las imágenes `:1.0.1-dev` se construyen con `docker build` directo; desde Git Bash hay que usar `MSYS_NO_PATHCONV=1`, o `--build-arg API_BASE_URL=/api` se convierte en una ruta de Windows. |
| `seed_demo.py [paso…]` | Siembra por la API real (usuarios, sucursales, unidad, clientes, **historial crediticio entregado** con y sin score y con PDF (`credit_histories`), crédito al límite, cancelación de CFDI, cotizaciones y rutas del Poniente). Es idempotente y guarda los ids en `demo_state.json`. `demo_api.py` solo acepta URLs `:4280`. |
| `reset_demo.ps1 -To lista \| pre [-KeepStopped]` | Detiene el entorno de demo, restaura `DIGIPAC_PRUEBA` desde `/var/opt/mssql/backup/DIGIPAC_PRUEBA_demo_lista_20261123.bak` (`lista`, con la migración 006 y los historiales) o `…_pre_demo_20261120.bak` (`pre`) y lo vuelve a levantar. También quedan `…_demo_lista_20261120.bak` y `…_pre_006_20261123.bak`. |
| `digipac-prueba.conf` | Nginx del frontend de demo (proxy a `digipac-api-prueba:8080`). |

Usuarios: `direccion`, `contabilidad`, `ventas`, `logistica`, `almacen` y `chofer` `.demo@digipac.local`, todos con la
contraseña `Demo#Digipac2026`. Existen **solo** en `DIGIPAC_PRUEBA`. Datos y recorrido de 18 pasos: [GuionDemo.md](GuionDemo.md).

### Compartir la demo en la red local

`prueba_stack.ps1` publica el frontend de demo solo en `127.0.0.1:4280`. Para que otra computadora de la oficina lo abra
en `http://<IP-de-este-equipo>:4280`, recrea **solo** el frontend de demo publicado en todas las interfaces. La API de
demo y los contenedores de producción no se tocan. Desde `Digipac\e2e\demo`:

```powershell
docker rm -f digipac-front-prueba
docker run -d --name digipac-front-prueba --network digipac-net -p 0.0.0.0:4280:80 `
  -v "${PWD}\digipac-prueba.conf:/etc/nginx/conf.d/digipac.conf:ro" digipac-front:1.0.1

# Una sola vez, en PowerShell como administrador y solo para redes privadas:
New-NetFirewallRule -DisplayName 'Digipac demo 4280' -Direction Inbound -Protocol TCP -LocalPort 4280 -Action Allow -Profile Private
ipconfig   # la IPv4 del adaptador de la oficina es la que se comparte
```

- **Google Maps:** agrega `http://<IP-de-este-equipo>:4280/*` a las restricciones de sitios web de la llave del navegador.
  Si no lo agregas, desde otras computadoras el mapa queda gris (`RefererNotAllowedMapError`).
- **Enlaces de recuperación de contraseña:** siguen apuntando a `http://localhost:4280`. De todos modos, la demo no envía correos.
- **Seguridad:** las contraseñas de demo están en esta documentación. Comparte el puerto solo en la red interna de
  confianza, durante la demo. Nunca publiques `14333` (SQL Server).
- **Volver a solo este equipo:** `.\prueba_stack.ps1 up` recrea los dos contenedores de demo en `127.0.0.1:4280`. Para
  cerrar el firewall: `Remove-NetFirewallRule -DisplayName 'Digipac demo 4280'`.
- **Producción:** ya se publica en `0.0.0.0:4200`. Para abrirla desde otra computadora se necesitan la misma regla de
  firewall en el puerto 4200 y el origen `http://<IP>:4200/*` en la llave de Google.
- **Sin verificar:** el acceso desde otra computadora de la red no se probó.

### Cambiar la configuración SMTP (correo de recuperación)

1. Edita las claves `SMTP_HOST`, `SMTP_PORT`, `SMTP_ENABLE_SSL`, `SMTP_USER`, `SMTP_PASSWORD` y `SMTP_FROM` en el `.env` de la raíz.
   Compose las pasa como `Email__Smtp__*`. Los pasos para obtener la contraseña de aplicación de Gmail están en el [README §1](../../README.md).
2. Desde la raíz, recrea **solo** el backend: `docker compose up -d --force-recreate --no-deps backend`. Un `docker restart`
   conserva las variables anteriores. `--no-deps` deja intactos `digipac-sqlserver` y `digipac-frontend`.
3. Comprueba con `docker logs digipac-backend` que aparezca la línea
   `SMTP smtp.gmail.com:587 (STARTTLS/SSL sí, usuario t***@gmail.com)` sin errores. Después, en **IT → Diagnóstico**, pulsa
   **«Enviar correo de prueba»**.

Así se aplicó el SMTP de Gmail en `digipac-backend` en la 1.0.1 Beta: la configuración se cargó, pero el envío real
todavía no se ha probado (Pendientes M-3).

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
      - "4200:80"                    # http://localhost:4200 (todas las interfaces)
```

## Pruebas

`Digipac.Tests/DatabaseInitializerTests.cs`: ejecutar la siembra dos veces no duplica, no sobrescribe una
contraseña cambiada, no reactiva una cuenta desactivada, respeta un IT/Administrador existente, y los reintentos
solo aplican a errores de conexión.

`Digipac.Tests/ForwardedHeadersTests.cs`: detrás del proxy de confianza cada cliente conserva su IP, un remitente
fuera de la red no puede falsificarla, las entradas añadidas por el cliente se ignoran y una red inválida falla al arrancar.
