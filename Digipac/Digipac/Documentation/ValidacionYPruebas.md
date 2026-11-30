# Digipac · Validación técnica e inventario de pruebas

> **Versión 1.0.1 Beta** (pre-producción) desde el 19/11/2026 (ver §10 y [NotasDeVersion.md](NotasDeVersion.md)): backend
> **383/383** y frontend **206/206**. El entorno de demostración `DIGIPAC_PRUEBA` (http://localhost:4280) está en el §11 · base 1.0.0, ejecución del **11/11/2026** sobre el repositorio unificado ya renombrado a
> **Digipac** (antes LOGAPI-CON). Backend .NET 10 (`Digipac/Digipac`), pruebas xUnit (`Digipac/Digipac.Tests`),
> frontend Angular 21 (`Digipac/Digipac-Front`, pruebas Vitest).
> Flujos de negocio: [FlujosCorporativos.md](FlujosCorporativos.md) · pendientes: [Pendientes.md](Pendientes.md).

## 1. Resultado

| Verificación | Comando | Resultado |
|---|---|---|
| Compilación de la solución .NET | `dotnet build Digipac.slnx` | ✅ 0 errores · 0 advertencias de código ¹ |
| Pruebas de backend | `dotnet test Digipac.Tests` | ✅ **383 / 383** superadas (19/11/2026; 23 en `LogisticsMapsAndDemoTests`, 9 en `OperationsModuleTests`, 13 en `CommercialModuleTests`, 39 en `AccountingModuleTests`) |
| Pruebas E2E reales (contabilidad, comercial, ruteo, sucursales, datos muestra y correo) | `Digipac/e2e/run-accounting-e2e.ps1` | ✅ **33 / 33** pasos contra API + SQL Server 2022 (base aislada `DIGIPAC_E2E`, migraciones al arranque, seed; correo en carpeta de recogida temporal y `IgnoreDotEnv`) |
| Migraciones EF Core | `dotnet ef migrations add` / aplicadas en `DIGIPAC_E2E` | ✅ `20261117192609_AddQuotesCustomerCreditAndOfficeSupplies` y `20261119014513_AddBranchesReturnsReconciliationAndBureauConsent` (6 tablas, 7 columnas, sin operaciones destructivas) |
| Compilación frontend (desarrollo) | `ng build --configuration development` | ✅ sin errores |
| Compilación frontend (producción) | `ng build --configuration production` | ✅ sin errores · advertencias de presupuesto CSS heredadas ² |
| Pruebas de frontend | `ng test --watch=false` | ✅ **206 / 206** pruebas en **38** archivos con la 1.0.1 Beta (§10). Antes de la 1.0.1 eran 197 / 197 en 37 archivos (19/11/2026; nuevo `shared/maps-logistics.spec.ts`: coordenadas, pines, ruta salida→paradas→retorno, pendientes por zona, selector de ubicación y diagnóstico de correo) |
| Renderizado del PDF ejecutivo | generador real + pdfmake en Node, revisado en Chrome | ✅ 3 páginas: indicadores, tablas y constancia de auditoría |
| Tipografía en navegador | `ng serve` + Chrome DevTools | ✅ `Roboto Flex` cargada (`document.fonts.check`) y aplicada a `body`, botones y títulos |
| Título de la app | Chrome DevTools | ✅ «Iniciar sesión · Digipac» |
| Restos del nombre anterior | búsqueda en todos los archivos versionables | ✅ 0 coincidencias de `logapi` (ver §5) |
| Secretos fuera de git | `git check-ignore` en las rutas nuevas | ✅ `appsettings*.json` y `environment*.ts` reales siguen ignorados |

¹ La única advertencia de la compilación (NETSDK1194) proviene de usar `--output` al compilar la solución completa,
recurso necesario en este equipo por Smart App Control; no es un problema del código.
² `login-page`, `inventory-page`, `orders-panel-page` y `order-workspace-page` exceden el presupuesto de 6 kB de
estilos por componente (ya ocurría antes de esta versión). No impiden la compilación.

> Cómo se ejecutaron las pruebas .NET en este equipo (Smart App Control bloquea ensamblados recién compilados
> dentro del proyecto): `dotnet build Digipac.slnx -o <carpeta temporal>` y
> `dotnet test Digipac.Tests --no-build -o <misma carpeta>`. Cuando el bloqueo persiste (17/11/2026 bloqueó Debug,
> Release y la carpeta temporal), la suite se ejecuta en el SDK de Linux sin tocar el árbol de trabajo:
>
> ```powershell
> docker run --rm -v "${PWD}\Digipac:/src/Digipac:ro" -v "${PWD}\Digipac.Tests:/src/Digipac.Tests:ro" mcr.microsoft.com/dotnet/sdk:10.0 `
>   sh -c "mkdir /work && cd /src && tar --exclude=bin --exclude=obj -cf - Digipac Digipac.Tests | tar -xf - -C /work && cd /work && dotnet test Digipac.Tests/Digipac.Tests.csproj"
> ```
>
> El runner E2E hace lo mismo con la API (`-Runtime Auto` detecta el bloqueo `0x800711C7` y usa el contenedor).

### Pruebas E2E del módulo de contabilidad (`Digipac/e2e/accounting.e2e.mjs`)

| Paso | Verifica |
|---|---|
| A0 | 6 ventas simultáneas del mismo material en la misma sucursal: todas 201 (reintento por concurrencia) y un solo corte de caja abierto |
| A1 | Disponibilidad local vs otras sucursales; venta bloqueada sin stock (409); traspaso generado; sin stock en ningún almacén (409) |
| A2 | Cancelar el pedido libera la reserva; el monitor marca su CFDI timbrado como «pedido cancelado»; abonar un pedido cancelado se rechaza |
| B1–B3 | PUE con tarjeta de crédito en terminal (forma 04), débito 28, SPEI 03, monedero 05, efectivo 01; XML con `TimbreFiscalDigital` y PDF; pasarela rechazada (422) y aprobada |
| C1–C5 | Alta de clientes fiscales; $100,000 vs ingreso $90,000 → Limitado y venta rechazada (422); score bajo → Rechazado; PPD con anticipo, CxC a 30 días, ticket parcial; evaluación reutilizada (409); abono con REP 2.0 relacionado al UUID |
| D1–D4 | Monitor sin pendientes ni errores y cancelación; corte de caja por método y cierre con arqueo; pólizas cuadradas; reporte con 6 secciones y descarga PDF/XLSX |
| C1b | El crédito capturado en el perfil fiscal queda **Pendiente de validación**; IT intenta autorizar → 403; Dirección (solo lectura) no puede vender (403) pero **sí** autoriza → el crédito se aplica |
| E1 | Ventas: 403 en monitor, 200 en evaluación y ticket, **403 al consultar o abonar ventas de otra sucursal**, 200 al abonar CxC propia · Contabilidad: 200 en monitor/reporte, 403 al vender |
| F1 | Existencias del almacén; cotización `COT-xxxxxx` con precio especial; conversión a venta con precio congelado, CFDI PUE al RFC del cliente, tarjeta guardada como `************1234` (la respuesta no contiene el número); segunda conversión 409 |
| F2 | Reporte de buró en tiempo real: 720 → verde y acreedor, 520 → rojo y no acreedor; solicitud manual → Pendiente; Dirección la rechaza con motivo |
| F3 | Baja masiva: vista previa bloquea materiales con existencia, sin `ELIMINAR` → 400; auditoría con trazabilidad y Excel; insumo de oficina con entrada, salida a área y alerta de mínimo |
| G1 | Tres pedidos (dos con la misma dirección) avanzan por el workflow a «Pendiente de ruteo»; el plan los incluye todos como paradas con secuencia 1…n y regreso al almacén |
| H1 | IT y Dirección crean sucursales por API (Dirección con excepción documentada); serie fiscal repetida → 409; un cajero ve solo su sucursal (`/branches/context`), no entra al módulo (403) ni vende en otra (403); IT con `X-Branch-Context` de otra sucursal → 403; contexto inexistente → 400 |
| H2 | Venta cobrada de 5 unidades: devolución parcial de 2 → CFDI **E** timbrado con `TipoRelacion="01"` y el UUID original, reembolso de $568.40 que descuenta el corte abierto y libera el apartado; devolución total del resto ($852.60); tercera devolución → 422; pólizas de devolución cuadradas |
| H3 | La factura guarda su clave de idempotencia (SHA-256, 64 hex) y su UUID es el que el PAC deriva de ella; 3 reintentos simultáneos sobre la timbrada → 409 y el UUID no cambia; ningún UUID repetido en el monitor |
| H4 | Estado de cuenta con el depósito de la terminal (se concilia solo por importe y autorización) y un depósito sin identificar; reimportarlo no duplica; el mes en curso no se puede cerrar |
| H5 | Coordenadas dentro (centro) y fuera de Mérida (Progreso) se clasifican solas; la venta con coordenadas de Progreso suma el cargo fuera de Mérida al total |
| H6 | «Olvidé mi contraseña» con correo en mayúsculas: el .eml llega a la carpeta de recogida, el token valida, la nueva contraseña entra, la anterior ya no y el token no se reutiliza |

## 2. Inventario de pruebas de backend (xUnit · 294 al corte 1.0.0; hoy 383, ver §1 y §10)

| Clase | Pruebas | Qué cubre |
|---|---|---|
| `ExecutiveReportTests` | 12 | **Nuevo.** Periodo por omisión y comparativo; métricas de IT, ventas, logística e inventarios y compras; «N/D» sin inventar datos; rangos inválidos; almacén con ciudad, estado, CP y coordenadas a 8 decimales; validación del CP |
| `RoleGovernanceTests` | — | **Nuevo (12/11/2026).** Gobernanza de 4 niveles: Administración y Dirección no pueden POST/PUT/PATCH/DELETE (`ReadOnlyRoleFilter`) salvo la lista cerrada de excepciones; Almacén sin importes ni costos y solo «recibir» en Compras; Almacén avanza surtido/carga sin sacar de ruta; el chofer solo su carga activa; Ventas sin costos de inventario. Ver [MatrizDeRoles.md](MatrizDeRoles.md) |
| `SecurityAndNotificationsTests` | 42+ | Políticas por rol, matriz de permisos (escritura exclusiva de IT, Ventas con precios e inventario en lectura, Dirección sin IT ni Usuarios), solo IT administra cuentas, notificaciones por departamento |
| `ItModuleTests` | 29 | Mesa de ayuda: tickets, estados, prioridades, salud del sistema |
| `InventoryPurchasingTests` | 25 | Compras: solicitud, aprobación, recepción parcial/total, kardex y costo promedio |
| `WorkflowStateMachineTests` | 24 | Máquina de estados del pedido y responsables por etapa |
| `SalesModuleTests` | 17 | Venta multi-partida, surtido (reserva, traspaso, compra), pagos y abonos |
| `MeridaZoningTests` | 16 | Zonas de entrega y cargos fuera de Mérida |
| `PriceResolutionTests` | 12 | Resolución de precio por lista, cliente, almacén y escala |
| `RouteOptimizerTests` | 12 | Optimizador de cargas y orden de paradas |
| `IncidentsAndSeedTests` | 11 | Incidencias automáticas y datos semilla |
| `OrderConcurrencyTests` | 6 | Concurrencia optimista (`RowVersion`) |
| `DiagnosticsAndAuditTests` | 5 | Bitácora de errores (versión 1.0.0) y auditoría |
| `LoadLifecycleTests` | 5 | Ciclo de la carga y retorno de la unidad |
| `WarehouseScopeTests` | 5 | Vista por sucursal vs. vista global |
| `InventoryFulfillmentTests` | 4 | Salida de inventario al entregar |
| `XlsxTemplateTests` | 4 | Plantillas Excel de importación |
| `LogisticsBoardTests` | 3 | Tablero logístico |

## 3. Inventario de pruebas de frontend (Vitest · 151 al corte 1.0.0; hoy 206, ver §1 y §10)

> Nuevas el 12/11/2026: `access.spec.ts` (matriz de 4 niveles por rol), `read-only.interceptor.spec.ts` (el navegador
> bloquea las mutaciones de Administración y Dirección) y `warehouses-page.spec.ts` (sin botones de alta ni edición
> para Administración y Dirección).

| Archivo | Pruebas | Qué cubre |
|---|---|---|
| `shared/reports/report-pdf.spec.ts` | 8 | **Nuevo.** Formatos, tendencia buena/mala por indicador, documento A4 oscuro con acento carmesí, constancia de auditoría, tabla vacía, nombre de archivo, huella SHA-256 y periodos del menú |
| `features/warehouses/warehouses-page.spec.ts` | 7 | Alta/edición con ciudad, estado y CP; **nuevo:** la sugerencia de Google llena dirección, ciudad, estado, CP y coordenadas |
| `core/services/places-autocomplete.spec.ts` | 4 | **Nuevo.** Extracción de ciudad/estado/CP en formatos Places y Geocoder; redondeo a 8 decimales |
| `core/routing/digipac-title-strategy.spec.ts` | 2 | **Nuevo.** «Vista · Digipac» y título en cada ruta navegable |
| `core/security/access.spec.ts` | 9 | Acceso a módulos por rol |
| `features/sales/pages/sales-page/sales-page.spec.ts` | 6 | Captura de venta |
| 24 archivos más | 98 | Login y recuperación de contraseña, panel, IT, logística, órdenes, compras, inventario, historial y tablero de ventas, soporte, auditoría, importación, paginación, rutas sobre calles, mapas y servicios base |

## 4. Funcionalidades de esta versión y cómo se verificaron

| Funcionalidad | Verificación automatizada | Verificación manual |
|---|---|---|
| Identidad **Digipac** (carpetas, `Digipac.slnx`, `Digipac.csproj`, namespace `Digipac`, paquete `digipac-front`, títulos) | Compilación + 366 pruebas con los nombres nuevos; prueba de títulos de ruta | Pestaña del navegador «Iniciar sesión · Digipac» |
| **Roboto Flex** obligatoria (`!important` global; mono solo en `code`, `kbd`, `samp`, `pre`, `.mono`) | Compilación de producción | Fuente cargada y aplicada en Chrome |
| **Autocompletado de sucursales** (Places API New + respaldo Geocoding) | Parser, redondeo, llenado del formulario, API con 8 decimales, validación de CP | Pendiente con llave real (ver §6) |
| **Reportes ejecutivos PDF** (IT, Ventas, Logística e Inventarios, Compras) | Cálculo de métricas en la API (12 pruebas) y documento PDF (8 pruebas) | PDF de muestra renderizado y revisado |

## 5. Renombrado a Digipac

- 235 archivos actualizados (2,039 reemplazos): namespaces `LOGAPI_CON` → `Digipac`, rutas, nombres de proyecto,
  metadatos de las plantillas Excel, llaves de sesión del navegador (`digipac_session`, `digipac_access_token`)
  y documentación.
- Carpetas: `LOGAPI-CON/LOGAPI-CON/` → `Digipac/Digipac/` (API), `LOGAPI-CON/LOGAPI-CON.Tests/` →
  `Digipac/Digipac.Tests/`, `LOGAPI-CON/LOGAPI-CON-FRONT/` → `Digipac/Digipac-Front/`; archivos
  `LOGAPI-CON.slnx`, `LOGAPI-CON.csproj`, `LOGAPI-CON.Tests.csproj` y `LOGAPI-CON.http` → `Digipac.*`.
- **Sin cambio, a propósito:**
  - el **nombre físico de la base de datos** en la cadena de conexión: renombrarla es una tarea de DBA;
  - el `UserSecretsId`, para conservar los secretos de desarrollo;
  - los entregables históricos de `outputs/`;
  - la carpeta exterior que contiene el repositorio, que está fuera de git y puede renombrarse a mano.
- Efecto visible: al cambiar las llaves de sesión, cada usuario debe iniciar sesión una vez después de actualizar.

## 6. Lo que no cubren estas pruebas

- **Google Places con la llave real:** las pruebas simulan a Google. Hay que confirmar en el navegador que la llave
  tenga habilitada *Places API (New)*; sin ella funciona el respaldo con Geocoding.
- **API contra SQL Server real:** requiere aplicar `Database/003_…sql` y `Database/004_AddWarehouseGeoFields.sql`
  (Pendientes D-1); las pruebas usan EF InMemory.
- **Pruebas extremo a extremo** de navegador sobre los flujos completos: no existen todavía.

## 7. Verificación del 18/11/2026 (sucursales, devoluciones, conciliación y correo)

| Hallazgo durante la verificación | Causa | Corrección |
|---|---|---|
| La E2E H6 no recibía el correo de restablecimiento | `appsettings.json` trae `"Email:Smtp:From": ""`; `??` no trata la cadena vacía como ausente y `MailMessage` lanzaba `ArgumentException (from)`. En producción esto hacía que **ningún** correo saliera y todo terminara en ticket de IT. | `SmtpPasswordResetSender` trata vacíos como no configurados; prueba `Without_smtp_the_reset_email_is_written_to_the_pickup_folder` con `From` vacío. |
| La nota de crédito no se guardaba en pruebas | Se enlazaba la factura original por navegación con una entidad cargada sin seguimiento. | `RelatedInvoiceId` por Id. |
| Búsqueda de correo en «Olvidé mi contraseña» | Se comparaba el correo en minúsculas contra el valor guardado tal cual. | Comparación sin distinguir mayúsculas. |

La interfaz (ficha bajo la fila, tabla estable, autocompletado de dirección y tarjeta «Fuera de Mérida») se verificó con
pruebas de DOM en Vitest y `ng build`; la suite E2E es de API y no abre un navegador. El autocompletado de Google Places
requiere la llave del navegador con *Places API (New)* habilitada (ver Pendientes S-1); sin llave el flujo usa la
geocodificación del servidor.

## 8. Verificación del 19/11/2026 (mapas y ruteo, correo real y datos muestra)

| Suite | Resultado |
|---|---|
| .NET xUnit (contenedor SDK 10) | ✅ 383 / 383 |
| Angular Vitest | ✅ 197 / 197 (37 archivos) · `ng build` sin errores. Era la cifra antes de los cambios de la 1.0.1; hoy son 206 / 206 en 38 archivos (§10). |
| E2E contra SQL Server (`DIGIPAC_E2E`) | ✅ 33 / 33 (nuevos I1–I4) |

| Hallazgo | Causa raíz | Corrección | Prueba |
|---|---|---|---|
| La ruta de la Zona Norte rodeaba Mérida | La unidad aceptaba pedidos de cualquier zona mientras cupieran | Una carga por zona de ruteo (cuadrante) a ≤ 12 km del primer pedido | `North_orders_form_one_load_in_optimal_order_and_the_south_order_never_joins_it`, E2E I2 |
| Pines faltantes o en el mar; rodeos hacia el centro | `(0,0)` y el centro por defecto se tomaban como ubicaciones | `GeoSanity` / `geo-sanity.ts`; se vuelve a geocodificar y se guarda | `Bad_coordinates_are_geocoded_again_…`, `Invalid_or_placeholder_coordinates_are_rejected`, Vitest «Coordenadas» |
| Orden de paradas no óptimo | Vecino más cercano + 2-opt | Búsqueda exacta hasta 8 paradas respetando la prioridad | Comparación contra los 24 órdenes (xUnit y E2E I2) |
| Sin pin del almacén y regreso al almacén equivocado en Planificación | El mapa dibujaba solo paradas y repetía el origen como destino | Pines S/R y `routeWaypoints` | Vitest «Ruteo» |
| `NG0100` al abrir Planificación | La lista de pendientes cambiaba estado dentro de `ngAfterViewInit` | Carga en `ngOnInit` | Vitest «lista de pendientes por zona» |
| El correo de recuperación no llegaba | SMTP vacío y `.env` no leído con `dotnet run`; sin diagnóstico | `SmtpSettings`, `DotEnvSmtp`, bitácora de error y diagnóstico/prueba para IT | `Smtp_settings_detect_…`, `Dot_env_fills_only_…`, `Test_email_reports_…`, E2E I4 |
| Sucursales solo con buscador | — | Mapa con pin arrastrable y geocodificación inversa; la API rechaza coordenadas inválidas | `Branch_keeps_the_coordinates_picked_on_the_map_…`, E2E I3 |
| Sin datos para probar en el navegador | — | `POST /api/dev/demo-data` idempotente | `Demo_seed_creates_accounting_and_logistics_scenarios_once`, E2E I1 |

### Pasos E2E nuevos

| Paso | Qué valida |
|---|---|
| I1 | IT y Dirección cargan los datos muestra. La segunda carga no crea nada y los folios no cambian; Ventas recibe 403. Además: tarjeta `************1234` con CFDI PUE timbrado, venta PPD con saldo y dos pagos, y línea pendiente de $250,000. |
| I2 | Los 4 pedidos del norte, con zona `N` y coordenadas válidas, forman una sola carga con secuencia 1..4. El orden es óptimo contra los 24 posibles y la carga regresa a la Matriz sin el pedido del sur. El mapa de Órdenes recibe las 4 paradas con coordenadas. |
| I3 | La sucursal guarda exactamente `21.02543219, -89.60731234`; `(0,0)` → 400 `branch.invalid_coordinates`, y el centro por defecto → 400. |
| I4 | El diagnóstico de correo de IT informa la carpeta de recogida sin exponer la contraseña. El correo de prueba escribe un `.eml` y Dirección recibe 403. |

No verificado aquí porque depende de factores externos:
- La llave real de Google con Routes, Directions, Geocoding y Places (New): las pruebas simulan a Google y la E2E corre sin llave, ordenando en línea recta.
- El envío real por Gmail o por el SMTP corporativo: requiere la contraseña de aplicación del cliente.
- La revisión visual de los mapas en un navegador real.

Ver [Pendientes.md](Pendientes.md), sección del 19/11/2026.

## 9. Bloqueo de entorno `0x800711C7` y cómo aplicar migraciones en desarrollo

**Síntoma.** `dotnet build` compila, pero `dotnet run`, `dotnet test` y `dotnet ef` fallan al cargar
`Digipac\bin\Debug\net10.0\Digipac.dll` con `System.IO.FileLoadException ... Una directiva de Control de
aplicaciones bloqueó este archivo. (0x800711C7)`.

**Causa (diagnóstico del 19/11/2026).** Es **Smart App Control** de Windows 11, no AppLocker ni el código:

| Evidencia | Valor |
|---|---|
| `HKLM\SYSTEM\CurrentControlSet\Control\CI\Policy\VerifiedAndReputablePolicyState` | `1` (activado) |
| Visor de eventos → `Microsoft-Windows-CodeIntegrity/Operational` | Eventos 3033/3077: `dotnet.exe` y `Digipac.exe` intentaron cargar `Digipac.dll`, que «did not meet the Enterprise signing level requirements», política `{0283ac0f-fff1-49ae-ada1-8a933130cad6}` (Smart App Control) |
| `Get-AppLockerPolicy -Effective` | 0 reglas |
| `Digipac.csproj` / `launchSettings.json` | Sin nada que influya (sin firma, perfil `http` normal) |

Smart App Control solo deja cargar binarios firmados por una CA reconocida o con reputación en la nube de Microsoft.
Una DLL recién compilada no tiene ninguna de las dos, así que el bloqueo es intermitente (depende de cada binario)
y `Unblock-File` no sirve: no se trata de la marca de Internet (Zone.Identifier). Firmar con un certificado propio
tampoco sirve. **No se recomienda apagar Smart App Control**, porque protege al equipo, y en varias versiones de
Windows no se puede volver a encender sin reinstalar.

**Cómo trabajar sin bajar la seguridad.** El SDK de .NET corre en Docker (Linux), fuera del alcance de Smart App Control:

| Necesidad | Comando (desde `Digipac/`) |
|---|---|
| Pruebas .NET | El `docker run ... dotnet test` de §1 |
| Cualquier `dotnet ef` sin base (scripts, `list --no-connect`, `has-pending-model-changes`) | `.\ef-docker.ps1 migrations has-pending-model-changes` |
| Generar el script idempotente de una migración | `.\ef-docker.ps1 migrations script <anterior> <nueva> --idempotent -o /out/NNN_<Nombre>.sql` (queda en `Digipac/Database`) |
| API para pruebas | `e2e\run-accounting-e2e.ps1 -Runtime Auto` (usa el contenedor si detecta `0x800711C7`) o `docker compose up` |
| `dotnet run` local | Reintentar tras `dotnet build --no-incremental`, o probar `-c Release`: a veces el binario nuevo sí carga |

La base de desarrollo es **LocalDB** (`(localdb)\MSSQLLocalDB`, `LOGAPI_CON`) y no es accesible desde un
contenedor. Por eso, en desarrollo, la migración se aplica como **script SQL idempotente con `sqlcmd` en Windows**
(sqlcmd no carga `Digipac.dll`).

### Aplicar `20261119014513_AddBranchesReturnsReconciliationAndBureauConsent` en desarrollo

Script: `Digipac/Database/005_AddBranchesReturnsReconciliationAndBureauConsent.sql`. Es la salida de
`dotnet ef migrations script ... --idempotent` (EF Core 10.0.12). Usa una transacción y 30 bloques protegidos por
`__EFMigrationsHistory`, inserta su propia fila en el historial y no borra nada. La reversión, destructiva, está
en `005_..._Rollback.sql`.

```powershell
# 1. Estado actual (solo lectura)
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -C -d LOGAPI_CON -h -1 -W -Q "SELECT TOP 3 MigrationId FROM __EFMigrationsHistory ORDER BY 1 DESC"
# 2. Respaldo (recomendado)
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -C -Q "BACKUP DATABASE LOGAPI_CON TO DISK = N'C:\Respaldos\LOGAPI_CON_antes_005.bak' WITH COPY_ONLY, INIT"
# 3. Aplicar. -I es obligatorio: sin QUOTED_IDENTIFIER ON fallan los índices filtrados (Msg 1934)
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -C -I -b -d LOGAPI_CON -i Digipac\Database\005_AddBranchesReturnsReconciliationAndBureauConsent.sql
# 4. Verificar: debe salir 1 6 7 (historial, tablas nuevas, columnas nuevas)
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -C -d LOGAPI_CON -h -1 -W -Q "SET NOCOUNT ON; SELECT (SELECT COUNT(*) FROM __EFMigrationsHistory WHERE MigrationId LIKE '20261119014513%'), (SELECT COUNT(*) FROM sys.tables WHERE name IN ('AUTORIZACIONESBURO','CIERRESPERIODO','DEVOLUCIONESVENTA','MOVIMIENTOSBANCARIOS','PARTIDASDEVOLUCION','CONCILIACIONES')), (SELECT COUNT(*) FROM sys.columns WHERE (object_id=OBJECT_ID('WAREHOUSES') AND name IN ('InvoiceSerie','MainWarehouseId')) OR (object_id=OBJECT_ID('SALESPAYMENTS') AND name='IsRefund') OR (object_id=OBJECT_ID('FACTURASCFDI') AND name IN ('IdempotencyKey','SalesReturnId')) OR (object_id=OBJECT_ID('DELIVERYORDER') AND name IN ('RefundedAmount','ReturnedAmount')))"
```

Volver a ejecutarlo no tiene efecto. Si una migración se aplicó a medias por un error, la transacción se revierte
completa y se puede reintentar.

**Verificación del 19/11/2026:**
- `has-pending-model-changes` en el contenedor: «No changes have been made to the model since the last migration».
- En una base desechable (`DIGIPAC_MIGCHECK`, en `digipac-sqlserver`, eliminada al terminar) creada con
  `dotnet ef database update` hasta `20261117192609`, el script 005 se aplicó (6 tablas, 7 columnas, 15 índices,
  9 FK), se re-aplicó sin cambios, se revirtió con el Rollback y se volvió a aplicar. Todo con exit 0.
- `LOGAPI_CON` (desarrollo) **ya tenía la migración registrada** (28 migraciones, versión 10.0.12) y los mismos
  objetos (6/7/15/9). No fue necesario ejecutar nada en ella. `DIGIPAC_E2E` no se tocó.
- Advertencia: los scripts **completos desde cero** (`migrations script` sin rango, idempotente o no) fallan con
  Msg 207 en migraciones antiguas (p. ej. `20261106230000_AddWorkflowReturnAndNotifications`, que usa una columna
  en el mismo lote en que la crea). Para una base nueva, usar `dotnet ef database update` (contenedor o
  `ApplyMigrationsOnStartup`), no el script completo.

## 10. Verificación de la versión 1.0.1 Beta (19/11/2026)

| Verificación | Resultado |
|---|---|
| Backend xUnit (contenedor `mcr.microsoft.com/dotnet/sdk:10.0`, por el bloqueo del §9) | **383/383** ✅. `Api_version_comes_from_the_assembly` espera `1.0.1`. |
| Frontend Vitest | **38 archivos / 206 pruebas** ✅ |
| `ng build` (producción) | ✅ Solo queda el aviso de presupuesto CSS de Inventario, que ya existía. |
| Imágenes `digipac-api:1.0.1` y `digipac-front:1.0.1` | Construidas con `docker compose build backend frontend` y levantadas con `up -d --no-deps` (`digipac-sqlserver` no se reinició). |
| Migraciones al arrancar en `LOGAPI_CON` | De 25 a 28: `…012008`, `…192609` y `…014513`, todas aditivas. Respaldo previo `LOGAPI_CON_pre_1.0.1_20261119.bak`. |
| HTTP `http://localhost:4200` | `/healthz`, `/dashboard` y `/branches` → 200. Login 200. `/api/branches`, `/api/accounting/invoices` y `/api/warehouses` → 200. Sin `fail`/`crit` en los logs de la API. |
| Bundle | `appVersion:"1.0.1"`, `version-tag`, `invoices-table` y el aviso `REQUEST_DENIED` presentes. |
| Google Maps en `localhost:4200` | Maps JavaScript carga sin `gm_authFailure`. La geocodificación responde `REQUEST_DENIED`: falta habilitar Geocoding API en la llave (Pendientes F-11). |

Pruebas nuevas:

| Archivo | Caso |
|---|---|
| `accounting-page.spec.ts` | El detalle del CFDI se abre en la fila siguiente al comprobante (`.detail-row`), no al final, y «Ocultar» lo cierra. |
| `maps-logistics.spec.ts` | Combina los resultados de Google (domicilio en vez de *plus code*, más CP, estado y país). Mover el pin reemplaza toda la dirección y sin dirección conserva la capturada. Detecta `REQUEST_DENIED`. |
| `dashboard.spec.ts` | `versionLabel('1.0.1')` → `v1.0.1 Beta`. |

No se verificó con un usuario real en el navegador (clic en el mapa de `/branches` con sesión iniciada). Requiere
habilitar primero Geocoding API en la llave.

## 11. Entorno de demostración `DIGIPAC_PRUEBA` (20/11/2026)

Entorno aislado para presentar y ensayar la 1.0.1 Beta: http://localhost:4280 o http://127.0.0.1:4280, con los contenedores
`digipac-front-prueba` y `digipac-api-prueba` sobre `DIGIPAC_PRUEBA`. Producción (`:4200`, `LOGAPI_CON`) sigue aparte, y
`DIGIPAC_E2E` queda reservada para la suite E2E. Arquitectura y red local: [Despliegue.md](Despliegue.md#entornos-y-puertos).
Guion de 18 pasos: [GuionDemo.md](GuionDemo.md).

| Verificación | Resultado |
|---|---|
| Siembra `Digipac/e2e/demo/seed_demo.py` por la API real | ✅ Con las mismas validaciones de negocio que en operación: línea de crédito con autorización de Dirección (cuatro ojos), evaluación de crédito, capacidad de la unidad y transiciones del pedido por etapas. |
| Usuarios `.demo@digipac.local` (6 roles, contraseña `Demo#Digipac2026`) | ✅ Los seis inician sesión. |
| Crédito al límite (`DEMO-LIM`) | ✅ Línea de $80,000 con saldo de $69,078 (86 %). Una venta a crédito de $15,000 responde «Limitada», hasta $10,922. |
| Monitor fiscal SAT | ✅ 16 timbrados, 2 con error `PAC_UNAVAILABLE` (A-18 y A-19, sembrados con `prueba_stack.ps1 up -PacOutage`) y 1 cancelado (A-12, motivo 02) |
| Rutas | ✅ Carga #5 asignada (YUC-DEMO-03, `chofer.demo`), cargas #3 y #4 en tránsito, VENTA-000014 y 000015 pendientes de ruteo |
| Idempotencia | ✅ Una segunda corrida de `seed_demo.py` no creó nada. |
| Reversión `reset_demo.ps1 -To lista` | ✅ Restaura el respaldo `DIGIPAC_PRUEBA_demo_lista_20261120.bak` y vuelve a levantar el entorno. |
| Aislamiento | ✅ `LOGAPI_CON` tiene 0 clientes y 0 usuarios de demo, y `DIGIPAC_E2E` no se usó. `digipac-sqlserver`, `digipac-backend` y `digipac-frontend` no se reiniciaron. |

Pendiente de verificar:
- **Navegador:** el recorrido visual (pantallas con sesión iniciada) no se revisó; se comprobó por API.
- **Pin de sucursales:** el autocompletado requiere Geocoding API y los orígenes `:4280/*` y `127.0.0.1:4280/*` en la llave del navegador.
- **Red local:** el acceso desde otra computadora (`0.0.0.0:4280`) no se probó.

## 12. Ajustes de Ventas y Clientes (23/11/2026, sin publicar en producción)

| Verificación | Resultado |
|---|---|
| Backend xUnit (contenedor SDK 10) | ✅ **387/387**: las 383 previas más 4 de `CustomerOnboardingTests` (alta sin RFC, alta con RFC y duplicados, importación idempotente con línea pendiente de Dirección, importación todo o nada) |
| Frontend Vitest | ✅ **211/211** en 39 archivos: 206 previas más 2 de `sales-page.spec.ts` y 3 de `customer-quick-create.spec.ts` |
| `ng build` (producción) | ✅ Sin advertencia nueva; `sales-page.scss` dentro del presupuesto de 6 kB |
| Navegador · requerimiento 1 (fila de cliente) | Antes: el select del catálogo quedaba 30 px arriba del resto. Ahora: los 5 controles quedan en 417 px sin cliente, con «Frecuente» y con «No frecuente / nuevo» |
| Navegador · requerimiento 2 (total a pagar) | Antes: inputs de la tabla −15 px y botones del pie −12 px. Ahora: 0 de 29 controles se movieron con un total de $2,173,058.16 |
| Navegador · requerimiento 3 (Cotizaciones) | Antes: con `ventas.demo` (Matriz Mérida) se elegía «Construpac Oficinas» → 403 y lista vacía. Ahora: `/sales?tab=quotes` en frío carga las 4 cotizaciones de Matriz Mérida |
| Clientes en navegador | Botones «Nuevo cliente» y «Registrar clientes existentes»; el diálogo carga 20 regímenes; la plantilla .xlsx/.csv se descarga; `dryRun` con la plantilla → 2 altas, 0 errores, sin guardar |

Entorno de la verificación:
- **Contenedores:** solo `digipac-api-prueba` y `digipac-front-prueba`, con las imágenes `digipac-api:1.0.1-dev` y `digipac-front:1.0.1-dev`, sobre `DIGIPAC_PRUEBA`. No se guardaron datos.
- **Producción:** `digipac-backend`, `digipac-frontend` y `digipac-sqlserver` no se reiniciaron, y `LOGAPI_CON` no se tocó.
- **Volver a las imágenes 1.0.1 en la demo:** `Digipac\e2e\demo\prueba_stack.ps1 up`.
- **Al construir la imagen de frontend desde Git Bash:** usar `MSYS_NO_PATHCONV=1`. Si no, `--build-arg API_BASE_URL=/api` se convierte en `C:/Program Files/Git/api` y el login falla con «No fue posible conectarse con la API».

Punto 5 (crédito sin buró automático):
- **Scripts:** la migración `Database/006_AddCreditHistoryReviews.sql` y su `_Rollback.sql` están preparadas, pero **no se aplicaron en ninguna base**.
- **Arranque de la API:** solo ejecuta `002_ImportMaterials.sql`, así que el 006 nunca corre solo.

## 13. Historial crediticio entregado (23/11/2026, sin publicar en producción)

| Verificación | Resultado |
|---|---|
| Migración 006 en `DIGIPAC_PRUEBA` | ✅ Respaldo `DIGIPAC_PRUEBA_pre_006_20261123.bak` (`CHECKSUM` válido). Aplicar → tabla, columna, 2 FK, 2 índices y 2 CHECK. Re-aplicar → sin cambios. Revertir → sin objetos. Re-revertir → sin cambios. Aplicar → igual al primero. Las 6 evaluaciones quedaron intactas en todo el ciclo. |
| Migración EF | ✅ `20261123120000_AddCreditHistoryReviews`, generada con `dotnet ef` en el contenedor del SDK. Idéntica al 006 y el snapshot solo agrega. En `DIGIPAC_PRUEBA` la API arranca con «No migrations were applied». |
| Backend xUnit | ✅ **394/394**: 387 previas, menos la prueba de autorización de buró retirada, más 8 de `CreditHistoryTests` (sin historial, sin score, desfavorable, el más reciente gana, validaciones, PDF con SHA-256, vigencia configurable y línea con Dirección) |
| Frontend Vitest | ✅ **214/214** en 39 archivos. `ng build` sin advertencias nuevas. |
| API real en la demo | ✅ 6 historiales sembrados (con y sin score, favorables, desfavorables y con PDF) y re-siembra idempotente. DEMO-LIM pide $15,000 → «Limitada» hasta $10,922 (historial #7, score 838). DEMO-PEND → línea sugerida de $56,000 a 30 días. DEMO-RED → no califica (desfavorable). PDF → `%PDF-1.4`. Un archivo que no es PDF → 400. |
| Navegador (`:4280`) | ✅ En Clientes, el historial de DEMO-LIM con PDF y la línea sugerida de $79,000 a 45 días; registro desde la interfaz con PDF para «Edificaciones Yucatán» (vigente, sin score, revisor por nombre). En Ventas, el historial vigente se muestra y la evaluación sale «Aprobado parcialmente hasta $10,922»; ya no se pide la autorización del buró. |
| Persistencia de PDF | ✅ Con el volumen `digipac-prueba-appdata`, los PDF sobreviven a `prueba_stack.ps1 up` y a `reset_demo.ps1 -To lista` (nuevo respaldo `…_demo_lista_20261123.bak`). |

Hallazgos corregidos durante la verificación:
- **Nombre del PDF:** con la ruta completa de Windows se guardaba `C:\...\archivo.pdf`, porque en Linux `Path.GetFileName` no corta en «\».
- **Revisor:** se mostraba el id interno; ahora aparece su usuario (`ReviewedByUsername`).
- **Moneda:** el motivo de la línea sugerida mostraba «¤74,646» por la cultura del servidor; se fijó es-MX.
- **Selector de archivo:** seguía mostrando el PDF después de guardar.
- **Demo sin volumen:** el contenedor de prueba perdía los PDF en cada recreación.

No verificado:
- **E2E:** no se ejecutó (V-5); se actualizó para el flujo nuevo.
- **`LOGAPI_CON`:** no se tocó.
