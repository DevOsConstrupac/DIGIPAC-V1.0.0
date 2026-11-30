# Digipac · Notas de versión

> Versión vigente: **1.0.1 Beta** (19/11/2026). Pruebas: [ValidacionYPruebas.md](ValidacionYPruebas.md) §10 ·
> pendientes: [Pendientes.md](Pendientes.md) · despliegue: [Despliegue.md](Despliegue.md) · demostración: [GuionDemo.md](GuionDemo.md).
> Resultado: backend **383/383** y frontend **206/206** (38 archivos). Producción local en http://localhost:4200
> (`LOGAPI_CON`) y demo en http://localhost:4280 (`DIGIPAC_PRUEBA`).

## 1.2.0 Beta (en preparación) — Compras, proveedores, cuentas por pagar, tesorería, caja por turno y devoluciones

Migraciones 016–020 aplicadas y verificadas **solo en `DIGIPAC_PRUEBA`**, del 26 al 27/11/2026. En cada una: respaldo
`COPY_ONLY` + `CHECKSUM` con `RESTORE VERIFYONLY`, ensayo en una base desechable `DIGIPAC_DRYRUN_0NN` (aplicar dos
veces → revertir dos veces → reaplicar, `DBCC CHECKDB` y prueba de humo de la API), que se eliminó al terminar; luego,
con autorización, la misma secuencia en `DIGIPAC_PRUEBA`. `LOGAPI_CON` no tiene cambios. Todas son aditivas: columnas
nuevas con valor por omisión o NULL, y tablas nuevas. `DIGIPAC_PRUEBA` queda en `20261127043726_AddReturnsAndQuarantine`.

Pruebas (29/11/2026): backend **560/560** (SDK en contenedor, `--memory=2g`), frontend **289/289** (54 archivos),
`ng build --configuration production` correcto, con los mismos cuatro avisos de presupuesto de estilos de antes.
**Prueba integral 57/57** contra `DIGIPAC_PRUEBA`, en la API desechable `digipac-e2e-api` (`127.0.0.1:5199`, sin
migraciones automáticas ni semillas), que se eliminó al terminar. Recorre proveedor → OC → recepción con variación de
costo → factura con match de 3 vías y autorización → pago desde el banco → gasto con ticket aprobado y pagado → turno
con faltante aprobado → devolución con doble autorización y nota de crédito con IVA → tablero, reportes, Excel y alcance
por rol.

| Etapa | Cambio | Script · migración |
|---|---|---|
| 1 | **Proveedores y recepciones.** Alta, edición, baja y reactivación de proveedores (IT y Compras) con RFC, régimen, CP, días y límite de crédito, moneda, contacto y banco (CLABE con dígito verificador, enmascarada en pantalla y oculta en la bitácora). OC en MXN o USD con tipo de cambio. Cada recepción genera el documento **`{PREFIJO}-REC-000001`** con cantidades aceptadas y rechazadas, costo real e historial de costos. Una variación de más del 5 % contra la OC exige motivo, y el costo lo captura IT o Inventario, no Almacén. Póliza de provisión Dr 115.01 / Cr 201.02 (proveedores por facturar). Panel «Proveedores» en `/purchases`. | `016_AddSuppliersReceiptsAndCosts.sql` · `20261126035516` |
| 2 | **Cuentas por pagar** (`/payables`). Facturas de proveedor (`{PREFIJO}-FPR-000001`) con XML CFDI 3.3/4.0 obligatorio (RFC del emisor y del receptor, UUID no repetido), o captura manual con justificación que autorizan **solo** Dirección o Administración. Match de 3 vías OC–recepción–factura (tolerancia 1 % / $1): una diferencia mayor también se autoriza. Reclasificación 201.02 → 201.01. Pagos por transferencia o cheque aplicados a varias facturas, cancelación con reversa, programación de pagos y **antigüedad de saldos** con Excel. | `017_AddSupplierInvoicesAndPayments.sql` · `20261126065823` |
| 3 | **Tesorería y gastos** (`/treasury`). Cuentas de banco, caja chica y fondo (CLABE validada) con **libro inmutable**: depósitos, retiros, traspasos, reposición de caja chica, pagos a proveedor y reversa única. Gastos (`{PREFIJO}-GTO-000001`) con 10 categorías (601.84), CFDI o foto del ticket obligatorios para enviar, aprobación por monto (hasta $5,000 el gerente del departamento o un Supervisor; más, solo Dirección o Administración) y nunca por quien lo capturó; pago desde una cuenta de tesorería. Conciliación de los cargos del banco contra tesorería (±3 días). El pago a proveedor puede salir de una cuenta de tesorería. | `018_AddTreasuryAndExpenses.sql` · `20261126193731` |
| 4 | **Caja por turno** (`/cash-register`). Un turno abierto por cajero, con fondo inicial propio, ingresos y sangrías (la sangría al banco entra a tesorería), arqueo **ciego por denominación** y efectivo, tarjeta y transferencia declarados. Una diferencia de más de $200 exige motivo y la aprueba un Supervisor, Dirección o Administración, nunca el propio cajero. Compatible con los cortes por sucursal y día (`CashRegister:RequireOpenShift=false`). | `019_AddCashShifts.sql` · `20261127001022` |
| 5 | **Devoluciones y cuarentena** (`/supplier-returns`). Devolución a proveedor (`{PREFIJO}-DPR-000001`) de recepciones facturadas en MXN, con **doble autorización** y salida del kárdex (Dr 201.01 / Cr 115.01). Buscador de recepciones por folio REC o de factura, documento del proveedor o razón social. El saldo a favor lo aplica Contabilidad: a una factura abierta del proveedor, en cuyo caso la nota de crédito baja la factura **con el IVA** a la tasa de la factura de origen y cancela en proporción el IVA pendiente, o como reembolso a tesorería si la factura de origen ya está pagada. Devoluciones de cliente con motivo y casilla «dañado»: lo dañado va a **cuarentena** (no a existencia) y ahí se regresa a existencia, se da de baja o se devuelve al proveedor. Las devoluciones de cliente de más de $3,000 las autorizan Contabilidad, Supervisor o dirección, y el reembolso en efectivo no puede superar lo que hay en el turno abierto. | `020_AddReturnsAndQuarantine.sql` · `20261127043726` |
| 6 | **Tablero de Compras y Tesorería** (`/purchasing-reports`, sin cambios de esquema). Resumen de lo recibido, OC abiertas, recibido sin facturar, CxP vencida y a 7 días, pagado, alertas de variación de costo, saldo a favor y cuarentena; bancos, cajas, gastos por aprobar y pagados, turnos y cortes con diferencia. Reportes **compras por proveedor**, **variación de costos** (contra la OC y el costo promedio previo), **gastos por sucursal, departamento y categoría** y **cortes de caja y diferencias**, cada uno con Excel. Compras ve solo compras y su sucursal; tesorería, gastos y cortes, solo Contabilidad, Supervisor y dirección. API `GET /api/reports/purchasing/{dashboard,by-supplier,cost-variance,expenses,cash-cuts}` y `…/export`. | — |

Permisos y reglas por rol: [MatrizDeRoles.md](MatrizDeRoles.md#compras-proveedores-cuentas-por-pagar-tesorería-caja-y-devoluciones-120-beta-scripts-016020).

Configuración nueva (valores por omisión): `Purchasing:CostVarianceTolerancePercent=5`, `Payables:MatchTolerancePercent=1`,
`Payables:MatchToleranceAmount=1`, `Expenses:DirectionThresholdMxn=5000`, `CashRegister:DifferenceThresholdMxn=200`,
`CashRegister:RequireOpenShift=false` y `Returns:ApprovalThresholdMxn=3000`.

Cambios de comportamiento a comunicar:
- Una recepción con costo fuera de tolerancia ya no pasa sin motivo, y Almacén ya no puede capturar costos ni tipo de cambio.
- Una factura de proveedor sin XML, o que no cuadra con lo recibido, no se puede pagar hasta que la autoriza Dirección.
- Un gasto sin comprobante no se envía a aprobación.
- Con turno abierto, las ventas en efectivo del cajero se asignan a su turno. Sin turno, siguen en el corte de la sucursal
  y el día.
- El material que el cliente devuelve dañado ya no regresa a existencia: queda en cuarentena para revisión.

Limitaciones conocidas: las devoluciones a proveedor en USD están bloqueadas. El reembolso de una devolución a proveedor
exige que la factura de origen esté pagada; si no, se aplica a esa factura. Los gastos pagados del cajón se registran
por Gastos o caja chica, no como retiro del turno.

Respaldos en `/var/opt/mssql/backup/`: `DIGIPAC_PRUEBA_pre016.bak` … `DIGIPAC_PRUEBA_pre020.bak` (antes del ensayo), sus
`_apply.bak` (antes de aplicar) y `DIGIPAC_PRUEBA_pre_e2e_compras.bak` (29/11/2026, antes de la prueba integral, con
`RESTORE VERIFYONLY` correcto). La prueba integral dejó en `DIGIPAC_PRUEBA` datos sintéticos de dos corridas (la primera
se detuvo en la recepción porque el script no mandaba el motivo de la variación):
- Proveedores `E2EC-1EC` y `E2EC-EDF`.
- `MTZ-OC-000003` (aprobada, sin recibir) y `MTZ-OC-000004` (recibida, `MTZ-REC-000001`).
- La factura `MTZ-FPR-000001`, con saldo de $567.20.
- Los bancos `E2E-I1EC` ($19,000) y `E2E-IEDF` ($18,500).
- Los gastos pagados 1 y 2 ($1,000 cada uno).
- Los turnos 6 y 7 de `ventas.demo` (cerrados con faltante de $400 aprobado).
- La devolución `MTZ-DPR-000001` (saldo a favor de $136).
- El usuario sin acceso `e2e.compras@digipac.test` (Compras, MTZ).

Para volver al estado anterior, restaura `DIGIPAC_PRUEBA_pre_e2e_compras.bak` con la API de demostración detenida.

### Sesión estable, reloj checador y `GET /api/health` (script 021, 30/11/2026)

**Por qué:** el token duraba 30 minutos fijos y no se renovaba. A la media hora la sesión se cortaba aunque el usuario
estuviera trabajando o en plena demostración (la siguiente petición respondía 401 y mandaba al login).

**Sesión (configurable, `Auth:Session:*`):**

| Clave | Por omisión | Rango | Qué hace |
|---|---|---|---|
| `Auth:Session:AccessTokenMinutes` | 60 | 5–240 | Vida de cada token. Con actividad, el cliente lo renueva en silencio (`POST /api/auth/refresh`) cuando le queda menos de la mitad. Sin actividad no se renueva: ese es el cierre por inactividad. |
| `Auth:Session:MaxSessionHours` | 10 | 1–16 | Límite de jornada de la sesión desde el inicio de sesión. Ninguna renovación pasa de ahí; después hay que volver a entrar. |
| `Auth:Session:WarningMinutes` | 5 | 1–30 | Aviso previo: «¿Sigues ahí?» con cuenta regresiva y botón **Seguir conectado** (o, al llegar al límite de jornada, «Tu jornada de sesión está por terminar», sin opción de extender). |

- **Actividad real:** teclado, ratón, toque o scroll con la pestaña visible, navegación entre pantallas y operaciones (POST/PUT/PATCH/DELETE). Las peticiones de fondo (notificaciones, latidos) no cuentan.
- **Cierre limpio:** «Cerrar sesión» y el cierre automático llaman a `POST /api/auth/logout`. La API termina la sesión (`SESIONESUSUARIO`) y registra la salida en el reloj checador. Un token de una sesión cerrada ya no se puede renovar, aunque siga vigente hasta su vencimiento (como máximo `AccessTokenMinutes`).
- **Se mantienen:** la revalidación de cuenta activa y rol en cada petición (caché de 30 s), el bloqueo de escritura de Administración y Dirección (refresh, logout y latido son las únicas excepciones nuevas) y el límite de intentos de login.
- Las sesiones abiertas antes de esta versión no tienen `dgp_sid`: no se renuevan y piden iniciar sesión una vez al vencer.
- **Pestañas:** cada pestaña tiene su propia sesión (sessionStorage). El reloj checador las une en un solo periodo por usuario.

**Reloj checador (configurable, `TimeClock:*`):**

| Clave | Por omisión | Rango | Qué hace |
|---|---|---|---|
| `TimeClock:Enabled` | true | — | Apagado, no registra nada (el reporte sigue mostrando lo histórico). |
| `TimeClock:IdleThresholdMinutes` | 5 | 1–60 | Umbral entre **activo** e **inactivo**. |
| `TimeClock:HeartbeatSeconds` | 60 | 30–300 | Cada cuánto manda el cliente su latido (`POST /api/time-clock/heartbeat`). |
| `TimeClock:AutoClockOutMinutes` | 120 | umbral–720 | Sin actividad por este tiempo, el periodo se cierra con salida = última actividad. |

- **Entrada:** al iniciar sesión, o con la primera actividad después de un cierre por inactividad. **Salida:** al cerrar sesión; si el usuario tiene otra sesión abierta, al cerrar la última. Puede haber varios periodos por día, pero solo uno abierto por usuario (índice único filtrado).
- **Clasificación:** cada intervalo entre dos actividades reales cuenta como **activo** si dura hasta el umbral y como **inactivo** completo si lo supera. Ejemplo con umbral de 5 min: actividad a las 9:00, 9:03 y 9:20 → 3 min activos y 17 min inactivos.
- **Último tramo:** con «Cerrar sesión», la salida es la hora del cierre y el último tramo se clasifica con la misma regla. Con cierre por inactividad o fin de jornada, la salida es la última actividad. Si la siguiente actividad cae en otro día de negocio (America/Merida), el periodo del día anterior se cierra en su última actividad.
- El umbral se guarda en cada periodo, así que cambiarlo no recalcula lo ya registrado.
- **Latido:** manda «hace cuántos segundos hubo actividad» (o `null`). El servidor acepta como máximo 2.5 latidos de retraso y no escribe latidos sin actividad que lleguen a menos de 20 s del anterior.
- **Privacidad:** solo se guardan instantes y contadores, nunca qué teclas, pantallas o datos tocó el usuario. Sesiones: IP y navegador, recortado a 256 caracteres.
- **Límite conocido:** la actividad la reporta el cliente oficial; un cliente alterado podría simularla. Es una medida de uso, no un control antifraude.
- **Pantalla** `/time-clock`, con tarjeta «Reloj checador» en el panel:
  - «Mi jornada» (todos): estado (Activo / Inactivo / Sin entrada), entrada, tiempo activo e inactivo del periodo en curso y los últimos 7 días.
  - «Reporte por usuario» (IT, Administración, Dirección y Supervisión): resumen del periodo, totales por usuario, detalle por usuario y fecha con sus periodos y motivo de cierre, búsqueda y Excel de dos hojas. Supervisión ve solo su sucursal.
  - API: `GET /api/time-clock/me`, `GET /api/time-clock/report` y `…/report/export` (hasta 93 días).

**Sonda pública `GET /api/health`** (anónima): responde `{"status":"Healthy","database":"Up",...}` con 200, o 503 si la
base no responde. Sin datos de negocio. El detalle por componente sigue en `api/system/health`, solo para IT.

**Script `021_AddTimeClockAndSessions.sql`** · migración `20261130054305_AddTimeClockAndSessions`:
- Solo aditiva: tablas `SESIONESUSUARIO` y `RELOJCHECADOR`, 5 índices (1 único filtrado) y 3 llaves foráneas.
- `RELOJCHECADOR` no borra en cascada: el historial se conserva aunque se desactive el usuario.
- Reversión: `021_AddTimeClockAndSessions_Rollback.sql`.
- Aplicación:
  - Respaldo `DIGIPAC_PRUEBA_pre021.bak` (`COPY_ONLY` + `CHECKSUM`, `VERIFYONLY` correcto).
  - Ensayo en `DIGIPAC_DRYRUN_021`: aplicar ×2, revertir ×2, reaplicar, `CHECKDB` limpio, prueba de humo 25/25. La base de ensayo se eliminó.
  - Con autorización: respaldo `DIGIPAC_PRUEBA_pre021_apply.bak` y la misma secuencia en `DIGIPAC_PRUEBA`, con `CHECKDB` limpio.
- `DIGIPAC_PRUEBA` queda en `20261130054305`. `LOGAPI_CON` no tiene cambios.

**Pruebas:**
- Backend **578/578**, en el SDK en contenedor con `--memory=2g`. Hay 18 nuevas en `TimeClockTests`, y `RoleGovernanceTests` incluye las 3 excepciones nuevas.
- Frontend **301/301**, 56 archivos. Hay 12 nuevas en `session-keeper.spec.ts` y `time-clock-page.spec.ts`.
- `ng build --configuration production` correcto, con los mismos cuatro avisos de estilos.
- Prueba de humo **25/25** contra `http://localhost:4280/api`, más revisión en pantalla: inicio de sesión, tarjeta, «Mi jornada», reporte de Supervisión limitado a su sucursal, latido y «Cerrar sesión» con salida registrada.

**Entorno de demostración:**
- `prueba_stack.ps1` ahora arranca la API con `Database__ApplyMigrationsOnStartup=false`. Los cambios de esquema en `DIGIPAC_PRUEBA` solo entran por su script, con respaldo previo. Si a la base le falta una migración, la API no arranca y el script muestra el log.
- `reset_demo.ps1` restaura respaldos anteriores a la 016; después de usarlo hay que volver a aplicar los scripts 016–021.
- El script espera `GET /api/health` = 200.

**Datos sintéticos que quedan en `DIGIPAC_PRUEBA`:**
- `e2e.reloj.ventas@digipac.test` (Ventas) y `e2e.reloj.super@digipac.test` (Supervisor), los dos de la sucursal 1, con contraseña aleatoria que no se guardó.
- Sus sesiones y periodos del reloj checador.
- Un periodo de `direccion.demo` abierto por la prueba del latido de solo lectura, que se cerrará solo por inactividad.

**Nota:** `e2e.compras@digipac.test` también tiene contraseña aleatoria. Para entrar con alguno de estos usuarios, IT
genera un enlace de restablecimiento en «Usuarios y roles».

### Arranque en servidor nuevo y versión 1.2.0 (30/11/2026)

- `Database/000_EsquemaBase_1.0.0.sql`: esquema base (27 migraciones de la 1.0.x) para crear una base **vacía** solo con
  scripts; antes no existía y `001`…`022` no bastaban. Verificado: `000` → `001`…`022` → CHECKDB → la API arranca con
  `DB_APPLY_MIGRATIONS=false`. Guía completa: [GuiaArranqueServidor_1.2.0.md](GuiaArranqueServidor_1.2.0.md).
- La API reporta `1.2.0-beta` (`Digipac.csproj`; antes decía 1.0.1) y el front `1.2.0`; `.env.example` trae
  `APP_VERSION=1.2.0` y `DB_APPLY_MIGRATIONS=false`, y el compose usa `1.2.0` por omisión.
- Etiquetas en GitHub: `v1.0.0` y rama `release/1.0.0` (en `5828376`, respaldo previo a 1.2.0) y `v1.2.0-beta` (en `f46b3d1`).

### Tablas estables, contador en la barra y chequeo de jornada con KPIs por área (script 022, 30/11/2026)

**Tablas y botones estables (todo el frontend)**
- Causa del desacomodo en «Mis insumos», «Traspasos» y otras 10 tablas: la celda de acciones (`<td class="actions">`)
  recibía `display: flex` y dejaba de comportarse como celda; el renglón perdía la alineación. Ahora los botones van en
  `<div class="cell-actions">` y una regla global mantiene la celda como celda, sin partir los botones en dos líneas.
- «Traspasos» y «Mis insumos» usan columnas de ancho fijo (`data-table--fixed` + `colgroup`): al filtrar, paginar o abrir
  el detalle los encabezados ya no se recorren (medido en `:4280`: 0 px de desplazamiento).
- Unos 30 botones que cambiaban su texto al cargar («Actualizar» → «Actualizando…») conservan su texto y su ancho y
  muestran un indicador (`aria-busy`); los botones dentro de tablas ya no «brincan» al pasar el ratón; la barra de
  desplazamiento reserva su espacio (`scrollbar-gutter`) para que la página no se mueva de lado al cargar renglones.

**Contador en la barra superior (todas las pantallas)**
- Tiempo activo acumulado hoy (`h:mm:ss`) y estado: **Activo** (hubo actividad dentro del umbral), **Inactivo** (más del
  umbral sin actividad: el contador se detiene) o **Pausado** (pestaña oculta o sin periodo abierto). Lleva a «Mi jornada».
- Arranca con `GET /api/time-clock/current` y se sincroniza en cada latido (cada minuto) con el acumulado del día que
  calcula la API (`todayActiveSeconds`, `todayIdleSeconds`). Entre latidos avanza localmente con la misma regla; si un hueco
  supera el umbral, el siguiente latido lo corrige como inactivo.

**Módulo de chequeo de jornada y KPIs**
- «Chequeo de jornada» (solo **IT y Administración**): detalle por usuario y día con área y actividades, periodos,
  **sesiones por usuario** (inicio, fin, motivo de cierre, renovaciones, límite de jornada, IP y navegador) y Excel.
  Dirección y Supervisión ya no ven este detalle.
- «KPIs por área» (RH y gerencia): personas, % de tiempo activo, activo promedio por jornada, entrada promedio, con sesión
  abierta; tablas por área, por persona y por día. Alcance: IT, Administración y Dirección todas las sucursales;
  Supervisión su sucursal; el encargado de un departamento, solo su gente. Detalle en [MatrizDeRoles.md](MatrizDeRoles.md).
- «Usuarios y roles»: IT asigna el área (departamento) de cada usuario debajo de su sucursal. Si cambia la sucursal y el
  departamento era de la anterior, el área se limpia.

**Script 022** (`Database/022_AddUserDepartment.sql`, migración `20261130195050_AddUserDepartment`): solo agrega
`AUTHUSERS.DepartmentId` (int NULL), su índice y la llave a `DEPARTAMENTOS` sin cascada. Respaldo
`DIGIPAC_PRUEBA_pre022.bak` (`COPY_ONLY` + `VERIFYONLY` válido); ensayo en una copia desechable (aplicar ×2, revertir ×2,
reaplicar, CHECKDB limpio, la llave rechaza departamentos inexistentes); aplicado en `DIGIPAC_PRUEBA`. Pendiente en
`LOGAPI_CON`: ver [PlanDespliegue_1.2.0.md](PlanDespliegue_1.2.0.md).

**Pruebas:** backend 589/589 (11 nuevas en `TimeClockInsightsTests`); frontend 306/306 en 57 archivos; build de producción
correcto (dentro de la imagen); humo 022 32/32 vía `:4280`; revisión en pantalla de «Mis insumos», «Traspasos», contador
y módulo con Inventario y Administración.

**Datos sintéticos que quedan en `DIGIPAC_PRUEBA`** (contraseñas aleatorias que no se guardaron; IT puede generar un enlace
de restablecimiento): usuarios `e2e.k22.*`, `e2e.k22b.*` (Ventas, encargado con rol Ventas, Supervisor, Administración) y
`e2e.ui22.inv` / `e2e.ui22.admin`; departamentos «E2E Recepción C75E» y «E2E Recepción E0A0» (sucursal 1, el primero con
2 insumos configurados); sus sesiones y periodos del reloj checador. La prueba de humo de 021 ya no aplica tal cual: su
paso «Supervisión ve el reporte» ahora responde 403 por diseño.

## 1.1.0 Beta (en preparación) · parte 2 — Logística avanzada: consolidación, rutas extraordinarias, evidencia y retorno con GPS

Migraciones 012–015 aplicadas y verificadas (respaldo `COPY_ONLY` + `CHECKSUM` y `RESTORE VERIFYONLY` → aplicar →
reaplicar sin efecto → revertir dos veces → reaplicar) **solo en `DIGIPAC_PRUEBA`**; `LOGAPI_CON` sin cambios. Antes, cada
script se probó en una base desechable (`DIGIPAC_DRYRUN_0NN`) que se eliminó al terminar. Todas son aditivas.
Pruebas: backend **507/507**, frontend **251/251**; prueba integral de punta a punta **45/45** contra `DIGIPAC_PRUEBA`
(25/11/2026, API temporal en contenedor aislado, sin migraciones automáticas, timbrado CFDI ni procesos en segundo plano;
el contenedor se eliminó al terminar).

| Etapa | Cambio | Script |
|---|---|---|
| 1 | **Consolidación tipo Mercado Libre** (`{PREFIJO}-CON-000001`): pedidos del mismo cliente y la misma dirección normalizada, a **≤ 150 m**, se agrupan en una sola parada. Sugerencias automáticas, alta manual, quitar pedidos y cancelar. Un pedido pertenece a un solo consolidado abierto; un consolidado no se separa entre cargas. Panel «Consolidación» en Rutas. | 012 |
| 2 | **Rutas extraordinarias y urgentes** (`{PREFIJO}-REX-000001`): motivo, justificación (≥ 15 caracteres), prioridad, unidad y chofer con revisión de disponibilidad y capacidad. Aprobación por Supervisor o Logística con **cuatro ojos** (nunca quien la solicitó). La extraordinaria **no sale** sin aprobación; la urgente sale y queda pendiente de aprobación posterior (el mismo día). Línea de tiempo solicitada → aprobada → en ruta → cerrada, avisos al chofer y a la sucursal, reporte por motivo y km. `LOADS.RouteKind` (Regular / Extraordinary / Urgent). | 013 |
| 3 | **Evidencia fotográfica obligatoria**: la entrega completa, **parcial** o en masa exige al menos una foto de tipo «Entrega» tomada en la etapa en ruta; la **recogida en sucursal** (`DeliveryMethod = Pickup`, casilla en la venta) está exenta. Cada foto guarda SHA-256, GPS y precisión, hora del dispositivo y del servidor, quién la subió, carga, parada, consolidado y estatus del pedido. Se valida el contenido real (JPEG/PNG/WebP, máx. 10 MB) y se rechaza la misma foto en otra entrega, salvo dentro del mismo consolidado. El Supervisor puede autorizar cerrar sin foto, con motivo, y eso levanta una **incidencia** (`{PREFIJO}-INC-000001`, tabla `INCIDENCIASLOGISTICA`) que Logística o Supervisión resuelven con cuatro ojos. El chofer solo ve y descarga las fotos de su carga. Panel «Incidencias» en Rutas. | 014 |
| 4 | **Retorno de unidades con cierre previo y validación GPS**: antes de liberar la unidad se revisan las paradas (cada pedido que sigue a bordo se confirma y vuelve a Logística como Devuelto), el material no entregado declarado (obligatorio si quedan pedidos a bordo o hubo parciales) y una lectura GPS **reciente (≤ 10 min) y precisa (±100 m)** a **≤ 300 m** de la sucursal o almacén de llegada. Sin GPS válido o fuera de rango solo el Supervisor autoriza, con motivo, y se levanta una incidencia automática (`ReturnWithoutGps` / `ReturnOutOfRange`). La carga guarda posición real, precisión, distancia, hora de la lectura, resultado y autorización. Nuevo `POST /api/Loads/{id}/return/checklist` (no guarda nada). | 015 |

Cambios de comportamiento a comunicar:
- La **entrega parcial** ahora también exige foto de entrega (o autorización del supervisor).
- El **retorno** exige estar en la sucursal con buena señal; desde una computadora de oficina la ubicación suele faltar o
  ser imprecisa y hará falta la autorización del supervisor. Conviene registrarlo desde el celular, ya en la sucursal.
- `LOADS.ReturnLatitude/ReturnLongitude` guardan la posición real del dispositivo; antes, sin lectura, se copiaba la de la
  sucursal. Las cargas ya retornadas no se modifican.

Respaldos en `/var/opt/mssql/backup/`: `DIGIPAC_PRUEBA_pre012.bak` … `DIGIPAC_PRUEBA_pre015.bak` y
`DIGIPAC_PRUEBA_pre_e2e_logistica.bak`. La prueba integral dejó en `DIGIPAC_PRUEBA` cuatro ventas de prueba
(`MTZ-VENTA-000023` a `000026`), las cargas 12 y 13, `MTZ-CON-000001`, `MTZ-REX-000001`, `MTZ-INC-000001/000002`
(resueltas) y el usuario sin acceso `e2e-supervisor-0001` (Supervisor, MTZ).

## 1.1.0 Beta (en preparación) — Inventario, almacenes, traspasos, insumos y auditorías

Migraciones 007–011 aplicadas y verificadas (aplicar → revertir → reaplicar) **solo en `DIGIPAC_PRUEBA`**, cada una con
respaldo `COPY_ONLY`; `LOGAPI_CON` sin cambios. Pruebas: backend **451/451**, frontend **230/230**.

| Etapa | Cambio | Script |
|---|---|---|
| 1 | Prefijo de folio por almacén `{PREFIJO}-{TIPO}-{000000}` (VENTA, TR, TRA, TRI, REQ, SOL, OC, COT, DEV, CARGA, MOV, APT, HAL, RSI, AUD); el kárdex guarda prefijo y folio del documento; búsqueda de trazabilidad por folio. Los folios emitidos no se reescriben. | 007 |
| 2 | Apartado físico (APARTADOS): Por apartar → Apartado (ubicación, responsable) → **Listo para revisión o conteo de material** → Verificado; cierres automáticos desde el kárdex (entregado, liberado, traspasado). | 008 |
| 3 | Traspasos de mercancía e insumos: solicitar → aprobar → despachar (**en tránsito, ya es inventario del destino**) → confirmar entrada con lo real; diferencias se ajustan y levantan hallazgo. Insumos por almacén. | 009 |
| 4 | Departamentos con encargado (cualquier rol), insumos por departamento con mínimo / reorden / objetivo, resurtido desde la existencia general y revisión diaria que avisa al encargado; vista **Mis insumos**. | 010 |
| 5 | Órdenes de auditoría y conteo (cíclico, total, insumos) con conteo ciego, texto de hallazgo por partida, cierre con hallazgos y ajustes con cuatro ojos; recordatorios; reporte de hallazgos por sucursal e inventario con Excel. | 011 |

Procesos en segundo plano nuevos: `SupplyReplenishmentWorker` (`Inventory:SupplyAlerts:Hour`, 8 h) y
`AuditReminderWorker` (`Inventory:AuditReminders:Hour`, 7 h; `DaysBefore`, 1).

## 1.0.1 Beta — 19/11/2026

### Cambios funcionales

| Área | Cambio | Archivos |
|---|---|---|
| Contabilidad · Monitor fiscal SAT | El detalle de cada CFDI se abre **dentro de su propia fila**, justo debajo del comprobante, y ya no al final de la página. Incluye importes, intentos de timbrado, PAC, el error, la corrección del receptor y la cancelación. El botón cambia entre «Detalle» y «Ocultar» (`aria-expanded`), y abrir otro comprobante cierra el anterior. | `features/accounting/accounting-page.{html,ts,scss}` |
| Sucursales · pin en Google Maps | Al hacer clic o arrastrar el pin, la geocodificación inversa **autocompleta toda la dirección**: dirección completa, ciudad/municipio, **estado** (ahora visible en el formulario), CP y coordenadas a 8 decimales. Debajo del mapa aparece el desglose detectado (calle y número, colonia, CP, ciudad, estado, país y coordenadas). | `shared/location-picker/location-picker.ts`, `features/branches/branches-page.ts` |
| Sucursales · precisión | Google devuelve varios resultados por punto. Se elige el que es un domicilio (no un *plus code* ni el municipio completo) y se completan el CP, el estado y el país con los resultados más generales (`mergeGeocoderResults`). Al mover el pin se **reemplaza** toda la dirección (`applyPickedLocation`), para no mezclar la ciudad o el CP del punto anterior. Si Google no devuelve dirección, se conserva la capturada. | ídem |
| Sucursales · diagnóstico | Si la llave del navegador no tiene Geocoding API, el mapa lo indica (`REQUEST_DENIED` → «habilita Geocoding API en la llave del navegador») en lugar de un mensaje genérico. | `location-picker.ts` (`isGeocoderDenied`) |
| Tablero general | Etiqueta discreta **`v1.0.1 Beta`** junto al rótulo «DigiPac · CONSTRUPAC», encima de «Panel Principal». Sale de `environment.appVersion` más `RELEASE_CHANNEL = 'Beta'`: al pasar a la versión estable, deja la constante vacía. | `features/dashboard/dashboard.{ts,html,scss}` |
| Tracking (desde el 19/11) | `FleetClusterer.dispose()` ya no falla cuando Google rechaza la llave. `/tracking` muestra qué dominio autorizar. | `shared/fleet-cluster.ts`, `core/services/google-maps-loader.ts` |

Nota: colonia y país se muestran en el desglose y quedan dentro del texto de «Dirección». La tabla `Sucursales` no
tiene columnas propias para esos dos datos; agregarlas requiere una migración (ver Pendientes F-12).

### Dónde se fija la versión

| Capa | Archivo | Valor |
|---|---|---|
| API (.NET) | `Digipac/Digipac.csproj` → `<Version>` | `1.0.1` (la reporta `ErrorLogService.ApiVersion` en la bitácora) |
| Frontend | `package.json`, `environment*.ts` (`appVersion`) | `1.0.1` |
| Imagen del frontend | `Digipac-Front/Dockerfile` → `ARG APP_VERSION` | `1.0.1` (genera `environment.ts` en el build) |
| Docker Compose | `docker-compose.yml` (`APP_VERSION:-1.0.1`), `.env.example` / `.env` → `APP_VERSION` | etiquetas `digipac-api:1.0.1` y `digipac-front:1.0.1` |
| Canal | `features/dashboard/dashboard.ts` → `RELEASE_CHANNEL` | `Beta` |

## Configuración requerida en Google Cloud (llave del navegador)

La llave `GOOGLE_MAPS_BROWSER_KEY` es pública por diseño y **se protege con restricciones**. Se configura en Google Cloud
Console, no en el `.env`. El cambio tarda unos minutos en propagarse y no requiere recompilar.

1. **APIs y servicios → Credenciales → (llave del navegador) → Restricciones de aplicaciones → Sitios web.** Agrega
   cada origen desde el que se abra Digipac:

   | Origen | Uso |
   |---|---|
   | `http://localhost:4200/*` | Docker Compose (`digipac-frontend`) y `ng serve` |
   | `http://localhost:4280/*` | Entorno de demostración/pruebas (`digipac-front-prueba`, base `DIGIPAC_PRUEBA`) |
   | `http://127.0.0.1:4280/*` | El mismo entorno de demo abierto por IP. Para Google, `localhost` y `127.0.0.1` son orígenes distintos. |
   | `http://<IP-de-la-PC>:4280/*` (opcional) | Demo compartida en la red de la oficina ([Despliegue.md](Despliegue.md#compartir-la-demo-en-la-red-local)) |
   | `https://<dominio-de-producción>/*` | Servidor definitivo |

   Si falta un origen, Google responde `RefererNotAllowedMapError` y el mapa queda gris. `/tracking` muestra el origen
   exacto que debes agregar.
2. **Restricciones de API.** La llave debe permitir **Maps JavaScript API**, **Geocoding API**, **Places API (New)** y
   **Directions API**. Cada una debe estar habilitada en *Biblioteca*. Sin Geocoding API, el pin de sucursales fija las
   coordenadas pero no autocompleta la dirección (`REQUEST_DENIED`). Verificado el 19/11/2026: en `localhost:4200` el
   mapa carga, pero la geocodificación responde `REQUEST_DENIED`.

   Para habilitarla:
   1. Entra a **APIs y servicios → Biblioteca → Geocoding API** y pulsa **Habilitar**, en el mismo proyecto de la llave.
   2. Entra a **Credenciales → (llave del navegador) → Restricciones de API**, marca **Geocoding API** junto con las otras tres y guarda.
   3. Espera unos minutos y recarga `/branches` con Ctrl+F5. Al mover el pin deben llenarse la dirección, la ciudad, el
      **estado** y el CP, y el aviso `REQUEST_DENIED` debe desaparecer.
3. La llave del servidor (`GOOGLE_MAPS_SERVER_KEY`) usa **Routes API** y **Geocoding API**. Si se restringe por IP,
   incluye la IP pública del servidor Docker.

## Despliegue de la 1.0.1 en Docker

```powershell
# Desde la raíz del repositorio; --no-deps evita recrear o reiniciar digipac-sqlserver.
docker compose build backend frontend
docker compose up -d --no-deps backend frontend
```

- **Contenedores:** `digipac-backend` (`digipac-api:1.0.1`, puerto 8080 solo dentro de `digipac-net`) y
  `digipac-frontend` (`digipac-front:1.0.1`, publicado en **http://localhost:4200**). Nginx publica `/api` y `/hubs`
  en ese mismo origen.
- **Base de datos:** `LOGAPI_CON` en `digipac-sqlserver`. La API aplicó al arrancar las migraciones pendientes
  (`20261117012008`, `20261117192609` y `20261119014513`); ninguna borra datos.
- **Respaldo previo:** `/var/opt/mssql/backup/LOGAPI_CON_pre_1.0.1_20261119.bak` (`COPY_ONLY`), dentro del volumen `digipac-sqlserver-data`.
- **`.env`:** `APP_VERSION=1.0.1` y `PUBLIC_URL=http://localhost:4200`. Antes era `:8080`, un puerto que el frontend
  no publica, y los enlaces de recuperación de contraseña apuntaban ahí.
- **Imágenes retiradas:** `digipac-api:1.0.0`, `digipac-front:1.0.0`, `digipac-api:prueba` y `digipac-front:prueba`.

- **SMTP:** las claves `SMTP_*` del `.env` se aplicaron recreando solo el backend, con
  `docker compose up -d --force-recreate --no-deps backend`. La bitácora confirma la configuración
  `smtp.gmail.com:587` con STARTTLS, pero el envío real sigue pendiente de probar (Pendientes M-3). El procedimiento
  está en [Despliegue.md](Despliegue.md#cambiar-la-configuración-smtp-correo-de-recuperación).

Volver a la 1.0.0:

1. Desde el commit `5828376`, ejecuta `APP_VERSION=1.0.0 docker compose build backend frontend` y luego
   `docker compose up -d --no-deps backend frontend`.
2. Si hace falta restaurar también el esquema, usa el `.bak` anterior. Hazlo con la API detenida.

## Entorno de demostración de la 1.0.1 (20/11/2026)

No cambia el código: es un entorno aislado para presentar y probar la 1.0.1 sin tocar `LOGAPI_CON`.

| Elemento | Valor |
|---|---|
| URL | http://localhost:4280 o http://127.0.0.1:4280. Para compartirla en la red local (`0.0.0.0:4280`), ver [Despliegue.md](Despliegue.md#compartir-la-demo-en-la-red-local). |
| Contenedores y base | `digipac-front-prueba` y `digipac-api-prueba` (mismas imágenes `1.0.1`) sobre `DIGIPAC_PRUEBA` |
| Scripts (`Digipac/e2e/demo/`) | `prueba_stack.ps1` (levantar o apagar), `seed_demo.py` (sembrar, idempotente) y `reset_demo.ps1 -To lista` (volver al estado «demo lista») o `-To pre` (quitar todo lo sembrado) |
| Usuarios | `direccion`, `contabilidad`, `ventas`, `logistica`, `almacen` y `chofer` `.demo@digipac.local`, contraseña `Demo#Digipac2026` |
| Datos | Clientes con crédito disponible, al límite (86 %) y pendiente de Dirección. Sucursales con dirección completa y coordenadas. CFDI timbrados, con error (`PAC_UNAVAILABLE`) y cancelado. Cotizaciones en tres estados y cargas asignadas y en tránsito. |
| Guion | [GuionDemo.md](GuionDemo.md): 18 pasos de la venta al cierre, que recorren la etiqueta `v1.0.1 Beta`, el pin con el campo Estado y el detalle por fila del Monitor fiscal SAT |
| Respaldos | `/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre_demo_20261120.bak` y `DIGIPAC_PRUEBA_demo_lista_20261120.bak` |

## 1.0.0 Beta — 11/11/2026

Primera versión del repositorio unificado (Digipac, antes LOGAPI-CON). Ver
[DigiPac_1.0.0_Beta_Fase1_Documentacion_Integral.pdf](DigiPac_1.0.0_Beta_Fase1_Documentacion_Integral.pdf) y
[FlujosCorporativos.md](FlujosCorporativos.md).
