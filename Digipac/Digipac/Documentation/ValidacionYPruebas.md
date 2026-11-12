# Digipac · Validación técnica e inventario de pruebas

> **Versión 1.0.0** (pre-producción) · ejecución del **11/11/2026** sobre el repositorio unificado ya renombrado a
> **Digipac** (antes LOGAPI-CON). Backend .NET 10 (`Digipac/Digipac`), pruebas xUnit (`Digipac/Digipac.Tests`),
> frontend Angular 21 (`Digipac/Digipac-Front`, pruebas Vitest).
> Flujos de negocio: [FlujosCorporativos.md](FlujosCorporativos.md) · pendientes: [Pendientes.md](Pendientes.md).

## 1. Resultado

| Verificación | Comando | Resultado |
|---|---|---|
| Compilación de la solución .NET | `dotnet build Digipac.slnx` | ✅ 0 errores · 0 advertencias de código ¹ |
| Pruebas de backend | `dotnet test Digipac.Tests` | ✅ **294 / 294** superadas (12/11/2026, tras la gobernanza de roles de 4 niveles) |
| Compilación frontend (desarrollo) | `ng build --configuration development` | ✅ sin errores |
| Compilación frontend (producción) | `ng build --configuration production` | ✅ sin errores · advertencias de presupuesto CSS heredadas ² |
| Pruebas de frontend | `ng test --watch=false` | ✅ **151 / 151** superadas en 31 archivos (12/11/2026) |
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
> `dotnet test Digipac.Tests --no-build -o <misma carpeta>`.

## 2. Inventario de pruebas de backend (xUnit · 294)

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

## 3. Inventario de pruebas de frontend (Vitest · 151)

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
