# Guía de arranque en servidor Ubuntu · Digipac 1.2.0 Beta (base de datos limpia)

Para un servidor Ubuntu con Docker y Docker Compose instalados y **sin datos previos**. Para actualizar una base que ya
tiene la 1.0.x se usa [PlanDespliegue_1.2.0.md](PlanDespliegue_1.2.0.md), no esta guía.

Verificado el 30/11/2026 en una base desechable: `000` + `001`…`022` sin errores (el `000` dos veces, sin efecto la
segunda), `DBCC CHECKDB` limpio, la API arrancó con `DB_APPLY_MIGRATIONS=false` sin migraciones pendientes, creó la
cuenta IT inicial y cargó el catálogo; el cambio de contraseña de la cuenta inicial desde otra cuenta IT funcionó.

---

## A. Despliegue limpio con Docker Compose

### A.1 Preparar el servidor

```bash
sudo apt-get update && sudo apt-get install -y git openssl
docker --version && docker compose version          # Docker 24+ y Compose v2
sudo ufw allow 4200/tcp                               # el sitio se publica en :4200 (ver A.6)
```
SQL Server 2022 necesita al menos 2 GB de RAM para su contenedor (4 GB o más en el servidor).

### A.2 Clonar la versión

```bash
sudo mkdir -p /opt/digipac && sudo chown "$USER" /opt/digipac
git clone --branch main https://github.com/DevOsConstrupac/DIGIPAC-V1.0.0.git /opt/digipac
cd /opt/digipac
git log -1 --oneline
```
El repositorio es privado: Git pide usuario de GitHub y un **token personal** (no la contraseña).

> Esta guía, el script `000_EsquemaBase_1.0.0.sql` y la versión 1.2.0 en `/api/health` llegaron a `main` después de la
> etiqueta `v1.2.0-beta` (`f46b3d1`). Usar `main` o la etiqueta posterior que se cree (`v1.2.0-beta.1`); la etiqueta
> `v1.2.0-beta` sola **no** trae el `000` y no sirve para una base limpia.

### A.3 Configurar `.env`

```bash
cp .env.example .env
chmod 600 .env
openssl rand -base64 48        # → JWT_SIGNING_KEY
nano .env
```

| Variable | Valor en el servidor |
|---|---|
| `APP_VERSION` | `1.2.0` |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `PUBLIC_URL` | `http://<IP-o-nombre-del-servidor>:4200` (CORS y enlace de restablecer contraseña) |
| `MSSQL_SA_PASSWORD` | Fuerte (12+ caracteres, mayúsculas, minúsculas, números y símbolo). **Sin `;` ni comillas**; un `$` se escribe `$$`. |
| `MSSQL_PID` | `Developer` solo para pruebas; en producción, la edición con licencia (`Express`, `Standard` o la clave). |
| `DB_NAME` | `LOGAPI_CON` |
| `DB_APPLY_MIGRATIONS` | **`false`** (la base se crea con los scripts, no la API) |
| `DB_SEED_SAMPLE_DATA` | `false` (sin datos de muestra) |
| `JWT_SIGNING_KEY` | La salida de `openssl rand -base64 48` |
| `BOOTSTRAP_ADMIN_USERNAME` / `BOOTSTRAP_ADMIN_EMAIL` | La cuenta IT inicial (p. ej. `it@construpac.com`) |
| `BOOTSTRAP_ADMIN_PASSWORD` | **Fuerte y propia** (12+ caracteres). Es la contraseña con la que entra IT la primera vez. |
| `PAC_SANDBOX_MODE` | `true` para pruebas (timbra sin validez fiscal) |
| `GOOGLE_MAPS_SERVER_KEY` / `GOOGLE_MAPS_BROWSER_KEY` | Opcionales; sin ellas los mapas y rutas no trazan |
| `SMTP_*` | Opcional; sin SMTP el «¿Olvidaste tu contraseña?» no envía correo (ver B.1) |

`.env` nunca se sube a Git (está en `.gitignore`).

### A.4 Levantar solo SQL Server y crear `LOGAPI_CON`

```bash
docker compose up -d sqlserver
docker compose ps                                    # esperar a "healthy" (30–60 s)

read -rsp "Contraseña SA: " SA; echo                 # la misma de MSSQL_SA_PASSWORD (si en .env pusiste $$, aquí va un solo $)
sql() { docker exec -e SQLCMDPASSWORD="$SA" digipac-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b "$@"; }

sql -d master -Q "IF DB_ID('LOGAPI_CON') IS NOT NULL THROW 50000, 'LOGAPI_CON ya existe: esta guia es solo para una base nueva', 1;
CREATE DATABASE [LOGAPI_CON] COLLATE SQL_Latin1_General_CP1_CI_AS; ALTER DATABASE [LOGAPI_CON] SET RECOVERY FULL;"
```
(Misma intercalación y modelo de recuperación que la `LOGAPI_CON` actual.)

### A.5 Aplicar los scripts en orden estricto (`000`, `001` … `022`)

```bash
cd /opt/digipac/Digipac/Digipac/Database
for f in 000_EsquemaBase_1.0.0.sql $(ls 0[0-2][0-9]_*.sql | grep -v '^000_' | grep -v '_Rollback\.sql$' | sort); do
  echo "== $f"
  docker cp "$f" digipac-sqlserver:/tmp/run.sql
  sql -d LOGAPI_CON -i /tmp/run.sql > "/tmp/digipac_$f.log" 2>&1 || { echo "FALLO en $f (ver /tmp/digipac_$f.log)"; break; }
done
docker exec -u root digipac-sqlserver rm -f /tmp/run.sql
```

| Script | Qué hace en una base nueva |
|---|---|
| `000_EsquemaBase_1.0.0.sql` | Esquema completo de la 1.0.x (27 migraciones). Imprescindible: sin él los demás no tienen tablas. |
| `001`, `003`, `004` | Sin efecto (lo que hacen ya viene en el `000`); se corren para conservar el orden. |
| `002_ImportMaterials.sql` | Carga el catálogo base (698 materiales con nombres genéricos y precio 0). Ver B.2, paso 6. |
| `005` … `022` | Funciones de la 1.1.0 y 1.2.0, en orden (del `008` en adelante cada uno se niega a correr si falta el anterior). |

Validación (todo debe cumplirse antes de seguir):
```bash
sql -d LOGAPI_CON -Q "SET NOCOUNT ON;
SELECT COUNT(*) AS Migraciones, MAX(MigrationId) AS Ultima FROM __EFMigrationsHistory;
SELECT COUNT(*) AS Materiales FROM MATERIALS;
DBCC CHECKDB (LOGAPI_CON) WITH NO_INFOMSGS;"
```
Esperado: `45` migraciones con última `20261130195050_AddUserDepartment` (son 45 y no 44 porque una migración antigua
registra también `20261108000830_SyncModelSnapshot`), `698` materiales y **ningún** mensaje de CHECKDB.

Respaldo de la base recién creada:
```bash
sql -d master -Q "BACKUP DATABASE [LOGAPI_CON] TO DISK = N'/var/opt/mssql/backup/LOGAPI_CON_inicial_120.bak' WITH COPY_ONLY, INIT, CHECKSUM;
RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/LOGAPI_CON_inicial_120.bak' WITH CHECKSUM;"
mkdir -p ~/respaldos && docker cp digipac-sqlserver:/var/opt/mssql/backup/LOGAPI_CON_inicial_120.bak ~/respaldos/
```

### A.6 Construir y levantar backend y frontend

```bash
cd /opt/digipac
docker compose build backend frontend                 # 5–10 min la primera vez
docker compose up -d backend frontend
docker compose ps                                      # los tres "healthy"
curl -s http://localhost:4200/api/health               # {"status":"Healthy","database":"Up","version":"1.2.0-beta",...}
docker logs digipac-backend 2>&1 | grep -iE "pendiente|Aplicando|fail|IT inicial"   # solo "Se creó el usuario IT inicial"
```
- El sitio queda en `http://<servidor>:4200` (el puerto está fijo en `docker-compose.yml`; `FRONTEND_PORT` no se usa).
- SQL Server solo escucha en `127.0.0.1:14333` del servidor; nunca queda expuesto a la red.
- Si la API no arranca y el log dice «migración(es) pendiente(s)», falta algún script de A.5: **no** cambiar
  `DB_APPLY_MIGRATIONS` a `true`; aplicar el script que falta.

Operación mínima:

| Tarea | Comando |
|---|---|
| Estado | `docker compose ps` · `curl -s localhost:4200/api/health` |
| Bitácora | `docker logs --tail 200 digipac-backend` |
| Reiniciar la app (sin tocar SQL) | `docker compose restart backend frontend` |
| Respaldo diario | el `BACKUP … WITH COPY_ONLY, INIT, CHECKSUM` + `VERIFYONLY` de A.5 con la fecha en el nombre, copiado fuera del servidor |
| Apagar todo | `docker compose stop` (los datos viven en el volumen `digipac-sqlserver-data`; **nunca** `docker compose down -v`) |

---

## B. Primer acceso y datos mínimos (día 1 en oficina)

### B.1 La cuenta IT inicial

- La crea la API en su primer arranque, **solo si no existe ningún usuario IT activo**: usuario
  `BOOTSTRAP_ADMIN_USERNAME`, correo `BOOTSTRAP_ADMIN_EMAIL`, contraseña `BOOTSTRAP_ADMIN_PASSWORD` del `.env`, rol IT y
  vista global (sin sucursal). No requiere ningún script manual: con A.5 y A.6 ya existe.
- **Cambiar su contraseña de inmediato.** Digipac no tiene pantalla de «cambiar mi contraseña»; el procedimiento es:
  1. Entrar con la cuenta inicial → «Usuarios y roles» → crear la cuenta IT **personal** del responsable (rol IT).
  2. Salir y entrar con la cuenta personal.
  3. En «Usuarios y roles», en la fila de la cuenta inicial, «Enlace de contraseña» → abrir el enlace y fijar una nueva
     (una cuenta no puede generarse su propio enlace).
  4. Opcional: desactivar la cuenta inicial (el sistema impide desactivar la última cuenta IT activa).
  Con SMTP configurado también sirve «¿Olvidaste tu contraseña?» con el correo de la cuenta.

### B.2 Datos mínimos, en este orden

Lo hace IT salvo que se indique. Sin estos datos los módulos responden «sin sucursal asignada» o quedan vacíos.

| # | Qué | Dónde (pantalla) | Por qué |
|---|---|---|---|
| 1 | **Sucursal o almacén principal**: clave, nombre, dirección, coordenadas y **prefijo de folio** (p. ej. `MTZ`) | «Almacenes» / «Sucursales» | Todo usuario operativo necesita sucursal; los folios (`MTZ-OC-000001`) salen del prefijo. |
| 2 | Segunda sucursal o almacén | Ídem | Para probar traspasos hacen falta al menos **dos**. |
| 3 | **Usuarios por rol** con su sucursal: Ventas (cajero), Compras, Inventario, Almacén, Contabilidad, Supervisor, Logística, Chofer; Dirección y Administración (solo consulta) | «Usuarios y roles» | Cada módulo y cada autorización depende del rol ([MatrizDeRoles.md](MatrizDeRoles.md)). Tras crear cada cuenta, «Enlace de contraseña» para que la persona fije la suya. |
| 4 | **Departamentos o áreas** con su encargado (Recepción, Caja, Ventas mostrador, Almacén…) | «Inventario → Insumos de oficina» → «Nuevo departamento» (IT o Inventario) | Insumos por área, aprobación de gastos por gerente y KPIs de jornada por área. |
| 5 | **Área de cada usuario** | «Usuarios y roles», selector debajo de la sucursal | Sin área, los KPIs lo agrupan como «Sin departamento». |
| 6 | **Catálogo de materiales**: el `002` deja 698 artículos genéricos con precio 0. Cargar el catálogo real con «Carga masiva de catálogo» (la plantilla y las reglas están en esa misma pantalla) o, para la prueba, editar al menos 10 artículos con descripción, costo y **precio** | «Inventario → Catálogo» | Sin precio la venta sale en $0; sin costo, la recepción y los reportes de costos no cuadran. |
| 7 | **Existencias iniciales** por sucursal | «Inventario» → «Cargar inventario de sucursales» | Sin existencia no hay venta ni traspaso. |
| 8 | **Insumos de oficina** por departamento, con mínimos | «Inventario → Insumos de oficina» / «Mis insumos» | Prueba de faltantes y resurtido. |
| 9 | **Proveedores** (RFC, régimen, CP, días de crédito, banco y CLABE) | «Compras» → panel «Proveedores» (IT o Compras) | Las OC, recepciones y facturas de proveedor los exigen. |
| 10 | **Cuentas de tesorería**: un banco y una caja chica con saldo inicial | «Tesorería y gastos» (Contabilidad) | Pagos a proveedor, sangrías de caja y pago de gastos salen de ahí. |
| 11 | **Categorías de gasto** (revisar las que trae el sistema) | «Tesorería y gastos» | Captura de gastos. |
| 12 | **Clientes** (uno de contado y uno con crédito) y lista de precios si se usa | «Clientes», «Listas de precios» | Venta a crédito, CFDI y portal del cliente. |
| 13 | Vehículos y chofer (solo si se prueba logística) | «Vehículos» | Cargas, rutas y entregas. |

Las **cajas** no son un catálogo: cada cajero (rol Ventas) abre su propio turno en «Caja por turno» con un fondo inicial.

---

## C. Ruta de prueba funcional para la oficina

Cada paso con su rol; marcar ✔ cuando se cumpla el resultado esperado.

1. **Sesiones y reloj checador** (todos)
   - Al entrar, la barra superior muestra el contador «0:00:0x · Activo».
   - Con la pestaña oculta pasa a «Pausado»; tras 5 min sin tocar nada, a «Inactivo».
   - Trabajar más de 60 min seguidos: la sesión **no** se corta (se renueva sola); sin actividad, avisa 5 min antes.
   - «Cerrar sesión» registra la salida. Administración e IT: «Reloj checador → Chequeo de jornada» muestra entradas,
     salidas, sesiones e IP. Dirección y Supervisor: «KPIs por área».
2. **Compras y recepción** (Compras, Inventario, Almacén)
   - Compras crea una OC a un proveedor → se aprueba → Almacén recibe parcial (aceptado y rechazado) → aparece el folio
     `{PREFIJO}-REC-…` y sube la existencia. Un costo más de 5 % distinto al de la OC pide motivo.
3. **Inventario y traspasos** (Inventario, Almacén)
   - Traspaso de la sucursal A a la B → aprobar → despachar → confirmar entrada en B con una diferencia → se registra lo
     que llegó y se levanta un hallazgo. Al filtrar la lista, las columnas no se mueven.
   - «Mis insumos»: registrar consumo hasta quedar bajo el mínimo → «Pedir resurtido sugerido» → surtir.
4. **Caja y ventas** (Ventas, Supervisor)
   - El cajero abre turno con fondo → venta de mostrador en efectivo y otra con tarjeta → venta a crédito a un cliente →
     factura CFDI (sandbox) → sangría al banco → cierre con arqueo ciego; una diferencia de más de $200 la aprueba el
     Supervisor.
5. **Cuentas por pagar y tesorería** (Contabilidad, Dirección o Administración)
   - Registrar la factura del proveedor de la recepción del paso 2 (XML, o captura manual autorizada) → match de 3 vías
     → pago desde el banco → el saldo del banco baja en el libro.
   - Gasto con foto del ticket → aprobación (hasta $5,000 el gerente del área o un Supervisor; más, Dirección) → pago.
6. **Tablero y reportes** (Dirección, Contabilidad, Compras)
   - «Tablero de Compras y Tesorería» con los datos de los pasos anteriores; exportar cada reporte a Excel. Dashboard de
     ventas y reportes PDF de inventario.
   - Comprobar el modo solo lectura: Dirección y Administración ven todo pero no pueden crear ni editar.

Al terminar la prueba, para arrancar «en limpio» con datos reales: respaldar la base de prueba y volver a crearla desde
A.4 (o restaurar `LOGAPI_CON_inicial_120.bak`) antes de capturar datos reales.
