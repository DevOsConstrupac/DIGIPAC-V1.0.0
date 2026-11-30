# Digipac · Arquitectura, flujos de negocio y casos de uso

> Generado a partir del código fuente vigente (backend .NET 10 / frontend Angular 21), 08/11/2026.
> Solo describe comportamiento **implementado y cubierto por pruebas** (`Digipac.Tests`, `ng test`).
> Complementa a `CurrentBusinessFlows.md` (precios, surtido, ruteo detallado) y `FlujoPorDepartamento.md`.
> **Versión de la aplicación: 1.0.1 Beta** (19/11/2026; cambios en `NotasDeVersion.md`, pruebas 383/383 y 206/206 en
> `ValidacionYPruebas.md`, entornos `:4200` y `:4280` en `Despliegue.md`, demo en `GuionDemo.md`).
> **Consolidado vigente (v1.0.0, 11/11/2026):** `FlujosCorporativos.md` agrega la estructura del repositorio
> unificado, autenticación, registro de ventas y abonos, almacenes y traspasos, trazabilidad, importación desde
> Excel y los casos de uso CU-13 a CU-23. Pendientes del proyecto: `Pendientes.md`.
> **Gobernanza de roles (12/11/2026):** IT control total; Administración y Dirección solo lectura y PDF (Dirección
> sin IT ni Usuarios); roles operativos acotados. Matriz, diagramas y CU-24 a CU-30: `MatrizDeRoles.md`.
>
> Convención de errores: 400 solicitud inválida · 404 no existe · 409 conflicto de estado · 422 regla de negocio ·
> 500 inesperado (abre ticket de IT automático). Todas las respuestas de error son ProblemDetails con
> `message`, `errorCode`, `traceId` y `correlationId`.

## Índice

1. [Arquitectura](#1-arquitectura)
2. [Orden de venta multi-línea](#2-orden-de-venta-multi-línea)
3. [Ciclo de vida del ticket de IT](#3-ciclo-de-vida-del-ticket-de-it)
4. [Ruteo, cargas y seguimiento](#4-ruteo-cargas-y-seguimiento)
5. [Compras](#5-compras)
6. [Tablero logístico](#6-tablero-logístico)
7. [Casos de uso funcionales](#7-casos-de-uso-funcionales)
8. [Gobernanza de roles](#8-gobernanza-de-roles)
9. [Contabilidad, facturación CFDI 4.0 y cuentas por cobrar](#9-contabilidad-facturación-cfdi-40-y-cuentas-por-cobrar)

---

## 1. Arquitectura

```mermaid
flowchart LR
  subgraph FE["Angular 21 · zoneless + signals"]
    UI[Pantallas por módulo] --> SVC[Servicios HTTP core/services]
    SVC --> INT[authInterceptor + errorInterceptor]
    RT[RealtimeHub SignalR] --> NS[NotificationsService]
    MAP[Google Maps + MapMotion + FleetClusterer]
  end
  subgraph BE[".NET 10 Web API"]
    CTRL[Controllers] --> SRV[Servicios de dominio]
    SRV --> WF[Workflow: OrderTransitionService / LoadLifecycleService]
    SRV --> DB[(SQL Server · EF Core 10)]
    GEH[GlobalExceptionHandler] --> INC[SystemIncidentService]
    INC --> DB
    HUB[NotificationHub SignalR]
  end
  INT -->|JWT · X-Correlation-Id| CTRL
  HUB --> RT
  CTRL -.->|500| GEH
```

| Capa | Responsabilidad | Ubicación |
|---|---|---|
| Controladores | Autorización por rol, validación de DTO, traducción HTTP | `Digipac/Controllers` |
| Servicios de dominio | Reglas de negocio, transacciones, folios | `Digipac/Services`, `Digipac/Workflow` |
| Persistencia | Modelo EF, índices, conversiones | `Data/AppDbContext.cs`, `Migrations/` (se aplican al arrancar vía `Data/DatabaseInitializer.cs`; `ApplyMigrationsOnStartup = false` para hacerlo a mano) |
| Errores | ProblemDetails uniforme, bitácora con TraceId, ticket automático en 500 | `Errors/GlobalExceptionHandler.cs` |
| Frontend | Estado en signals (zoneless), interceptores, paginación en memoria, mapas animados | `Digipac/Digipac-Front/src/app` |

---

## 2. Orden de venta multi-línea

`SalesOrderService.CreateAsync` · `POST /api/sales/orders` · pantalla `/sales`.

```mermaid
flowchart TD
  A[Vendedor captura cliente, celular, dirección, partidas y forma de pago] --> B{Celular válido<br/>10 dígitos MX?}
  B -- No --> E400[400 sales.invalid_phone]
  B -- Sí --> C{Materiales únicos y almacén activo?}
  C -- No --> E400b[400 duplicated_materials / warehouse.invalid]
  C -- Sí --> D[Por partida: material activo, vendible y no obsoleto]
  D --> F{Forma de surtido}
  F -- Reserve --> F1{Existencia local suficiente?}
  F1 -- No --> E409[409 stock insuficiente]
  F1 -- Sí --> G
  F -- Transfer --> F2[Mejor almacén con existencia] --> G
  F -- Purchase --> F3{Proveedor activo y material comprable?}
  F3 -- No --> E400c[400 purchase_requires_supplier]
  F3 -- Sí --> G
  G[Precio: el capturado o la cotización de listas de precios<br/>con escala por volumen] --> H[Subtotal + IVA por partida, redondeo a 2 decimales]
  H --> P{Forma de pago}
  P -- Cash --> P1{Recibido ≥ total?} -- No --> E400d[400 efectivo insuficiente]
  P1 -- Sí --> Q[Paid · se calcula el cambio]
  P -- Card --> P2{Autorización ≥ 4 caracteres?} -- No --> E400e[400 card_reference_required]
  P2 -- Sí --> Q
  P -- Credit --> P3{Anticipo < total?} -- No --> E400f[400 down_payment_covers_total]
  P3 -- Sí --> R[Pending / Partial · saldo pendiente]
  Q --> S[Una transacción: pedido + partidas + pago + reservas,<br/>un traspaso por almacén origen, una requisición por proveedor]
  R --> S
  S --> T[Folio VENTA-000123 · historial · notificación a Ventas]
```

Abonos posteriores: `POST /api/sales/orders/{id}/payments` → rechaza pedidos que no son venta (422), cancelados o
ya liquidados (409) y abonos mayores al saldo (422). Al cubrir el saldo, `PaymentStatus = Paid`.

Contrato JSON: `payment.method` y los instrumentos viajan **por nombre** (`"Cash"`, `"Card"`, `"Credit"`,
`"BankTransfer"`) y también aceptan el número. Consulta pública del cliente: `POST /api/public/orders/lookup`
(celular + folio, sin sesión, 20 consultas/min por IP, respuesta genérica si no coincide).

---

## 3. Ciclo de vida del ticket de IT

`TicketService` / `SystemIncidentService` · `/api/tickets` · pantallas `/support` (todos) e `/it` (Administración e IT).

```mermaid
stateDiagram-v2
  [*] --> New: Usuario lo levanta en /support<br/>o el sistema lo abre por un error 500
  New --> InProgress: IT lo toma (queda como responsable si no había)
  New --> Resolved: requiere nota de solución
  New --> Closed: duplicado / improcedente (requiere motivo)
  InProgress --> New
  InProgress --> Resolved: requiere nota de solución
  InProgress --> Closed: requiere motivo
  Resolved --> InProgress: reapertura (limpia fecha de solución)
  Resolved --> Closed
  Closed --> InProgress: reapertura
```

```mermaid
flowchart TD
  X[Excepción no controlada en cualquier endpoint] --> Y[GlobalExceptionHandler clasifica]
  Y --> Z{¿Es 500 inesperado?}
  Z -- No: 4xx / 502 / 503 --> R1[ProblemDetails sin ticket]
  Z -- Sí --> H[Huella = tipo + método + ruta sin ids + primer marco propio]
  H --> O{¿Ticket System abierto con esa huella?}
  O -- Sí --> O1[Suma repetición, actualiza correlationId;<br/>≥ 10 repeticiones → prioridad Crítica]
  O -- No --> N[Nuevo ticket TK-xxxxxx · Software · Alta<br/>con correlationId, traceId, ruta, excepción y traza]
  O1 --> RESP[Respuesta 500 con incidentTicket]
  N --> RESP
  RESP --> FE[Toast: folio de rastreo + «IT ya recibió el ticket TK-…»]
```

Reglas: título 5–150 y descripción 10–4000 caracteres; solo IT/Administración asignan y cambian estatus; solo se
asigna a personal activo de IT o Administración; un usuario estándar ve únicamente sus tickets.

---

## 4. Ruteo, cargas y seguimiento

`RoutePlanningService.CreatePlanAsync` · `LoadLifecycleService` · pantallas `/routes`, `/loads`, `/tracking`.

```mermaid
flowchart TD
  A[Logística elige fecha, almacén de salida y de retorno] --> B[Candidatos: PendingRouting con fecha ≤ día de ruta]
  B --> C[Excluye pedidos en cargas activas y con peso pendiente ≤ 0]
  C --> D[Orden: prioridad → nivel → fecha programada → sector → antigüedad]
  D --> E[Asigna a unidades disponibles por capacidad y optimiza paradas]
  E --> F{¿Cambiaron pedidos o unidades durante el cálculo?}
  F -- Sí --> X[409 route.plan_stale · no se guarda nada]
  F -- No --> G[Cargas Planned + pedidos Routed + polilínea planeada]
  G --> H[ReadyToLoad → Loaded → Supervisión autoriza salida → InTransit]
  H --> I{Entrega}
  I -- Completa --> J[ClientValidated / Delivered → Supervisión cierra: Finished]
  I -- Parcial --> K[PartiallyDelivered → reprogramar remanente]
  I -- No entregado --> L[Returned → reprogramar]
  J --> M[Carga Finished → registrar retorno de la unidad → Returned]
```

Seguimiento GPS (`/tracking`): cada lectura desliza la flecha de la unidad con interpolación (1.4 s, curva suave) y la
gira por el camino corto hacia el rumbo del GPS (o el del desplazamiento si no llega); las unidades con señal vigente
muestran un halo pulsante; las rutas se trazan de origen a destino con chevrones que fluyen en el sentido del
recorrido; con zoom ≤ 14 las unidades cercanas se agrupan en un marcador con conteo y el ajuste de vista nunca pasa
de zoom 16. Todo se desactiva con `prefers-reduced-motion`.

---

## 5. Compras

`PurchaseOrderService` · `/api/purchases` · pantalla `/purchases`.

```mermaid
stateDiagram-v2
  [*] --> Draft: Solicitud (puede nacer sin proveedor;<br/>material activo, comprable, no obsoleto)
  Draft --> PendingApproval: Convertir a orden de compra<br/>(requiere proveedor y partidas)
  PendingApproval --> Approved: Aprobar (proveedor activo)
  Approved --> PartiallyReceived: Recepción parcial (kardex + existencia)
  Approved --> Received: Recepción total
  PartiallyReceived --> Received: Recibir el pendiente
  Draft --> Cancelled: con motivo ≥ 5 caracteres
  PendingApproval --> Cancelled
  Approved --> Cancelled: solo si nada recibido y no abastece una venta
  Received --> [*]
  Cancelled --> [*]
```

Recepción: solo `Approved` o `PartiallyReceived`, almacén destino activo, cada línea una vez y nunca más de lo
pendiente. Una compra generada por una venta (`DeliveryOrderId`) se resuelve desde ese pedido.

---

## 6. Tablero logístico

`LogisticsBoardService` · `GET /api/Orders/logistics-board?deliveredDays=7` · pantalla `/logistics`.

| Chip | Color | Estatus incluidos |
|---|---|---|
| Pendientes de ruteo | Ámbar | PendingLogisticsValidation, LogisticsValidated, PendingRouting, Rescheduled |
| En ruta / en tránsito | Azul (punto pulsante) | Routed, ReadyToLoad, Loaded, SupervisorValidated, InTransit, ClientValidated |
| Entregados | Verde esmeralda | Delivered, Finished (últimos 1, 7 o 30 días; máx. 90) |
| Incidencias / retrasos | Rojo coral | Returned, PartiallyDelivered y **cualquier pendiente o en ruta con fecha programada vencida** |

Los chips son de selección múltiple (OR); la búsqueda de texto se combina con ellos (AND) y filtra en el navegador
al instante. El tablero se recarga solo con cada notificación del flujo y cada 60 s. Máximo 1,000 pedidos por consulta.

---

## 7. Casos de uso funcionales

Cada caso indica actor, precondición, flujo principal, alternativas y la prueba que lo comprueba.

### CU-01 · Registrar una venta multi-producto de contado
- **Actor:** Ventas. **Precondición:** materiales vendibles con existencia (en desarrollo, `Database:SeedSampleData` los crea).
- **Flujo:** captura cliente, celular, dirección, sector y almacén → agrega partidas (precio vacío = cotizado) → elige Efectivo e indica lo recibido → guarda.
- **Resultado:** folio `VENTA-000123`, reservas por partida, cambio calculado, estatus de pago `Paid`.
- **Alternativas:** efectivo insuficiente (400), material duplicado (400), sin existencia para reservar (409).
- **Prueba:** `SalesModuleTests.Multi_line_cash_sale_…`, `SalesSeedAndContractTests.Seeded_catalog_supports_a_full_multi_line_cash_sale…`.

### CU-02 · Vender a crédito y liquidar después
- **Actor:** Ventas. **Flujo:** selecciona un cliente **candidato a crédito** → «Evaluar crédito» (buró + capacidad de pago, barra de score) → forma de pago Crédito con anticipo opcional → factura **PPD** timbrada, saldo a **cuentas por cobrar** a 30 días y ticket de venta parcial → en «Cobrar saldo pendiente» o en Contabilidad › Cuentas por cobrar registra abonos; cada abono emite su **complemento de pago (REP)**. Ver [Contabilidad.md §2.3](Contabilidad.md#23-venta-a-crédito-ppd-y-cuentas-por-cobrar).
- **Alternativas:** cliente no candidato o sin evaluación (422), monto financiado mayor a lo aprobado (422 `credit.exceeds_approval`), score bajo (Rechazado), abono mayor al saldo (422), pedido liquidado o cancelado (409).
- **Prueba:** `SalesSeedAndContractTests.Seeded_catalog_supports_a_credit_sale_settled…`.

### CU-03 · Cliente consulta su pedido sin cuenta
- **Actor:** Cliente. **Flujo:** en el login abre «Consulta tu pedido», escribe celular y folio (o número) → ve estatus, partidas, total y saldo.
- **Alternativas:** datos que no coinciden → mensaje genérico; más de 20 intentos/min → 429.
- **Prueba:** `SalesModuleTests` (portal) y `login-page.spec.ts`.

### CU-04 · Empleado reporta una falla a IT
- **Actor:** cualquier usuario autenticado. **Flujo:** «Soporte» en la barra superior → título, descripción, prioridad, categoría y sucursal opcional → enviar → aparece en «Mis tickets» y en el tablero de IT.
- **Alternativas:** título < 5 o descripción < 10 caracteres → validación local y 400 en la API.
- **Prueba:** `support-page.spec.ts`, `TicketServiceTests`.

### CU-05 · El sistema reporta solo un error inesperado
- **Actor:** sistema. **Flujo:** un endpoint lanza una excepción no controlada → 500 con folio → se abre o agrupa un ticket `System` con correlationId, traceId, ruta y traza → el usuario ve «IT ya recibió el ticket TK-…».
- **Alternativas:** errores de negocio (4xx) no generan ticket; si no se puede guardar el ticket, la respuesta 500 sale igual.
- **Prueba:** `SystemIncidentTests` (6 casos), `app-error.spec.ts`.

### CU-06 · IT atiende un ticket
- **Actor:** IT (Administración consulta el tablero en solo lectura). **Flujo:** en `/it` arrastra el ticket entre columnas o usa el selector; asigna responsable; al resolver o cerrar captura la nota. Busca por folio de ticket, título o correlationId.
- **Alternativas:** transición no permitida (422), asignar a alguien fuera de IT (422), ticket resuelto no se reasigna (422).
- **Prueba:** `TicketServiceTests`, `it-board.spec.ts`, `it-page.spec.ts`.

### CU-07 · Consultar y operar el catálogo de inventario
- **Actor:** IT (alta, edición, ajustes y cargas masivas); Inventario, Compras, Almacén, Administración y Dirección (consulta); Ventas (consulta sin costos). **Flujo:** pestaña Catálogo → 50 materiales por página (25/50/100/200, saltos rápidos) → clic o Enter en una fila → la ficha se despliega en su lugar (acordeón) → editar, registrar existencia o dar de baja/reincorporar.
- **Resultado:** la página no salta; la fila pulsada permanece en la misma posición de pantalla.
- **Prueba:** `inventory-page.spec.ts`, `pager.spec.ts`.

### CU-08 · Supervisar el estado logístico
- **Actor:** Logística, Supervisión, Ventas, Inventario, Almacén. **Flujo:** `/logistics` → activa uno o varios chips (p. ej. «En ruta» + «Incidencias») → escribe para acotar → abre el pedido.
- **Resultado:** conteos por chip; retrasados marcados también como incidencia; actualización automática.
- **Prueba:** `LogisticsBoardTests` (3 casos), `logistics-board-page.spec.ts`.

### CU-09 · Planear rutas del día
- **Actor:** Logística, Supervisor, IT (Administración y Dirección consultan). **Flujo:** `/routes` → fecha y almacenes → generar → revisar en el mapa (rutas por color con flechas de sentido) → cargas creadas.
- **Alternativas:** sin pedidos pendientes (mensaje), datos cambiados durante el cálculo (409, no se guarda nada).
- **Prueba:** `RouteOptimizerTests`, `LoadLifecycleTests`.

### CU-10 · Seguir la flota en vivo
- **Actor:** Logística / Supervisión. **Flujo:** `/tracking` → filtros por texto, sector, unidad, prioridad y GPS → selección de pedido o unidad → el mapa enfoca sin acercarse de más.
- **Prueba:** `map-motion.spec.ts`, `fleet-cluster.spec.ts` (interpolación, rumbo, agrupación).

### CU-11 · Comprar y recibir material
- **Actor:** Compras e Inventario (solicitud, proveedor, conversión, aprobación); Almacén **solo recepción**, sin costos. **Flujo:** solicitud (Draft) → vincular proveedor → convertir a orden → aprobar → recibir total o parcial.
- **Alternativas:** aprobar sin proveedor (422), recibir sin aprobar (409), cancelar con mercancía recibida (422).
- **Prueba:** `InventoryPurchasingTests`.

### CU-12 · Analizar ventas
- **Actor:** Ventas e IT; Administración y Dirección en consulta. **Flujo:** `/sales-dashboard` → rango y sucursal → top de materiales por monto o volumen (con vista de tabla), mapa de calor día × hora (hora de Mérida), comparativo por sucursal y sugerencias de traspaso.
- **Limitación:** solo cuenta ventas registradas con partidas (posteriores a la migración `AddMultiLineSalesAndPayments`).
- **Prueba:** `SalesModuleTests` (analítica), `sales-dashboard-page.spec.ts`.

---

## 8. Gobernanza de roles

Resumen; el detalle está en `MatrizDeRoles.md`.

```mermaid
flowchart TB
    IT["IT · control total"] --> ALL["Todos los módulos<br/>lectura y escritura"]
    ADM["Administrador · solo lectura"] --> RO["Todos los módulos<br/>consulta y PDF"]
    DIR["Dirección · solo lectura"] --> ROD["Módulos operativos y comerciales<br/>consulta y PDF · sin IT ni Usuarios"]
    OPS["Roles operativos"] --> OWN["Su módulo y sucursal"]
    OWN --> WH["Almacén: surtido/carga y recepción, sin importes ni costos"]
    OWN --> SA["Ventas: precios e inventario en lectura, sin costos"]
    OWN --> DR["Chofer: solo su carga activa, sin importes"]
```

| Caso | Actor | Resultado esperado |
|---|---|---|
| CU-24 | Dirección | Consulta y PDF; sin IT ni Usuarios; mutación → 403 |
| CU-25 | Administrador | Consulta Usuarios e IT; sin acciones |
| CU-26 | IT | Administra cuentas y roles |
| CU-27 | Almacén | Avanza surtido y carga; no saca de ruta ni asigna cargas |
| CU-28 | Almacén | Recibe compras sin ver costos |
| CU-29 | Ventas | Consulta tabuladores e inventario sin costos |
| CU-30 | Chofer | Solo las órdenes de su carga activa |

---

## 9. Contabilidad, facturación CFDI 4.0 y cuentas por cobrar

Manual técnico completo (arquitectura, tablas, reglas SAT, pólizas, API y variables): [Contabilidad.md](Contabilidad.md).

```mermaid
flowchart LR
  V[Venta] -->|stock local| R[Reserva]
  V -->|sin stock local| T[Traspaso]
  V -->|sin stock en ningún almacén| X[Bloqueo 409]
  R & T --> P{Forma de pago}
  P -->|Contado| PUE[Cobro + corte de caja + póliza] --> F1[CFDI PUE timbrado]
  P -->|Crédito| E[Evaluación buró + capacidad] -->|aprobado / limitado| PPD[Anticipo + CFDI PPD] --> CXC[CxC a 30 días] --> REP[Abonos con REP]
  E -->|rechazado / excede| X2[422]
  F1 & PPD & REP --> M[Monitor fiscal · reporte contable y fiscal]
```

| Caso | Actor | Resultado esperado | Prueba |
|---|---|---|---|
| CU-31 · Venta de contado con tarjeta, SPEI o monedero | Ventas | CFDI PUE timbrado con la forma de pago SAT y cobro en el corte de caja de la sucursal | `AccountingModuleTests.Cash_sale_is_stamped_as_pue…`, E2E B1–B3 |
| CU-32 · Venta a crédito con evaluación de buró | Ventas | Aprobado, limitado ($90k vs $100k) o rechazado por score; PPD + CxC a 30 días + ticket parcial | `Credit_sale_beyond_payment_capacity…`, `Low_bureau_score…`, E2E C2–C4 |
| CU-33 · Abono a cuenta por cobrar | Contabilidad / Ventas | Parcialidad con saldo anterior e insoluto y REP 2.0 timbrado | `Receivable_payments_issue_prorated…`, E2E C5 |
| CU-34 · Reintento de timbrado con corrección fiscal | Contabilidad | Factura en Error → corrección de RFC/régimen/uso/CP → timbrada | `Pac_outage_leaves_the_invoice_in_error…`, `accounting-page.spec` |
| CU-35 · Corte de caja diario | Contabilidad | Totales por método y sucursal, arqueo y diferencia; cobros posteriores abren otro corte | `Closing_a_cash_cut…`, E2E D2 |
| CU-36 · Reporte contable y fiscal | Contabilidad / Dirección | 6 secciones; descarga PDF y Excel | `Fiscal_report_contains_every_section…`, E2E D4 |

## 10. Área comercial: cotizaciones, clientes y crédito autorizado (17/11/2026)

Detalle completo en [Comercial.md](Comercial.md).

```mermaid
sequenceDiagram
  autonumber
  actor V as Ventas
  participant Q as QuoteService
  participant S as SalesOrderService
  participant F as SalesAccountingService / CFDI
  actor D as Dirección
  participant C as CustomerCreditService
  V->>Q: POST /sales/quotes (cliente + partidas)
  Q-->>V: COT-000001 · Draft (precios de lista / frecuente)
  V->>Q: POST /sales/quotes/{id}/convert (entrega + pago)
  Q->>Q: Draft → Converted (RowVersion)
  Q->>S: CreateAsync con precios congelados
  S->>F: CFDI PUE / PPD
  F-->>V: Venta + factura timbrada
  V->>C: POST /customer-directory/{id}/credit-line (monto editado)
  C-->>V: Pendiente de validación
  D->>C: POST /credit-lines/{id}/approve
  C-->>D: Aprobada · se aplica al cliente
```

### CU-37 · Cotizar y convertir en venta facturada
Ventas elige el cliente del catálogo (verde = frecuente), arma las partidas con existencias del almacén, guarda la
cotización y, cuando el cliente acepta, la convierte: la venta respeta partidas y precios y timbra el CFDI.

### CU-38 · Autorizar una línea de crédito editada a mano
Ventas o Contabilidad consultan el buró, ven el tacómetro y la línea sugerida; si la modifican, la solicitud queda
pendiente y solo Administración o Dirección la autorizan o rechazan con motivo.

### CU-39 · Depurar el catálogo e inventariar insumos
Inventario edita el catálogo, ejecuta una baja masiva con vista previa y confirmación, audita existencias con su
trazabilidad y registra entradas y salidas de insumos de oficina por área.

## 11. Sucursales, devoluciones y conciliación (18/11/2026)

```mermaid
sequenceDiagram
  autonumber
  actor V as Ventas / Contabilidad
  participant R as SalesReturnService
  participant DB as SQL Server (transacción)
  participant P as PAC
  V->>R: POST /sales/orders/{id}/returns (partidas, motivo, reembolso)
  R->>DB: DEVOLUCIONESVENTA + reembolso (pago negativo en el corte) + CxC + inventario + póliza de egreso
  R->>DB: CFDI E (pendiente) relacionado al UUID original
  DB-->>R: commit
  R->>P: timbra la nota de crédito (clave de idempotencia)
  P-->>V: nota de crédito timbrada
```

### CU-40 · Configurar una sucursal nueva
Dirección da de alta la sucursal desde `/branches` con su dirección (Google Maps), serie fiscal y almacén principal; IT
asigna los usuarios y desde ese momento la sucursal vende, cobra, inventaría y rutea aislada de las demás.

### CU-41 · Devolver mercancía de una venta cobrada
Ventas o Contabilidad buscan la venta, eligen cantidades y forma de reembolso; el sistema emite la nota de crédito
relacionada, descuenta el reembolso del corte, regresa el material y genera la póliza.

### CU-42 · Conciliar y cerrar el mes
Contabilidad importa el estado de cuenta, revisa lo conciliado automáticamente, concilia los lotes de terminal, excluye
movimientos ajenos con motivo y cierra el periodo.

### CU-43 · Recuperar la contraseña
El usuario pide el enlace con su usuario o correo; llega por SMTP (o a la carpeta de recogida en desarrollo), vence en 30
minutos y sirve una sola vez. Sin correo registrado, IT recibe un ticket para verificar su identidad.

## 12. Mapas, ruteo por zona, correo y datos muestra (19/11/2026)

El detalle técnico está en [Logistica.md](Logistica.md) y [DatosMuestra.md](DatosMuestra.md). La configuración del
correo está en el [README](../../README.md).

```mermaid
flowchart LR
  subgraph Navegador
    P[Planificación de rutas<br/>pendientes por zona + pines S/1..n/R]
    O[Órdenes · RouteMap]
    B[Sucursales · LocationPicker<br/>pin arrastrable]
    T[IT → Diagnóstico<br/>correo + datos muestra]
  end
  subgraph API
    RP[RoutePlanningService<br/>GeoSanity · zona · óptimo exacto]
    GM[GoogleMapsService<br/>optimizeWaypointOrder · PickEfficient]
    BS[BranchService<br/>coordenadas válidas]
    SM[SmtpSettings + SmtpPasswordResetSender]
    DS[DemoScenarioSeeder]
  end
  P --> RP --> GM
  O --> RP
  B --> BS
  T --> SM
  T --> DS
  GM --> G[(Google Routes / Geocoding)]
  SM --> M[(SMTP 587 STARTTLS)]
```

### CU-44 · Rutear la Zona Norte sin rodeos
Logística elige la fecha y la zona Norte, marca los pedidos y planea. El resultado es una carga que sale del almacén,
visita solo esa zona en el orden más corto y regresa. Las coordenadas inválidas se corrigen con Google y se guardan.

### CU-45 · Ubicar una sucursal sin conocer su dirección exacta
Dirección o IT hacen clic en el mapa o arrastran el pin al terreno. La geocodificación inversa propone la dirección, y la
API guarda la latitud y longitud exactas para la salida y el regreso de las unidades.

### CU-46 · Activar el correo real y comprobarlo
IT coloca el host, el usuario y la contraseña de aplicación en el `.env`, en user-secrets o en variables de entorno, y
reinicia. Después revisa el diagnóstico y envía un correo de prueba; si algo falla, el sistema indica la causa (contraseña
de aplicación, puerto o remitente).
