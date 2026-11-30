# Digipac · Pendientes por desarrollar o configurar

> Corte al **11/11/2026** (versión 1.0.0), actualizado al **20/11/2026** (versión **1.0.1 Beta**, ver [NotasDeVersion.md](NotasDeVersion.md)). Pruebas: backend 383/383 y frontend 206/206. Entornos: producción local `:4200` (`LOGAPI_CON`) y demo `:4280` (`DIGIPAC_PRUEBA`, [GuionDemo.md](GuionDemo.md)). Cada punto se verificó contra el código, la configuración o el repositorio.
> Prioridad: 🔴 bloquea producción · 🟠 importante · 🟢 mejora.
> Flujos vigentes: [FlujosCorporativos.md](FlujosCorporativos.md). Gobernanza de roles: [MatrizDeRoles.md](MatrizDeRoles.md).

## Resumen

| Área | 🔴 | 🟠 | 🟢 |
|---|---|---|---|
| Seguridad y configuración | 4 | 1 | — |
| Base de datos y despliegue | 3 | 2 | — |
| Repositorio | — | 1 | — |
| Pruebas y calidad | — | 4 | 1 |
| Funcionalidad e integraciones | — | 6 | 6 |
| Optimizaciones | — | — | 4 |

---

## 1. Seguridad y configuración

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| S-1 | **Rotar los secretos expuestos** | 🔴 | Desde v1.0.0 `appsettings*.json` y `environment*.ts` ya **no se versionan** (plantillas `*.Example.json` / `environment.example.ts`). Siguen visibles en el historial de GitHub: **rotar las llaves de Google y la contraseña de SQL Server**. En producción usar variables de entorno o un almacén de secretos. |
| S-2 | Llaves de Google Maps de producción | 🔴 | `environment.prod.ts` (local, ignorado por git) aún tiene la llave de ejemplo `YOUR_*`. Crear una llave de navegador restringida por dominio y otra de servidor restringida por IP. Ambas con **Routes API, Directions API y Geocoding API** habilitadas. La llave de desarrollo de `environment.ts` debe quedar restringida a `localhost`. |
| S-3 | JWT de producción | 🔴 | Definir `Auth:Jwt:SigningKey` (≥ 32 bytes aleatorios), `Issuer` y `Audience` propios por ambiente, fuera del repositorio. |
| S-4 | CORS de producción | 🔴 | Desarrollo quedó solo con `http://localhost:4200`. En producción configurar `Cors:AllowedOrigins` con los dominios definitivos (el respaldo en `Program.cs` es `construpac.com` / `www.construpac.com`), sin comodines. |
| S-6 | Comunicar la gobernanza de roles (12/11/2026) | 🟠 | Administración y Dirección pasaron a **solo lectura**; solo IT crea, edita, borra, administra usuarios y atiende la mesa de ayuda. El rol `Owner` se renombró a `Direction` (migración automática). Avisar a los usuarios afectados y, si alguna tarea diaria la hacía Administración (p. ej. altas de usuarios o listas de precios), asignarla a IT o al rol operativo correspondiente. |
| S-7 | Revisar las excepciones de solo lectura | 🟢 | Administración y Dirección pueden levantar tickets de soporte, marcar avisos y consultar disponibilidad/zonas por POST (`[AllowReadOnlyRoles]`). Confirmar con Dirección que esa lista es la deseada. |
| S-5 | SMTP para recuperar contraseñas | 🟠 | `Email:Smtp:Host` y `From` están vacíos. Mientras tanto, toda solicitud se convierte en ticket para IT. Configurar también `Auth:PasswordReset:ResetUrl` con la URL pública. |

## 2. Base de datos y despliegue

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| D-1 | **Aplicar las migraciones `AddWarehouseDescription` y `AddWarehouseGeoFields`** | 🔴 | Ejecutar en orden `Database/003_AddWarehouseDescription.sql` y `Database/004_AddWarehouseGeoFields.sql` (idempotentes) o `dotnet ef database update`. Sin ellas la API no arranca, porque detecta migraciones pendientes. La base de datos conserva su nombre físico anterior; renombrarla es una tarea de DBA y obliga a actualizar la cadena de conexión. |
| D-2 | Estrategia de migraciones en producción | 🟡 | Desde 2026-11-11 la API aplica las migraciones al arrancar (`Database:ApplyMigrationsOnStartup = true` por defecto, con reintentos) y siembra el usuario IT inicial de forma idempotente (ver `Despliegue.md`). Si el DBA prefiere scripts revisados, poner `false` en producción. Pendiente: cambiar la contraseña por defecto del usuario IT y desactivar `Database:SeedSampleData` fuera de desarrollo. |
| D-3 | Publicación | 🔴 | Definir hosting (IIS o proxy inverso) con HTTPS y **WebSockets habilitados** para SignalR. Construir el frontend con `ng build --configuration production` (apunta a `https://api.construpac.com/api`). |
| D-4 | Telemetría GPS | 🟠 | Configurar `Telemetry:DeviceApiKey` para los equipos GPS y asignar `GpsDeviceId` a cada unidad. Sin la llave solo se reciben posiciones de la app del chofer. |
| D-5 | Respaldos y monitoreo | 🟠 | Plan de respaldo de SQL Server, retención de `AUDITENTRIES` y `VehiclePositions` (tablas de alto volumen) y alertas sobre la bitácora de errores. |

## 3. Repositorio

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| R-1 | Subir la versión 1.0.0 | 🟠 | ✅ Repositorio unificado (el frontend ya no tiene `.git` propio) y commit `474c1bc` sobre `origin/main`. Falta `git push` y, a partir de aquí, trabajar en ramas. |
| R-2 | Limpiar archivos generados | ✅ | Hecho en v1.0.0: `.vs/`, `bin/`, `obj/` y las fotos de evidencia salieron del índice y están cubiertos por `.gitignore`. |

## 4. Pruebas y calidad

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| Q-1 | Verificación visual en navegador | 🟠 | No se han revisado en pantalla los cambios recientes: módulo de Almacenes, tarjeta de trazabilidad, spinner y loader nuevos, efectos hover, mapa de Rutas con tramos punteados, panel con secciones numeradas y plantillas `.xlsx` abiertas en Excel. |
| Q-2 | Pruebas de extremo a extremo | 🟠 | No hay pruebas E2E (Playwright o similar). Mínimo: login → venta → bandejas → ruteo → entrega → retorno, más el registro de almacén. |
| Q-3 | Pruebas del backend faltantes | 🟠 | `AuditTrailController` (permisos por entidad, nombres de campos sin valores), alta y edición con `Description` en `WarehousesController`, y la petición `HIGH_QUALITY` de `GoogleMapsService`. |
| Q-4 | Pruebas del frontend faltantes | 🟠 | `routes-page` (trazado con `traceRoadRoute`, aviso de tramos punteados) no tiene pruebas unitarias. |
| Q-5 | Smart App Control en la máquina de desarrollo (`0x800711C7`) | 🟢 | Confirmado el 19/11/2026 con el registro (`VerifiedAndReputablePolicyState = 1`) y los eventos CodeIntegrity 3033/3077: bloquea `Digipac.dll` en `dotnet run`, `dotnet test` y `dotnet ef`. `Unblock-File` no sirve. No apagarlo. Alternativas: pruebas y `dotnet ef` en Docker (`Digipac/ef-docker.ps1`), y en la base de desarrollo (LocalDB) las migraciones se aplican como script idempotente con `sqlcmd -I` (`Database/005_*.sql`). Paso a paso en [ValidacionYPruebas.md §9](ValidacionYPruebas.md). Para CI, usar un agente sin esa política. Deuda: los scripts completos desde cero fallan (Msg 207) en migraciones antiguas; las bases nuevas se crean con `database update`. |

## 5. Funcionalidad e integraciones

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| F-1 | Volver a planificar las cargas anteriores | 🟠 | Las cargas planificadas antes del 10/11/2026 guardaron la polilínea simplificada (OVERVIEW), que puede cortar manzanas. Replanificarlas, o vaciar su `PlannedPolyline` para que el navegador las trace por calles. |
| F-2 | Unificar la importación de materiales | 🟠 | Inventario tiene dos caminos: el botón directo `POST /api/materials/import` (`MaterialImportController`, sin modo «Validar») y el diálogo nuevo `POST /api/imports/materials` (validación previa, todo o nada, plantilla con formato). Dejar solo el segundo. |
| F-3 | Precio congelado en el pedido | 🟢 | Resuelto para Ventas y cotizaciones (la cotización congela precio y descuento y la venta los respeta). Sigue abierto para pedidos capturados en `POST /api/orders` sin pasar por Ventas. |
| F-4 | Integración MAS-Admin | 🟠 | Existe `POST /api/integrations/mas-admin/orders`, pero los pedidos que entran por ahí no pasan por la reserva de Ventas: la etapa de Inventario no vuelve a comprobarla (brecha #4). Definir el contrato definitivo y la conciliación con el ERP. |
| F-5 | Tarjeta de trazabilidad en más pantallas | 🟢 | Hoy solo está en Almacenes. El backend ya admite Material, PriceList, Customer, Supplier, Vehicle, DeliveryOrder, Load y PurchaseOrder: basta `<app-audit-trail entityType="…" [entityKey]="…" />`. |
| F-6 | Origen de traspasos | 🟢 | Se elige el almacén con más existencia, sin considerar distancia ni costo (brecha #2). |
| F-7 | Costo por proveedor | 🟢 | Las compras usan `Material.UnitCost` (brecha #3). |
| F-8 | Rutas de más de 24 paradas | 🟢 | Límite de la matriz de Google; dividir en sub-rutas (brecha #6). |
| F-9 | Indicador de conversión de cotizaciones | 🟢 | Desde el 17/11/2026 existen cotizaciones (`COTIZACIONES`, ver [Comercial.md](Comercial.md)); falta mostrar en el reporte ejecutivo la conversión = cotizaciones convertidas ÷ emitidas (hoy «N/D»). Prospectos sin cotización siguen sin registrarse. |
| F-10 | Hora de primera respuesta en tickets | 🟢 | El reporte de IT usa el tiempo hasta la resolución; registrar la primera respuesta permitiría medir el tiempo de respuesta real. |
| F-11 | Habilitar Places API (New) **y Geocoding API** en la llave de navegador, y autorizar sus dominios | 🟠 | El autocompletado de sucursales usa Places; sin ella funciona con el respaldo de Geocoding, con sugerencias menos precisas para negocios. **19/11/2026:** en `localhost:4200` el mapa carga, pero la geocodificación responde `REQUEST_DENIED`, así que el pin fija coordenadas sin autocompletar la dirección. En Google Cloud: habilitar Geocoding API y agregar `http://localhost:4200/*`, `http://localhost:4280/*`, `http://127.0.0.1:4280/*` (y `http://<IP>:4280/*` si la demo se comparte en la red local) y el dominio de producción a las restricciones de sitios web ([NotasDeVersion.md](NotasDeVersion.md)). Hasta entonces, el pin no llena la dirección ni el campo Estado. |
| F-12 | Colonia y país como columnas de la sucursal | 🟢 | Desde 1.0.1 el pin los detecta y se muestran en el desglose, pero solo se guardan dentro del texto de «Dirección». Agregar `Neighborhood`/`Country` a `Sucursales` requiere una migración. |

### Contabilidad y facturación (módulo del 17/11/2026, ver [Contabilidad.md](Contabilidad.md))

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| C-1 | Contratar PAC y adaptador definitivo | 🔴 | Hoy timbra el PAC Sandbox (UUID simulados). Implementar `IFacturacionPacService` para Facturama o SW SmarterWEB, cargar el CSD del emisor en el PAC y configurar `PAC_SANDBOX_MODE=false`, `PAC_API_URL`, `PAC_USER`, `PAC_PASSWORD` y `Company__*`. |
| C-2 | Sellado con CSD | 🔴 | El XML lleva sello simulado; el sello real debe aplicarlo el PAC (modo emisión) o un componente con el `.cer/.key`. |
| C-3 | Idempotencia del timbrado con el PAC real | 🟢 | Resuelto en Digipac (18/11/2026): clave SHA-256 por comprobante, se guarda antes de llamar al PAC y se consulta en cada reintento. Falta que el adaptador del PAC contratado implemente `TimbrarAsync(xml, clave)` y `ConsultarAsync(clave)` con su API (Facturama/SW consultan por folio o hash del XML). |
| C-4 | Devolución de dinero en cancelaciones | 🟢 | Resuelto (18/11/2026): «Devoluciones y notas de crédito» emite el CFDI E relacionado, registra el reembolso (efectivo, SPEI, reverso o aplicación a CxC), reingresa inventario y genera la póliza. Pendiente: reverso automático con la pasarela real (hoy se captura el folio del reverso). |
| C-5 | ~~Buró de crédito real~~ | ✅ | Decisión del 23/11/2026: no se consulta el buró. El cliente entrega su historial y se registra con score opcional y PDF ([Contabilidad.md §10.4](Contabilidad.md)). |
| C-6 | Pasarela de pago real | 🟠 | `IPaymentGatewayService` está en Sandbox (tokens tipo Stripe); implementar Stripe/MercadoPago/Openpay y sus *webhooks*. |
| C-7 | Descuentos e IEPS en la UI | 🟢 | La API calcula y factura `discountAmount` por partida e `IepsRate` del material; falta capturarlos en Ventas y en el catálogo. |
| C-8 | Claves SAT de unidad por material | 🟢 | Todas las partidas usan `H87`; agregar `c_ClaveUnidad` al catálogo (bulto, m³, kg). |
| C-9 | Factura global de público en general | 🟢 | Las ventas sin cliente se timbran una a una a `XAXX010101000`; evaluar la factura global diaria con `InformacionGlobal`. |

### Comercial, clientes e inventario (17/11/2026, ver [Comercial.md](Comercial.md))

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| K-1 | Notificar solicitudes de crédito pendientes | 🟠 | Hoy Administración/Dirección las ven en `/customers`; falta un aviso en tiempo real (SignalR + notificación) y por correo. |
| K-2 | PDF de cotización | 🟢 | La cotización se consulta y convierte en pantalla; falta el PDF imprimible para enviar al cliente. |
| K-3 | Editar partidas de una cotización | 🟢 | Una cotización en `Draft` no se edita: se cancela y se crea otra. |
| K-4 | Conversión parcial | 🟢 | La conversión toma todas las partidas; no hay surtido parcial de una cotización en varias ventas. |
| K-5 | Autorización del buró con evidencia | 🟢 | Resuelto (18/11/2026): `AUTORIZACIONESBURO` con folio, canal, fecha y usuario; sin autorización vigente (3 años) la API no consulta. Pendiente: adjuntar el PDF firmado o el NIP del buró real. |
| K-6 | Insumos de oficina por sucursal | 🟢 | El inventario de insumos es único (no por almacén) y no genera pólizas ni compras. |
| K-7 | Google `optimizeWaypointOrder` con más de 23 paradas | 🟢 | Por encima del límite se conserva el orden por prioridad/sector (mismo límite que F-8). |

## 6. Optimizaciones futuras

| # | Pendiente | Detalle |
|---|---|---|
| O-1 | ~~Persistir coordenadas geocodificadas~~ ✅ 19/11/2026 | Al planear, la API vuelve a geocodificar las paradas con coordenadas inválidas o ausentes (máx. 40 por planeación, con llave del servidor) y las guarda en el pedido ([Logistica.md](Logistica.md)). Sin llave del servidor siguen ubicándose solo en el navegador. |
| O-2 | Caché de trazos por carga | El trazado en navegador se cachea solo en memoria de la pestaña; guardar la geometría en el servidor reduciría llamadas a Directions API. |
| O-3 | Paginación del listado de almacenes | `/admin` devuelve todo y la pantalla filtra en el cliente; suficiente hoy, a revisar si crecen las sucursales. |
| O-4 | Depuración de bitácoras | Tarea programada que archive `AUDITENTRIES`, `ERRORLOGS` y posiciones GPS antiguas. |

---

## Orden sugerido para salir a producción

1. R-1 (versionar) → S-1 (secretos y rotación de la llave) → D-1 (migración).
2. S-2, S-3, S-4, D-2, D-3: configuración por ambiente y publicación.
3. Q-1 y Q-2 en un ambiente de pruebas con datos reales; F-1 (replanificar cargas).
4. S-5, D-4, D-5 y los 🟠 restantes; después, las mejoras 🟢.

### Sucursales, devoluciones y conciliación (18/11/2026)

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| S-1 | Llave de Google con Places API (New) | 🟠 | Factor externo: el autocompletado de dirección en Ventas y Sucursales usa la llave del navegador; sin Places recae en Geocoding (y sin llave, en la geocodificación del servidor). |
| S-2 | SMTP de producción | 🟠 | Factor externo: configurar `Email:Smtp:Host`, `Port`, `User`, `Password` y `From` (puerto 587 con STARTTLS; el 465 implícito no lo soporta `SmtpClient`). Sin SMTP, en Development los correos quedan en `App_Data/mail-outbox` (ignorado por git) y en producción se abre ticket a IT. |
| S-3 | Conciliación con banca electrónica | 🟢 | Hoy se importa el CSV del estado de cuenta; falta conector directo (API del banco o archivo MT940/CAMT.053). |
| S-4 | Comisiones de terminal como gasto | 🟢 | La diferencia conciliada (comisión) se documenta en el movimiento; falta generar su póliza de gasto bancario. |
| S-5 | Bloqueo contable por cierre | 🟢 | El cierre de periodo congela la conciliación del mes; las ventas y pólizas del mes cerrado aún no se bloquean. |
| S-6 | Serie de notas de crédito por sucursal | 🟢 | Las facturas de ingreso usan la serie de la sucursal; las notas de crédito usan `Company:CreditNoteSerie` (NC) para toda la empresa. |

### Mapas, correo real y datos muestra (19/11/2026)

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| M-1 | Llave de Google del servidor con Routes API y Geocoding API | 🟠 | Factor externo. Sin ella el orden se calcula en línea recta (óptimo exacto) y el navegador traza por calles; con ella la API usa `optimizeWaypointOrder`, la matriz de tiempos y la regeocodificación persistida. |
| M-2 | Llave del navegador con Maps JavaScript, Directions, Geocoding y Places (New) | 🟠 | Factor externo, restringida por dominio. Sin Directions los tramos se dibujan punteados con aviso; sin Geocoding el selector de sucursal no propone dirección (se escribe a mano). |
| M-3 | Credenciales SMTP reales | 🟠 | Factor externo (amplía S-2): contraseña de aplicación de Gmail o SMTP corporativo en `.env`, user-secrets o variables. Se comprueba en IT → Diagnóstico → «Enviar correo de prueba» ([README](../../README.md)). **1.0.1 Beta:** `SMTP_*` (Gmail) ya está en el `.env` y se aplicó recreando solo `digipac-backend` (`docker compose up -d --force-recreate --no-deps backend`). El arranque lo confirma sin errores; **falta enviar el correo de prueba** ([Despliegue.md](Despliegue.md#cambiar-la-configuración-smtp-correo-de-recuperación)). |
| M-4 | Revisión visual de los mapas en navegador | 🟠 | Pines, polilínea y pin arrastrable se verificaron con pruebas de unidad y de DOM; falta recorrerlos con la llave real (recorrido en [DatosMuestra.md §3](DatosMuestra.md)). |
| M-5 | Más de 8 paradas | 🟢 | De 9 a 24 paradas el orden es heurístico (vecino más cercano + 2-opt) o el de Google; solo hasta 8 se garantiza el óptimo exacto. |
| M-6 | Zonas de ruteo configurables | 🟢 | Hoy son cuadrantes fijos desde la Plaza Grande con radio de 12 km por carga; se podrían definir polígonos por sucursal. |

### Entorno de demostración `DIGIPAC_PRUEBA` (20/11/2026)

Ver [GuionDemo.md](GuionDemo.md) y [Despliegue.md](Despliegue.md#entornos-y-puertos).

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| E-1 | Ensayo visual de la demo en el navegador | 🟠 | Los datos de `seed_demo.py` se verificaron por API y con el inicio de sesión de los 6 usuarios `.demo@digipac.local`; falta recorrer las pantallas con el guion de 18 pasos. Antes de cada ensayo: `.\reset_demo.ps1 -To lista`. |
| E-2 | Compartir la demo en la red local | 🟢 | `prueba_stack.ps1` publica solo `127.0.0.1:4280`. Para la oficina hay que recrear `digipac-front-prueba` en `0.0.0.0:4280`, abrir el firewall (perfil privado) y autorizar `http://<IP>:4280/*` en la llave de Google. Sin probar desde otra computadora. Se podría agregar un parámetro `-Lan` al script. |
| E-3 | `.env.example` con el puerto anterior | 🟢 | Trae `PUBLIC_URL=http://localhost:8080` y `FRONTEND_PORT=8080`, pero compose publica `4200:80` fijo y el `.env` vigente usa `http://localhost:4200`. Alinear la plantilla. |
| E-4 | Fecha de la carga #5 de la demo | 🟢 | La ruta está fechada el 21/11/2026; otro día, crear la carga en vivo en el paso 9 del guion. |

### Ventas y Clientes (23/11/2026)

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| V-1 | ~~Migración 006 en `DIGIPAC_PRUEBA` e historial crediticio entregado~~ | ✅ | 23/11/2026: respaldo `DIGIPAC_PRUEBA_pre_006_20261123.bak`; ciclo aplicar, re-aplicar (no-op), revertir, re-revertir (no-op) y aplicar, en verde. Flujo implementado y buró automático retirado ([Contabilidad.md §10.4](Contabilidad.md)). |
| V-2 | Publicar los ajustes de Ventas y Clientes | 🟠 | Verificados en la demo (`1.0.1-dev`). Para producción: commit, `docker compose build backend frontend` y `up -d --no-deps backend frontend`. No llevan migración. |
| V-3 | Cargar los clientes del sistema anterior | 🟢 | Clientes → «Registrar clientes existentes»: descargar la plantilla, llenarla, «Validar» y luego «Importar». Las líneas de crédito importadas quedan para que Dirección las autorice. |
| V-4 | Publicar el historial crediticio en producción | 🔴 | La versión trae la migración `20261123120000_AddCreditHistoryReviews`, que **la API aplica sola al arrancar**. Antes de `docker compose up` en producción hay que respaldar `LOGAPI_CON` (`COPY_ONLY`). La migración es aditiva y tiene reversión (`006_..._Rollback.sql`). Los clientes de crédito necesitarán un historial vigente para que Ventas evalúe. |
| V-5 | Correr la E2E con el flujo nuevo | 🟠 | `accounting.e2e.mjs` (C2, C3, F2) y `run-accounting-e2e.ps1` ya usan el historial entregado; no se ejecutó en esta sesión (crea y borra `DIGIPAC_E2E`). |
| V-6 | Registrar el historial de los clientes de crédito actuales | 🟠 | Sin historial vigente no se evalúa crédito. Contabilidad debe capturar el documento de cada cliente con línea activa antes de publicar (o justo después). |
