# Auditoría de código — LOGAPI-CON v1.0.0

**Fecha:** 06/11/2026 · **Tipo:** análisis estático, sin cambios al código · **Auditor:** Claude (QA / Seguridad)

## 0. Alcance y limitaciones

| Capa | Revisado | No revisado |
|---|---|---|
| Backend `LOGAPI-CON/` (.NET 10, EF Core, SQL Server) | `Program.cs`, `appsettings*.json`, los 14 controladores, `Services/*`, `Security/*`, `DTOs/*`, `Models/*`, `Data/AppDbContext.cs`, `Data/InventorySchemaBootstrap.cs`, `Database/001_*.sql` | `Migrations/*` (solo se cruzaron contra el modelo), `Database/002_ImportMaterials.sql` (377 KB, datos) |
| Frontend `LOGAPI-CON-FRONT/` (Angular 21) | `package.json`, `angular.json`, `environment.ts`, `app.routes.ts`, `app.config.ts`, guards, interceptor, los 13 servicios `core/services`, modelos, `dashboard`, `pending-orders`, `sales-history` | **Componentes de `features/*/pages/*`** (login, orders, loads, routes, tracking, inventory, sales, purchases, users, vehicles): el puente de archivos no pudo leerlos por la profundidad de carpetas. |

> Los hallazgos de frontend que dependen de la lógica dentro de esas páginas quedan pendientes. Para cubrirlos, conecta la carpeta `LOGAPI-CON-FRONT\src\app\features` y hago una segunda pasada.

**Escala de severidad:** 🔴 Crítica (explotable o rompe un flujo principal) · 🟠 Alta · 🟡 Media · 🔵 Baja / deuda técnica.

---

## 1. Resumen ejecutivo

| Severidad | Cantidad | Temas principales |
|---|---|---|
| 🔴 Crítica | 7 | Endpoint anónimo con datos de clientes, secretos en el repo, API key de Maps expuesta, RBAC incompleto en cambio de estatus, flujo de retorno de vehículo inalcanzable, página de pedidos sin ruta, build de producción apuntando a `http://localhost` |
| 🟠 Alta | 18 | Falta de atomicidad en planeación y efectos secundarios, carreras y sobreventa sin control de concurrencia, escalamiento de privilegios en usuarios, evidencias sin validar contenido, importación Excel sin kardex, sin manejo global de excepciones, token en `sessionStorage` |
| 🟡 Media | 27 | Huecos de auditoría (historial de estatus), lógica de traspaso invertida, reservas que nunca se liberan, consultas sin paginar, agregaciones en memoria, máquina de estados mezclada |
| 🔵 Baja | 20 | Código muerto, inconsistencias de contratos, accesibilidad, tipados incompletos |

**Las 5 acciones de mayor retorno:**

1. Quitar `[AllowAnonymous]` de `GET /api/Orders/{id}` y rotar todos los secretos (JWT, contraseña bootstrap, API key de Google).
2. Completar la matriz de roles por estatus en `PATCH /api/Orders/{id}/estatus` y aplicar la política `CanCorrectOrderStatus` a la corrección directa.
3. Hacer atómicos (una sola transacción + `RowVersion` en `DeliveryOrder`) la planeación de rutas, la asignación de cargas y los efectos sobre vehículos y cargas.
4. Rediseñar el ciclo de vida de `Load` (hoy nunca pasa a `InTransit` y el retorno es inalcanzable).
5. Crear `environment.production.ts` con `fileReplacements`, y registrar la ruta de `orders-page`.

---

## 2. Arquitectura observada

```mermaid
flowchart LR
  subgraph FE["Frontend Angular 21 (SPA)"]
    LP[LoginPage] --> AS[Auth service<br/>sessionStorage]
    G[authGuard / roleGuard] --> AS
    INT[authInterceptor<br/>Bearer en TODAS las peticiones] --> AS
    PAGES[Páginas features/*] --> SVC[Services core/*]
    SVC --> INT
    GML[GoogleMapsLoader<br/>API key en bundle] --> GMAPS[(Google Maps JS)]
  end

  subgraph BE["API ASP.NET Core (.NET 10)"]
    MW[CORS → HTTPS redirect → JWT AuthN → AuthZ] --> CTRL
    CTRL[Controllers]
    CTRL -->|Orders, Vehicles, Users, Route| REPO[Repositorios Sql*]
    CTRL -->|Loads, Inventory, Sales, Materials,<br/>Evidence, Partial, Purchases, MasAdmin| DB
    CTRL --> OSS[OrderStatusService]
    CTRL --> RPS[RoutePlanningService]
    RPS --> REPO
    RPS --> MAPS[GoogleMapsService]
    REPO --> DB
    OSS --> DB
    RPS --> DB
  end

  INT -->|HTTP JSON| MW
  MAPS -->|Routes API v2| GROUTES[(Google Routes)]
  DB[(SQL Server<br/>AppDbContext)]
  FS[(App_Data/Evidence<br/>disco local)]
  CTRL -->|archivos| FS
  BOOT[Startup: MigrateAsync +<br/>InventorySchemaBootstrap +<br/>usuario IT bootstrap] --> DB
```

**Observación de diseño:** conviven tres estilos de acceso a datos (repositorios, servicios con `AppDbContext` y controladores con `AppDbContext` directo). La lógica de negocio crítica (asignación de cargas, liberación de vehículos, ventas, ajustes de inventario) vive en controladores, lo que impide transacciones coherentes y pruebas unitarias.

---

## 3. Hallazgos — Backend

### 3.1 Seguridad (OWASP Top 10)

| ID | Sev. | Ubicación | Hallazgo | Impacto |
|---|---|---|---|---|
| SEC-01 | 🔴 | `OrdersController.GetById` | `[AllowAnonymous]` (el `[Authorize]` está comentado). Los IDs son enteros secuenciales. | **A01 Broken Access Control / IDOR**: cualquiera en internet puede enumerar `/api/Orders/1..N` y obtener cliente, dirección, coordenadas, peso y folio. Fuga de datos personales. |
| SEC-02 | 🔴 | `appsettings.json` | `Auth:Jwt:SigningKey` y `Auth:BootstrapUser:Password` en texto plano en un archivo versionado (hay `.git`). Existe `UserSecretsId` en el `.csproj` pero no se usa para esto. | **A02/A05**: quien tenga el repo puede firmar JWT válidos con rol `IT` y entrar como cualquier usuario. La contraseña bootstrap `admin` es conocida. |
| SEC-03 | 🔴 | `OrdersController.ChangeStatus` | La validación de rol por estatus solo cubre 11 estatus. **No hay control para** `Cancelled`, `Validated`, `PendingInventoryValidation`, `PendingLogisticsValidation`, `PartiallyDelivered`, `Returned`, `Created`. | Un `Driver` o `Inventory` puede **cancelar** pedidos (`Created→Cancelled`, `Routed→Cancelled`…) o marcar `PartiallyDelivered` sin pasar por `PartialDeliveriesController` (sin registrar peso entregado). |
| SEC-04 | 🟠 | `OrdersController.ChangeStatus` + `Program.cs` | La corrección directa (`allowDirectCorrection`) se habilita para `Administrator/Owner/IT` con **cualquier** `TicketReference` no vacío, y salta la máquina de estados por completo. La política `CanCorrectOrderStatus` (solo Admin/IT) **está definida y nunca se usa**. | `Owner` puede hacer correcciones que la política prohíbe; un ticket `"x"` basta para llevar `Created→Finished`. |
| SEC-05 | 🟠 | `OrdersController.ChangeStatus` (`IsRollback`) | El rol `Inventory` puede hacer rollback de **cualquier** etapa (p. ej. `Finished→Delivered`, `InTransit→SupervisorValidated`), no solo las de inventario. | Manipulación de etapas logísticas por un rol ajeno. |
| SEC-06 | 🟠 | `UsersController.UpdateRole` / `UpdateStatus` | `CanAssignRole` valida solo el rol **destino**, no el rol **actual** del usuario objetivo. `UpdateStatus` no valida jerarquía. | Un `Administrator` puede degradar a un `Owner` o `IT` a `Sales`, o desactivar al `Owner`. Escalamiento/abuso horizontal de privilegios. |
| SEC-07 | 🟠 | `AuthService.LoginAsync`, `AuthController` | Sin rate limiting, sin bloqueo por intentos, sin registro de intentos fallidos. Si el usuario no existe, se responde sin calcular hash. | **A07**: fuerza bruta viable. **Enumeración de usuarios por tiempo** de respuesta. |
| SEC-08 | 🟠 | JWT (`AuthService`, `Program.cs`) | Token de 30 min sin refresh ni revocación; `IsActive` y `Role` no se revalidan por petición. | Un usuario desactivado o degradado conserva acceso y rol viejo hasta 30 min. |
| SEC-09 | 🟠 | `DeliveryEvidenceController.Upload` | Se confía en `file.ContentType` (lo controla el cliente). La extensión se toma de `file.FileName` sin lista blanca. No se validan magic bytes. | Se puede guardar `.html`, `.svg` o `.exe` declarando `image/png`. En la descarga se devuelve el `ContentType` guardado, sin `X-Content-Type-Options: nosniff`. Riesgo de XSS almacenado o de distribuir malware. |
| SEC-10 | 🟠 | `DeliveryEvidenceController` / `PartialDeliveriesController` / `ChangeStatus` | Sin control de pertenencia: un `Driver` opera sobre **cualquier** pedido, no solo los de su carga. `Sales` puede descargar evidencias de cualquier pedido. | IDOR horizontal. |
| SEC-11 | 🟡 | `MaterialImportController.ReadXlsx` | Un `.xlsx` de 10 MB se descomprime completo en memoria (`ReadToEnd` + `XDocument.Parse`) sin límite de tamaño descomprimido. | **Zip bomb / DoS** de memoria. (XXE mitigado: `XDocument.Parse` prohíbe DTD por defecto). |
| SEC-12 | 🟡 | `GoogleMapsService.SanitizeGoogleError` → `RoutePlanningService` | Hasta 600 caracteres de la respuesta cruda de Google se devuelven al cliente en `MapDiagnostic`. | Fuga de detalles de configuración (proyecto, cuotas, mensajes de la key). |
| SEC-13 | 🟡 | `Program.cs` | Sin `UseHsts`, sin cabeceras de seguridad (CSP, `nosniff`, `frame-ancestors`), `AllowedHosts: "*"`. La política CORS se llama `FrontendDevelopment` pero se aplica también en producción, junto con orígenes de producción. | **A05**: endurecimiento insuficiente. |
| SEC-14 | 🟡 | `Program.cs` | `UseHttpsRedirection()` mientras el frontend llama a `http://localhost:5174`. Con el perfil `https`, el preflight CORS recibe un 307, y los navegadores no siguen redirecciones en preflight. | Fallos intermitentes de CORS según el perfil de arranque. |
| SEC-15 | 🔵 | `CreateUserRequest` | La contraseña solo exige 12 caracteres, sin complejidad ni lista de contraseñas filtradas. No hay endpoint de cambio o reseteo. | Higiene de credenciales. |

### 3.2 Lógica, flujo y manejo de estados

| ID | Sev. | Ubicación | Hallazgo | Impacto |
|---|---|---|---|---|
| LOG-01 | 🔴 | `LoadsController.ReturnVehicle` + `OrdersController.ReleaseVehicleWhenLoadIsCompleteAsync` | `Load.Status` **nunca** pasa a `InTransit` (ningún código lo asigna). Solo llega a `Finished` mediante `ReleaseVehicle…`, que **en el mismo paso** pone `vehicle.CurrentLoadId = null`. `ReturnVehicle` exige `Finished/InTransit` **y** `vehicle.CurrentLoadId == load.Id`. | **El endpoint de retorno es inalcanzable**: siempre responde 409. Nunca se registran ubicación ni hora de retorno. El vehículo aparece "disponible" en cuanto se entrega el último pedido, aunque no haya regresado. |
| LOG-02 | 🟠 | `RoutePlanningService.CreatePlanAsync` | Sin transacción: actualiza cada pedido con `UpdateAsync` (un `SaveChanges` por pedido), luego inserta cargas y luego bloquea vehículos, en tres pasos separados. | Si falla a la mitad, quedan pedidos `Routed` **sin carga** o cargas sin vehículo bloqueado. Estado inconsistente sin recuperación. |
| LOG-03 | 🟠 | `RoutePlanningService` / `LoadsController.Assign` | `DeliveryOrder` no tiene `RowVersion`. Dos planeaciones simultáneas (o una planeación y una asignación manual) leen los mismos pedidos `PendingRouting`. | **Doble asignación** del mismo pedido a dos cargas o vehículos. |
| LOG-04 | 🟠 | `OrdersController.ChangeStatus` | Los efectos secundarios (`DetachOrderFromActiveLoadAsync`, `ReleaseVehicle…`) se ejecutan **después** del commit del cambio de estatus, en otra transacción. | Si fallan, el estatus cambió pero la carga o el vehículo quedan desalineados. |
| LOG-05 | 🟠 | `OrdersController` (Cancel / Reschedule / Returned) | Solo se desasocia la carga en *corrección directa → PendingRouting*. Con `Cancelled`, `Rescheduled→PendingRouting` o `Returned→PendingRouting`, la fila `LoadOrder` permanece. | `LoadsController.Assign` rechaza el pedido ("ya asignado a una carga") **salvo** que tenga parciales. El pedido reagendado queda bloqueado. El vehículo de un pedido cancelado nunca se libera. |
| LOG-06 | 🟠 | `LoadsController.Assign` | La validación `existingAssignments` **exime** a cualquier pedido con al menos una entrega parcial, sin verificar si sigue en una carga activa. | Un pedido parcial puede asignarse a dos cargas activas a la vez. |
| LOG-07 | 🟠 | `SalesController.Create` | Comprobación de stock y reserva sin bloqueo (check-then-act). `WarehouseStock` sí tiene `RowVersion`, pero el `DbUpdateConcurrencyException` no se captura. | Sobreventa bajo concurrencia, o 500 sin mensaje al usuario. |
| LOG-08 | 🔵 | `SalesController.Create` | La rama de **compra** es un `else` implícito, y `localStock!` usa el operador *null-forgiving*. Hoy es seguro porque `[RegularExpression]` exige coincidencia completa y `Quantity ≥ 0.001` fuerza el 409 cuando no hay stock. Pero la seguridad depende de validaciones lejanas al punto de uso. | Si alguien relaja el DTO, cualquier acción desconocida crearía una orden de compra, o habría `NullReferenceException`. Conviene usar un `enum` y un `switch` exhaustivo. |
| LOG-09 | 🟡 | `SalesController.Create` (Transfer) | Se rechaza `DestinationWarehouseId == WarehouseId`, pero en un traspaso para surtir una venta el destino **debería ser** el almacén de venta. No se valida que el destino ≠ el origen real (`otherStock.WarehouseId`), ni que el destino exista. El stock origen no se reserva. | Traspasos con origen = destino, o hacia un almacén inexistente (FK → 500). Doble compromiso del stock origen. |
| LOG-10 | 🟡 | `SalesController` / ciclo de pedido | Las reservas (`QuantityReserved`) **nunca se liberan** (no hay lógica en Cancel ni Delivered) ni se convierten en `SaleDispatch`. `DeliveryOrder` no guarda `MaterialId`/cantidad. | El inventario disponible se degrada permanentemente. No hay trazabilidad entre venta y salida. |
| LOG-11 | 🟡 | `SalesController.Create` | `Weight = request.Weight > 0 ? … : WeightKg * Quantity`. El DTO exige `Weight ≥ 0.001`, así que la rama alternativa es inalcanzable. Si `WeightKg` es null el peso sería 0. | Lógica muerta. El planificador ignora pedidos con `Weight ≤ 0` en silencio (`continue`): quedarían en `PendingRouting` para siempre. |
| LOG-12 | 🟡 | `OrderStatusService.CanTransition` | Mezcla el flujo nuevo con el *legacy* (`PendingValidation→Planned→InPreparation→Assigned`), con transiciones dudosas: `Delivered→Rescheduled`, `Rescheduled→Cancelled`, `Cancelled→Returned` y rollback `Cancelled→Rescheduled`. | Rutas de estado no intencionales. Un pedido entregado puede reabrirse por el flujo legacy. |
| LOG-13 | 🟡 | `OrderStatusService.ChangeStatusAsync` | Transacción explícita para un único `SaveChanges` (redundante). La lectura y escritura sin token de concurrencia permite transiciones paralelas. | Historial con dos entradas desde el mismo `PreviousStatus`. |
| LOG-14 | 🟡 | `RoutePlanningService`, `LoadsController.Assign`, `SalesController`, `MasAdmin`, `OrdersController.Create` | Cambios de estatus (`→Routed`) y creaciones **sin** `OrderStatusHistory`. | Auditoría incompleta: el historial no refleja el ruteo ni la creación. |
| LOG-15 | 🟡 | `OrdersController.Update` | Permite editar peso, dirección y fecha de pedidos en **cualquier** estatus (`InTransit`, `Finished`). No recalcula `Load.TotalWeight` ni `LoadOrder.AssignedWeight`. | Sobrecarga de vehículos y datos históricos alterados. |
| LOG-16 | 🟡 | `VehiclesController.Update` | Permite poner `IsAvailable = true` a un vehículo con `CurrentLoadId` activo, sin limpiar la carga. `IsActive` se usa como "en ruta" (`RoutePlanning`, `Assign`), contradiciendo su documentación ("habilitada administrativamente"). | Doble asignación de vehículo. Semántica de datos corrupta. `GetAvailableAsync` no filtra `IsActive`. |
| LOG-17 | 🟡 | `RoutePlanningService` | El orden es `Sector → PriorityLevel → IsPriority`: la prioridad queda subordinada al sector. Es *first-fit* greedy por vehículo de mayor capacidad. Con una sola parada no calcula ruta. | Pedidos urgentes de otro sector quedan fuera. Uso subóptimo de flota. |
| LOG-18 | 🟡 | `InventoryController.Adjust` | `AverageUnitCost = request.UnitCost` en **cualquier** ajuste, incluido `AdjustmentDecrease`. | Corrompe el costo promedio ponderado y la valuación del inventario. |
| LOG-19 | 🟠 | `MaterialImportController.Import` | Sobrescribe `QuantityOnHand` **sin** `InventoryMovement`, puede dejarlo por debajo de `QuantityReserved`, y no valida que `warehouseId` exista. | Bypass del kardex (auditoría). Stock negativo disponible. FK violation → 500 que aborta toda la importación. |
| LOG-20 | 🔵 | `PartialDeliveriesController.Create` | No valida `RescheduledDate ≥ hoy` ni actualiza la carga o el vehículo. | Reagendados en el pasado. La carga sigue contando el peso completo. |

### 3.3 Excepciones no controladas y tipos

| ID | Sev. | Ubicación | Hallazgo |
|---|---|---|---|
| EXC-01 | 🟠 | `Program.cs` | No hay `UseExceptionHandler` / `AddProblemDetails`. Las `ArgumentException` de `SqlVehicleRepository.ValidateVehicle`, los `DbUpdateConcurrencyException` (Vehicle/WarehouseStock con `RowVersion`), las violaciones FK/únicas (placas, transfer folio) y `InvalidDataException` del Excel terminan en un **500 genérico**. En Development se expone el stack trace. |
| EXC-02 | 🟡 | `GoogleMapsService.CalculateRouteAsync` | `GetProperty("routes")`, `GetProperty("distanceMeters")` y `double.Parse(duration)` lanzan `KeyNotFoundException`/`FormatException` ante respuestas parciales (Google omite `routes` si no hay ruta). Queda mitigado por el `catch (Exception)` del planificador, pero el mensaje técnico se expone. No usa `CancellationToken` ni timeout explícito. |
| EXC-03 | 🟡 | `LoadsController.Assign` | El `catch (DbUpdateConcurrencyException)` solo cubre el segundo `SaveChanges`. Una violación del índice único `(LoadId, OrderId)` o una FK → 500. |
| EXC-04 | 🟡 | `InventorySchemaBootstrap.ApplyAsync` | Ejecuta 377 KB de SQL con un único `ExecuteSqlRaw`, sin transacción. Si el script contiene `GO` o falla a la mitad, el arranque falla y la tabla queda parcialmente poblada; el siguiente arranque **no reintenta** (`Materials.AnyAsync()` ya es true). |
| EXC-05 | 🟡 | `Program.cs` | Se ignora `PendingModelChangesWarning`. `Materials`, `WarehouseStocks` e `InventoryMovements` existen en el modelo EF pero se crean por SQL crudo. El *snapshot* y la BD divergen. Una futura `dotnet ef migrations add` intentará recrear esas tablas. |
| EXC-06 | 🔵 | `InMemoryVehicleRepository` | `new ArgumentNullException("mensaje")` usa el mensaje como `paramName`. (Clase sin uso). |
| EXC-07 | 🔵 | `DeliveryOrder.CustomerEntity = null!` | Navegación no anulable con FK `int?` anulable. Se serializa como `null` y engaña al compilador. |

### 3.4 Rendimiento y escalabilidad

| ID | Sev. | Ubicación | Hallazgo |
|---|---|---|---|
| PERF-01 | 🟠 | `RoutePlanningService` → `SqlOrderRepository.GetAllAsync` | Carga **todos** los pedidos históricos en memoria para filtrar `PendingRouting`. Debe filtrarse en SQL (ya existe índice por `Status`). |
| PERF-02 | 🟡 | `OrdersController.GetAll`, `LoadsController.GetAll`, `MaterialsController.GetAll`, `InventoryController.GetStocks` | Sin paginación. `Materials` ya trae miles de registros (script de 377 KB). |
| PERF-03 | 🟡 | `InventoryController.GetDashboard`, `PurchasesController.GetDashboard` | Traen tablas completas a memoria para agregar en C#. Deben ser agregaciones SQL (`GroupBy` traducible). |
| PERF-04 | 🟡 | `MaterialImportController` | N+1: dos consultas por fila del Excel. Con 5 000 filas son unas 10 000 idas a la BD. |
| PERF-05 | 🔵 | `OrdersController.GetPagedAsync` | `Contains` → `LIKE '%term%'` en 4 columnas, sin índice útil. Aceptable a corto plazo; considerar Full-Text. |
| PERF-06 | 🔵 | `Program.cs` | `MigrateAsync` y bootstrap en cada arranque, en el proceso web. En multi-instancia hay carrera de migraciones. |

### 3.5 Malas prácticas / deuda técnica

| ID | Sev. | Hallazgo |
|---|---|---|
| DT-01 | 🟡 | `IOrderStatusService` declara una firma y un `StatusChangeResult` anidado distintos de los de `OrderStatusService`, que **no implementa** la interfaz. Hay dos tipos `StatusChangeResult`. |
| DT-02 | 🔵 | Código muerto: `InMemory*Repository` (3), `PurchaseOrderHistory` (sin namespace y fuera del `DbContext`), `WorkflowApproval`, `WorkflowNotification`, `Customer` sin endpoints. Bloque comentado en `Program.cs`. `using` innecesarios (`System.Runtime.InteropServices`, `HttpResults`). |
| DT-03 | 🔵 | `builder.Services.AddControllers()` registrado dos veces. |
| DT-04 | 🔵 | Las entidades EF se devuelven directo en las respuestas (`DeliveryOrder`, `Load`, `Material`, `DeliveryEvidence` con `StoredFileName`). Acopla el contrato al esquema y expone campos internos. |
| DT-05 | 🔵 | `PurchaseOrderLine` y `WarehouseTransferLine` referencian el material por `PartNumber` (texto), sin FK a `MATERIALS`. Rompe la integridad referencial. |
| DT-06 | 🔵 | `VEHICLES.LicensePlate` sin índice único. |
| DT-07 | 🔵 | La extracción de `userId` (`NameIdentifier ?? "sub" ?? Name`) está copiada en 8 lugares. `UsersController.CurrentUserId` solo usa `NameIdentifier`, distinto del resto. |
| DT-08 | 🔵 | Mensajes de error inconsistentes: `BadRequest("texto")` frente a `{ message }`. Typos ("model del veículo", "PartialDeliverieController.cs"). Rutas mezcladas en español e inglés (`/estatus`, `/historial`). |
| DT-09 | 🔵 | Sin pruebas automatizadas en backend. Hay `vitest` en el frontend, pero solo `app.spec.ts`. |

---

## 4. Hallazgos — Frontend (parcial)

| ID | Sev. | Ubicación | Hallazgo | Impacto |
|---|---|---|---|---|
| FE-01 | 🔴 | `environments/environment.ts` | `googleMapsApiKey` real en el código fuente versionado. | Cualquiera puede usarla y generar costo. **Rotarla y restringirla por HTTP referrer y API** en Google Cloud. |
| FE-02 | 🔴 | `angular.json` / `environments` | No existe `environment.production.ts` ni `fileReplacements`. El build de producción usa `production: false` y `apiBaseUrl: 'http://localhost:5174/api'`. | El build desplegado en `construpac.com` llamará a `localhost` por HTTP. La app queda inservible y genera *mixed content*. |
| FE-03 | 🔴 | `app.routes.ts` | `features/orders/pages/orders-page` (≈42 KB entre ts y html, el componente más grande) **no está enrutado**. `/orders` y `/pending-orders` cargan ambos `PendingOrdersPage`, que es de solo lectura. | La UI de creación de pedidos, cambio de estatus, evidencias y parciales es inaccesible desde la navegación. Regresión funcional. |
| FE-04 | 🟠 | `core/services/auth.ts` | El JWT se guarda en `sessionStorage` y `index.html` no define CSP. | Ante cualquier XSS el token se exfiltra. Se recomienda una cookie `HttpOnly; Secure; SameSite` o, como mínimo, una CSP estricta. |
| FE-05 | 🟠 | `interceptors/auth.interceptor.ts` | Adjunta `Authorization: Bearer` a **cualquier** URL que use `HttpClient`, no solo a `apiBaseUrl`. No maneja 401/403 (no hay logout ni redirección). | Fuga del token a terceros si se agrega una llamada externa. Al expirar el token la UI queda con errores genéricos. |
| FE-06 | 🟡 | `auth.ts.isAuthenticated` | La expiración se toma de `expiresAtUtc` del cuerpo de la respuesta, no del `exp` del JWT. El rol también se lee del JSON en `sessionStorage`. | Es manipulable por el usuario. Es solo UX (el backend valida), pero la UI puede mostrar módulos indebidos. |
| FE-07 | 🟡 | `role.guard.ts` / `dashboard.ts` | El *bypass* `role === 'it'` y las listas de roles están duplicadas a mano entre rutas, dashboard y backend, y ya divergen: `/orders` excluye `Sales`, pero el backend `GET /Orders` lo incluye; `Driver` ve "Seguimiento" pero no tiene acceso a `GET /Vehicles` ni `/Loads`. | Pantallas que cargan y fallan con 403. |
| FE-08 | 🟡 | `inventory.ts.adjustStock` | `movementEnumMap[...] ?? 6`: cualquier tipo desconocido se envía como **AdjustmentIncrease**. | Un error de tipo se convierte en un aumento de inventario silencioso. |
| FE-09 | 🟡 | `pending-orders-page.ts`, `sales-history-page.ts` | `subscribe` directo sin `switchMap` ni cancelación. Las búsquedas rápidas pueden pintar resultados viejos (condición de carrera). El estado no usa signals pese a Angular 21. | Datos desordenados en pantalla. |
| FE-10 | 🟡 | `sales-history-page.html` | La columna "Finalizado" muestra `scheduledDate`, no la fecha real de finalización (que no se expone). | Información engañosa. |
| FE-11 | 🔵 | `models/vehicles.model.ts`, `loads.model.ts` | Al tipado le faltan `isActive`, `currentLoadId`, `availabilityReason`, `routeMode`, `returnLocation`. `Load.status: number` sin enum ni etiquetas. | Pérdida de seguridad de tipos. |
| FE-12 | 🔵 | `index.html` | `lang="en"` con contenido en español (WCAG 3.1.1). El favicon es `.jfif`. | Accesibilidad y SEO. |
| FE-13 | 🔵 | `pending-orders` / `sales-history` | `input` sin `<label>`, tablas sin `<caption>` ni `scope`. Los botones de paginación no anuncian la página (WCAG 1.3.1, 4.1.2). | Accesibilidad. |
| FE-14 | 🔵 | `public/` | `construpac.png` de 2 MB, más tres `.jfif` de 0.5–0.7 MB servidos tal cual. | LCP lento. Usar WebP/AVIF redimensionado. |
| FE-15 | 🔵 | `.vscode/mcp.json` | `npx -y @angular/cli mcp` descarga y ejecuta sin versión fijada. | Riesgo menor de cadena de suministro en estaciones de desarrollo. |

---

## 5. Diagramas de flujo de procesos

### 5.1 Autenticación y autorización

```mermaid
sequenceDiagram
  autonumber
  actor U as Usuario
  participant LP as LoginPage
  participant AS as Auth (front)
  participant AC as AuthController
  participant SVC as AuthService
  participant R as SqlAuthUserRepository
  participant DB as SQL Server

  U->>LP: usuario + contraseña
  LP->>AS: login()
  AS->>AC: POST /api/Auth/login
  AC->>SVC: LoginAsync()
  SVC->>R: FindByUsernameAsync()
  R->>DB: SELECT AUTHUSERS
  alt no existe / inactivo
    SVC-->>AC: null (sin hash ⇒ respuesta más rápida, SEC-07)
    AC-->>AS: 401
  else existe
    SVC->>SVC: VerifyHashedPassword (PBKDF2)
    SVC->>SVC: JWT HS256 30 min {sub, unique_name, role, jti}
    AC-->>AS: 200 LoginResponse
    AS->>AS: sessionStorage(token, session) (FE-04)
  end
  Note over AS: roleGuard lee role de sessionStorage (FE-06)
  AS->>AC: Peticiones con Bearer (interceptor global, FE-05)
  Note over AC: JwtBearer valida firma/iss/aud/exp<br/>NO revalida IsActive/Role (SEC-08)
```

### 5.2 Ciclo de vida del pedido (máquina de estados actual)

```mermaid
stateDiagram-v2
  [*] --> Created: POST /Orders · /sales/orders · /mas-admin/orders<br/>(sin historial, LOG-14)
  Created --> Validated
  Validated --> PendingInventoryValidation
  PendingInventoryValidation --> InventoryValidated: Inventory/Admin/Owner/IT
  InventoryValidated --> PendingLogisticsValidation
  PendingLogisticsValidation --> LogisticsValidated: Logistics/Admin/Owner/IT
  LogisticsValidated --> PendingRouting: Logistics/Admin/Owner/IT
  PendingRouting --> Routed: RoutePlanningService o Loads/assign<br/>(sin historial, sin transacción)
  Routed --> ReadyToLoad
  ReadyToLoad --> Loaded
  Loaded --> SupervisorValidated: Supervisor+
  SupervisorValidated --> InTransit: Driver/Supervisor+
  InTransit --> ClientValidated
  ClientValidated --> Delivered: libera vehículo si toda la carga entregada (LOG-01)
  Delivered --> Finished
  InTransit --> PartiallyDelivered: /partial-deliveries o /estatus sin control (SEC-03)
  PartiallyDelivered --> Rescheduled
  Rescheduled --> PendingRouting: LoadOrder NO se elimina (LOG-05)
  Returned --> PendingRouting
  Created --> Cancelled: cualquier rol del endpoint (SEC-03)
  Routed --> Cancelled
  ReadyToLoad --> Cancelled
  Delivered --> Rescheduled: transición legacy (LOG-12)
  Rescheduled --> Cancelled: legacy
  Cancelled --> Returned: legacy
  note right of Created
    Corrección directa (Admin/Owner/IT + cualquier ticket)
    permite saltar a CUALQUIER estado (SEC-04)
  end note
```

### 5.3 Proceso de cambio de estatus (`PATCH /api/Orders/{id}/estatus`)

```mermaid
flowchart TD
  A[Request ChangeOrderStatusRequest] --> B{userId en claims?}
  B -- No --> X1[401]
  B -- Sí --> C{IsRollback y rol ∉ Admin/Owner/IT/Inventory?}
  C -- Sí --> X2[403]
  C -- No --> D[allowDirectCorrection = privilegiado && ticket != vacío]
  D --> E{Chequeo de rol por NewStatus<br/>solo 11 de 24 estatus}
  E -- falla --> X2
  E -- pasa / estatus no cubierto --> F[OrderStatusService.ChangeStatusAsync]
  F --> G{Validaciones: reason ≥3, enum válido}
  G -- inválido --> X3[400]
  G --> H[SELECT pedido, tracking, sin RowVersion]
  H -- null --> X4[404]
  H --> I{directCorrection ? IsValidDirectCorrection<br/>: rollback ? CanRollbackOnStage<br/>: CanTransition}
  I -- No --> X5[409]
  I -- Sí --> J[BEGIN TX → UPDATE status + INSERT history → COMMIT]
  J --> K{directCorrection && NewStatus == PendingRouting?}
  K -- Sí --> L[DetachOrderFromActiveLoadAsync<br/>TX separada · LOG-04]
  K -- No --> M
  L --> M{Status ∈ Delivered/Finished?}
  M -- Sí --> N[ReleaseVehicleWhenLoadIsCompleteAsync<br/>Load=Finished, Vehicle.CurrentLoadId=null · LOG-01]
  M -- No --> O[200 Order]
  N --> O
```

### 5.4 Planeación automática de rutas (`POST /api/Route/plan`)

```mermaid
sequenceDiagram
  autonumber
  participant FE as RoutesPage
  participant RC as RouteController
  participant RPS as RoutePlanningService
  participant OR as SqlOrderRepository
  participant VR as SqlVehicleRepository
  participant GM as GoogleMapsService
  participant DB as SQL Server

  FE->>RC: POST {date}
  RC->>RPS: CreatePlanAsync
  RPS->>OR: GetAllAsync() — TODOS los pedidos (PERF-01)
  RPS->>RPS: filtra PendingRouting ≤ fecha · ordena Sector→PriorityLevel→IsPriority
  RPS->>VR: GetAvailableAsync() (no filtra IsActive)
  loop por vehículo (capacidad desc)
    RPS->>RPS: first-fit por peso (omite Weight ≤ 0 en silencio)
    opt ≥2 paradas
      RPS->>GM: CalculateRouteAsync(direcciones)
      GM-->>RPS: distancia/duración/polyline o excepción → MapDiagnostic
    end
  end
  loop por pedido asignado
    RPS->>OR: UpdateAsync(Status=Routed) → SaveChanges (N veces, sin TX · LOG-02)
  end
  RPS->>DB: INSERT LOADS + LOADORDERS (SaveChanges)
  RPS->>DB: UPDATE VEHICLES IsAvailable=false, IsActive=false (SaveChanges)
  Note over RPS,DB: 3 commits independientes · sin historial de estatus · sin control de concurrencia (LOG-03)
  RPS-->>FE: PlanRouteResponse
```

### 5.5 Carga manual, entrega y retorno (flujo con bloqueo)

```mermaid
flowchart TD
  A[POST /Loads/assign] --> B{Vehículo existe y IsAvailable?}
  B -- No --> X1[404/409]
  B --> C{Pedidos existen y status ∈ PendingRouting/Routed?}
  C -- No --> X2[404/409]
  C --> D{¿LoadOrder existente?<br/>exime pedidos con parciales · LOG-06}
  D -- Sí --> X3[409]
  D --> E{Peso restante ≤ capacidad?}
  E -- No --> X4[409]
  E --> F[TX: INSERT Load Planned + LoadOrders<br/>UPDATE orders→Routed sin historial<br/>UPDATE Vehicle no disponible + VehicleHistory]
  F --> G[Pedidos avanzan por /estatus<br/>Load.Status permanece en Planned]
  G --> H{Último pedido Delivered/Finished}
  H --> I[ReleaseVehicle: Load=Finished<br/>Vehicle.IsAvailable=true, CurrentLoadId=null]
  I --> J[POST /Loads/id/return]
  J --> K{Load ∈ Finished/InTransit?}
  K -- Sí --> L{Vehicle.CurrentLoadId == Load.Id?}
  L -- No: ya es null --> X5[409 SIEMPRE · LOG-01]
  K -- No: Planned --> X6[409]
  style X5 fill:#ffdddd,stroke:#c00
  style X6 fill:#ffdddd,stroke:#c00
```

### 5.6 Venta con reserva / traspaso / compra (`POST /api/sales/orders`)

```mermaid
flowchart TD
  A[CreateSalesOrderRequest] --> B[Validación DTO<br/>else implícito para Purchase · LOG-08]
  B --> C[Lee material + stock local + mejor stock remoto<br/>sin bloqueo · LOG-07]
  C --> D{action}
  D -- Reserve --> E{localAvailable ≥ qty?}
  E -- No --> X1[409]
  D -- Transfer --> F{transferAvailable ≥ qty y destino informado?<br/>destino ≠ WarehouseId · LOG-09}
  D -- Purchase / cualquier otro --> G{IsPurchasable y SupplierId?}
  E -- Sí --> H
  F -- Sí --> H
  G -- Sí --> H[TX: INSERT DeliveryOrder Created<br/>sin historial · sin MaterialId · LOG-10]
  H --> I{rama}
  I -- Reserve --> J[QuantityReserved += qty<br/>InventoryMovement SaleReservation<br/>nunca se libera]
  I -- Transfer --> K[INSERT WarehouseTransfer Requested<br/>sin reservar origen]
  I -- else --> L[INSERT PurchaseOrder PendingApproval]
  J --> M[COMMIT · DbUpdateConcurrencyException no capturada → 500]
  K --> M
  L --> M
```

### 5.7 Inventario: ajuste e importación

```mermaid
flowchart LR
  subgraph Ajuste["POST /inventory/adjustments"]
    A1[Valida tipo ±, almacén y material activos] --> A2[TX: lee/crea WarehouseStock]
    A2 --> A3{OnHand ± qty < Reserved?}
    A3 -- Sí --> A4[409]
    A3 -- No --> A5[OnHand ±= qty<br/>AverageUnitCost = request.UnitCost · LOG-18<br/>INSERT InventoryMovement]
    A5 --> A6[COMMIT]
  end
  subgraph Import["POST /materials/import (.xlsx)"]
    B1[Copia a memoria · sin límite descomprimido · SEC-11] --> B2[Parse sheet1.xml]
    B2 --> B3[Por fila: SELECT material, SELECT stock · N+1]
    B3 --> B4[UPDATE material<br/>OnHand = valor del Excel<br/>SIN InventoryMovement · LOG-19]
    B4 --> B5[Un único SaveChanges]
  end
```

---

## 6. Matriz de endpoints auditados

| Método | Ruta | Autorización actual | Observación |
|---|---|---|---|
| POST | `/api/Auth/login` | Anónimo | Sin rate limit (SEC-07) |
| GET | `/api/Orders` | 9 roles (no Driver) | Sin paginación |
| GET | `/api/Orders/pending` · `/history` | Roles | Paginado 50 |
| GET | `/api/Orders/{id}` | **Anónimo** | 🔴 SEC-01 |
| POST/PUT | `/api/Orders` · `/{id}` | 6 roles | Update sin restricción de estatus (LOG-15) |
| PATCH | `/api/Orders/{id}/estatus` | 7 roles | 🔴 SEC-03, SEC-04, SEC-05 |
| GET | `/api/Orders/{id}/historial` | 5 roles | — |
| GET/POST | `/api/orders/{id}/evidence` · `/{eid}/file` | 7 roles | SEC-09, SEC-10 |
| GET/POST | `/api/orders/{id}/partial-deliveries` | 6 roles | SEC-10, LOG-20 |
| GET/POST | `/api/Loads` · `/assign` · `/{id}/return` | 5 roles | LOG-01, LOG-06 |
| POST | `/api/Route/plan` | Política `CanPlanRoutes` | LOG-02, LOG-03 |
| GET/POST/PUT | `/api/Vehicles…` | 4–5 roles | LOG-16 |
| GET/POST/PUT/PATCH | `/api/Users…` | Política `CanManageUsers` | SEC-06 |
| GET/POST | `/api/inventory/stocks` · `/dashboard` · `/kardex/{id}` · `/adjustments` | 7 / 5 roles | LOG-18, PERF-03 |
| GET/POST/PUT | `/api/materials` · `/import` | 6 / 4 roles | LOG-19, SEC-11 |
| POST | `/api/sales/availability` · `/orders` | 4 roles | LOG-07…LOG-11 |
| GET | `/api/purchases/dashboard` | 6 roles | PERF-03 |
| POST | `/api/integrations/mas-admin/orders` | 5 roles | Idempotente por folio ✔ (no hay credencial de integración máquina-a-máquina) |

---

## 7. Aspectos positivos

- Hash de contraseñas con `PasswordHasher` (PBKDF2) e índice único en `Username`.
- Validación JWT completa (issuer, audience, firma, lifetime, `ClockSkew` de 30 s).
- DTOs de entrada con DataAnnotations y `[ApiController]` (400 automático).
- `RowVersion` en `Vehicle` y `WarehouseStock`. Índice único filtrado en `ExternalFolio` e importación MAS-Admin idempotente con manejo de carrera.
- Archivos de evidencia guardados con nombre GUID fuera de `wwwroot` (sin *path traversal*).
- Historial de cambios de vehículo campo por campo. Kardex de inventario en ajustes y reservas.
- Frontend con lazy loading por ruta, `standalone`, control flow `@for/@if` y guards funcionales.

---

## 8. Recomendaciones priorizadas (sin implementar)

| Prioridad | Acción | Hallazgos |
|---|---|---|
| P0 (inmediato) | Restaurar `[Authorize]` en `GET /Orders/{id}`. Rotar la signing key, la contraseña bootstrap y la Maps API key; mover los secretos a User Secrets / Key Vault / variables de entorno; restringir la key por referrer. | SEC-01, SEC-02, FE-01 |
| P0 | Matriz declarativa `estatus → roles permitidos` (diccionario único) aplicada a **todos** los estatus. Corrección directa solo bajo la política `CanCorrectOrderStatus`, con formato de ticket validado. | SEC-03, SEC-04, SEC-05 |
| P0 | `environment.production.ts` + `fileReplacements`; enrutar `OrdersPage`. | FE-02, FE-03 |
| P1 | Servicio de dominio `LoadLifecycleService`: Planned→Loaded→InTransit→Delivered→Returned, liberando el vehículo **solo en el retorno**. Desasociar `LoadOrder` en Cancel/Reschedule/Return. | LOG-01, LOG-05, LOG-06 |
| P1 | `RowVersion` en `DeliveryOrder`. Transacción única en planeación y en efectos de estatus. Filtrar en SQL. Registrar `OrderStatusHistory` en todo cambio. | LOG-02…LOG-04, LOG-13, LOG-14, PERF-01 |
| P1 | `UseExceptionHandler` + `ProblemDetails` + mapeo de `DbUpdateConcurrencyException` → 409 y `DbUpdateException` → 409/400. | EXC-01, LOG-07 |
| P1 | Rate limiting (`AddRateLimiter`) en login, bloqueo progresivo, hash *dummy* para usuarios inexistentes, `security stamp` o validación de `IsActive` en `OnTokenValidated`. | SEC-07, SEC-08 |
| P1 | Jerarquía de roles en `UsersController` (no gestionar usuarios de rango igual o superior). | SEC-06 |
| P1 | Evidencias: lista blanca de extensión derivada del tipo validado por magic bytes, re-encodificar imagen, `nosniff`, control de pertenencia del Driver. | SEC-09, SEC-10 |
| P2 | Ventas: regex anclada, reserva con bloqueo optimista y reintento, `MaterialId`/cantidad en el pedido (o `DeliveryOrderLine`), liberación de reservas, corrección de la lógica de traspaso. | LOG-07…LOG-11 |
| P2 | Importación Excel: límite descomprimido, carga previa en diccionario, movimientos de kardex, validación de almacén. Ajustes: costo promedio ponderado. | SEC-11, LOG-18, LOG-19, PERF-04 |
| P2 | Migración EF formal para inventario; eliminar el bootstrap SQL y la supresión de `PendingModelChangesWarning`; migraciones fuera del arranque. | EXC-04, EXC-05, PERF-06 |
| P3 | Interceptor limitado a `apiBaseUrl` con manejo de 401; cookie `HttpOnly` o CSP; roles centralizados en un único `role-permissions.ts`; signals + `switchMap`; accesibilidad. | FE-04…FE-14 |
| P3 | Limpieza de código muerto, DTOs de salida, unicidad de placas, FK de materiales en líneas, pruebas unitarias de la máquina de estados y de la planeación. | DT-01…DT-09 |

---

## 9. Guía rápida de verificación de los hallazgos críticos

```bash
# SEC-01: fuga anónima (sin token)
curl -s http://localhost:5174/api/Orders/1

# SEC-03: un Driver cancela un pedido (token de un usuario Driver)
curl -s -X PATCH http://localhost:5174/api/Orders/1/estatus \
  -H "Authorization: Bearer <TOKEN_DRIVER>" -H "Content-Type: application/json" \
  -d '{"newStatus":11,"reason":"prueba","ticketReference":null,"isRollback":false}'

# LOG-01: retorno inalcanzable — tras entregar todos los pedidos de una carga
curl -s -X POST http://localhost:5174/api/Loads/<ID>/return \
  -H "Authorization: Bearer <TOKEN_LOGISTICS>" -H "Content-Type: application/json" \
  -d '{"returnLocation":"Patio Mérida"}'   # → 409 "La carga no corresponde a la ruta activa…"

# FE-02: verificar URL de API en el bundle de producción
ng build && grep -o "localhost:5174" dist/*/browser/*.js | head -1
```

*Fin del informe. Este documento no modifica código; cada hallazgo debe validarse en el entorno del equipo antes de priorizarlo en el backlog.*
