# Plan de despliegue 1.2.0 Beta a producción (`LOGAPI_CON` / `:4200`)

> **Estado (30/11/2026): preparado, NO ejecutado.** Nada de los pasos 2 a 7 se corre sin autorización explícita del
> responsable. Todo se validó antes en `DIGIPAC_PRUEBA` / `:4280` (ver [NotasDeVersion.md](NotasDeVersion.md) 1.2.0).

## 0. Resumen

| Qué | Producción hoy | Después |
|---|---|---|
| Imágenes | `digipac-api:1.0.1`, `digipac-front:1.0.1` | `digipac-api:1.2.0`, `digipac-front:1.2.0` (las 1.0.1 se conservan para revertir) |
| Base | `LOGAPI_CON` con las migraciones de la 1.0.1 | + los scripts pendientes de la tabla del paso 3 (todos aditivos) |
| Contenedores que se recrean | — | Solo `digipac-backend` y `digipac-frontend` (servicios `backend` y `frontend` del compose). **`digipac-sqlserver` no se reinicia.** |
| Corte estimado | — | 15–25 min sin API ni front (los scripts corren con la API detenida) |

Ventana sugerida: fuera de horario operativo. Avisar a los usuarios que al volver tendrán que iniciar sesión otra vez
(los tokens de la 1.0.1 no se pueden renovar).

## 1. Antes de la ventana (sin tocar producción)

1. Revisión y aprobación de la interfaz en `:4280`; `git commit` y etiqueta `v1.2.0-beta` (solo cuando el responsable lo pida).
2. Construir las imágenes **con etiqueta nueva**, desde Git Bash (`MSYS_NO_PATHCONV=1` evita que `/api` se convierta en
   una ruta de Windows). Construir no afecta a los contenedores en marcha:
   ```sh
   cd "/c/Users/Devops Construpac/Desktop/Dev Ops Construpac/LOGAPI-CON-V1.0.0"
   docker build -t digipac-api:1.2.0 Digipac/Digipac
   MSYS_NO_PATHCONV=1 docker build -t digipac-front:1.2.0 --build-arg APP_VERSION=1.2.0-beta --build-arg API_BASE_URL=/api \
     --build-arg "GOOGLE_MAPS_BROWSER_KEY=<de .env>" Digipac/Digipac-Front
   ```
3. Verificar que el bundle del front trae `apiBaseUrl:"/api"` (no `C:/Program Files/Git/api`).
4. Confirmar espacio para el respaldo: `docker exec digipac-sqlserver df -h /var/opt/mssql/backup`.

## 2. Detener la aplicación y respaldar `LOGAPI_CON` (requiere autorización)

```sh
docker compose stop backend frontend   # servicios del compose (contenedores digipac-backend y digipac-frontend); nadie escribe durante el respaldo y los scripts; SQL Server sigue arriba
```
```sql
BACKUP DATABASE [LOGAPI_CON] TO DISK = N'/var/opt/mssql/backup/LOGAPI_CON_pre120.bak' WITH COPY_ONLY, INIT, CHECKSUM;
RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/LOGAPI_CON_pre120.bak' WITH CHECKSUM;
```
Debe terminar con «The backup set on file 1 is valid». Si falla, **se detiene el despliegue** y se vuelve a levantar la
1.0.1 (`docker compose start backend frontend`). Copiar el `.bak` fuera del contenedor
(`docker cp digipac-sqlserver:/var/opt/mssql/backup/LOGAPI_CON_pre120.bak <respaldo externo>`).

## 3. Scripts SQL en orden (requiere autorización)

Primero, solo lectura, para saber qué falta:
```sql
SELECT MigrationId FROM [LOGAPI_CON].[dbo].[__EFMigrationsHistory] ORDER BY MigrationId;
```
Aplicar **en este orden** solo los que no aparezcan. Cada script es idempotente y termina con un SELECT de revisión;
del 008 en adelante además se niegan a correr si falta el anterior (`THROW 500NN`). El 005, 006 y 007 **no** lo
verifican: confirmar a mano en la consulta de arriba que el anterior ya está antes de correrlos.

| # | Script (`Digipac/Digipac/Database/`) | Migración |
|---|---|---|
| 005 | `005_AddBranchesReturnsReconciliationAndBureauConsent.sql` (solo si la 1.0.1 no la aplicó) | `20261119014513_AddBranchesReturnsReconciliationAndBureauConsent` |
| 006 | `006_AddCreditHistoryReviews.sql` | `20261123120000_AddCreditHistoryReviews` |
| 007 | `007_AddWarehouseFolioPrefixAndTraceability.sql` | `20261124195517_AddWarehouseFolioPrefixAndTraceability` |
| 008 | `008_AddMaterialHolds.sql` | `20261124212300_AddMaterialHolds` |
| 009 | `009_AddTransfersInTransitSuppliesAndFindings.sql` | `20261124221303_AddTransfersInTransitSuppliesAndFindings` |
| 010 | `010_AddDepartmentsAndSupplyReplenishment.sql` | `20261124225357_AddDepartmentsAndSupplyReplenishment` |
| 011 | `011_AddInventoryAuditOrders.sql` | `20261124235952_AddInventoryAuditOrders` |
| 012 | `012_AddDeliveryConsolidations.sql` | `20261125195544_AddDeliveryConsolidations` |
| 013 | `013_AddExtraordinaryRoutes.sql` | `20261125205301_AddExtraordinaryRoutes` |
| 014 | `014_AddDeliveryEvidencePolicy.sql` | `20261125220116_AddDeliveryEvidencePolicy` |
| 015 | `015_AddReturnGpsValidation.sql` | `20261126002121_AddReturnGpsValidation` |
| 016 | `016_AddSuppliersReceiptsAndCosts.sql` | `20261126035516_AddSuppliersReceiptsAndCosts` |
| 017 | `017_AddSupplierInvoicesAndPayments.sql` | `20261126065823_AddSupplierInvoicesAndPayments` |
| 018 | `018_AddTreasuryAndExpenses.sql` | `20261126193731_AddTreasuryAndExpenses` |
| 019 | `019_AddCashShifts.sql` | `20261127001022_AddCashShifts` |
| 020 | `020_AddReturnsAndQuarantine.sql` | `20261127043726_AddReturnsAndQuarantine` |
| 021 | `021_AddTimeClockAndSessions.sql` | `20261130054305_AddTimeClockAndSessions` |
| 022 | `022_AddUserDepartment.sql` | `20261130195050_AddUserDepartment` |

```sh
# Uno por uno; -b detiene en el primer error. Siempre -d LOGAPI_CON explícito.
docker cp Digipac/Digipac/Database/0NN_<nombre>.sql digipac-sqlserver:/tmp/0NN.sql
docker exec -e SQLCMDPASSWORD=*** digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b \
  -d LOGAPI_CON -i /tmp/0NN.sql
```
Al terminar: `DBCC CHECKDB (LOGAPI_CON) WITH NO_INFOMSGS;` sin errores, y la última fila de `__EFMigrationsHistory`
debe ser `20261130195050_AddUserDepartment`.

Si un script falla, no se sigue con el siguiente. Todos usan `XACT_ABORT` y transacción, así que el script fallido no
deja cambios a medias. Se decide entre corregir y reintentar o revertir (paso 7).

Ensayo recomendado (sin tocar `LOGAPI_CON`): restaurar `LOGAPI_CON_pre120.bak` como `LOGAPI_CON_DRYRUN120`, correr ahí la
lista completa y revisar, y después borrar esa copia. Así se probaron 021 y 022 sobre `DIGIPAC_PRUEBA`.

## 4. Configuración (`.env` de producción)

| Variable | Valor | Por qué |
|---|---|---|
| `APP_VERSION` | `1.2.0` | Las nuevas imágenes; las 1.0.1 quedan para revertir. |
| `DB_APPLY_MIGRATIONS` | **`false`** | Las migraciones ya se aplicaron a mano con respaldo; la API no debe aplicar nada sola. |
| `Auth__Session__AccessTokenMinutes` / `MaxSessionHours` / `WarningMinutes` | opcional (`60` / `10` / `5`) | Valores por omisión seguros; definirlos solo para cambiarlos. |
| `TimeClock__Enabled` / `IdleThresholdMinutes` / `HeartbeatSeconds` / `AutoClockOutMinutes` | opcional (`true` / `5` / `60` / `120`) | Ídem. `TimeClock__Enabled=false` apaga el reloj y el contador sin redesplegar. |

No cambian: `JWT_*`, cadena de conexión, SMTP, Google Maps ni `PUBLIC_URL`.
Para usar las variables opcionales hay que agregarlas al bloque `environment` del servicio `backend` en
`docker-compose.yml`; hoy el compose no las pasa y rigen los valores por omisión.

## 5. Levantar solo backend y frontend 1.2.0 (requiere autorización)

```sh
docker compose up -d --no-deps backend frontend   # --no-deps: no recrea ni reinicia digipac-sqlserver
```

## 6. Verificación posterior

1. `curl -s http://localhost:4200/api/health` → `200 {"status":"Healthy","database":"Up",...}`.
2. `docker ps`: `digipac-backend` y `digipac-frontend` healthy con `:1.2.0`; `digipac-sqlserver` con su tiempo de vida intacto.
3. `docker logs digipac-backend` sin errores ni «Applying migration» (confirma `DB_APPLY_MIGRATIONS=false`).
4. En el navegador (`:4200`): iniciar sesión con IT; ver el contador en la barra («Activo»); «Reloj checador» → pestañas
   «KPIs por área» y «Chequeo de jornada»; abrir «Inventario → Traspasos» y «Mis insumos» y filtrar (las columnas no se mueven).
5. Solo consultas en producción, salvo que el responsable autorice una operación de prueba.
6. IT asigna el área (departamento) de cada usuario en «Usuarios y roles» para que los KPIs por área tengan sentido.
7. A los 60–70 min, confirmar que las sesiones se renuevan solas (nadie es expulsado mientras trabaja).

## 7. Reversión

- **Solo la aplicación** (los scripts son aditivos y la 1.0.1 ignora las tablas y columnas nuevas): `APP_VERSION=1.0.1`,
  `DB_APPLY_MIGRATIONS` como estaba, y `docker compose up -d --no-deps backend frontend`.
- **También la base**: con la API detenida, correr los `_Rollback.sql` en orden inverso (022 → … → el primero aplicado) o
  restaurar `LOGAPI_CON_pre120.bak` (`RESTORE DATABASE … WITH REPLACE`), lo que pierde lo capturado después del respaldo.
  Requiere autorización explícita.

## 8. Lo que NO hace este plan

- No reinicia `digipac-sqlserver` ni toca otras bases.
- No borra datos ni usuarios; no siembra datos de muestra (`DB_SEED_SAMPLE_DATA` sigue en `false`).
- No lleva a producción los datos sintéticos de `DIGIPAC_PRUEBA`.
