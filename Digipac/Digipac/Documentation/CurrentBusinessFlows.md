# Digipac · Flujos de negocio en operación

> Documento generado a partir del código fuente actual (backend .NET 10 / frontend Angular 21).
> Describe lo que **el sistema hace hoy**, con sus decisiones Sí/No, para servir como guía técnica y
> operativa. Cada flujo indica las clases donde vive la regla para poder verificarla.
>
> Fecha de análisis: 2026-11-07. Códigos HTTP: 400 = solicitud inválida, 404 = no existe,
> 409 = conflicto/estado, 422 = regla de negocio (`BusinessRuleException`).

## Índice

1. [Roles y acceso](#1-roles-y-acceso)
2. [Gestión de almacenes y sucursales](#2-gestión-de-almacenes-y-sucursales)
3. [Resolución de precios en cascada](#3-resolución-de-precios-en-cascada)
4. [Asignación de inventario: reserva, traspaso o compra](#4-asignación-de-inventario-reserva-traspaso-o-compra)
5. [Ciclo del pedido por departamento](#5-ciclo-del-pedido-por-departamento)
6. [Optimización de ruteo y cargas](#6-optimización-de-ruteo-y-cargas)
7. [Seguimiento en ruta y telemetría GPS](#7-seguimiento-en-ruta-y-telemetría-gps)
8. [Observaciones y brechas detectadas](#8-observaciones-y-brechas-detectadas)

---

## 1. Roles y acceso

| Módulo | Roles con acceso | Dónde se aplica |
|---|---|---|
| Listas de precios — consulta y cotización | IT, Administrator, Direction, **Sales** (solo lectura) | `PriceListsController` (política `PriceListRead`) y ruta `/price-lists` |
| Listas de precios — alta, edición e importación | **IT** (exclusivo) | Política `PriceListWrite` |
| Almacenes — catálogo básico | Cualquier usuario autenticado | `WarehousesController.GetAll` |
| Almacenes — listado administrativo y ficha | IT, Administrator, Direction, Inventory, Logistics | `WarehousesController` (`Viewers`) |
| Almacenes — alta y edición | IT, Inventory, Logistics | `WarehousesController` (`Editors`) |
| Ventas (crear pedido con surtido) | IT, Sales (Administrator y Direction consultan) | `SalesController` |
| Ruteo automático y cargas | IT, Logistics, Supervisor (Warehouse consulta cargas; Administrator y Direction, solo lectura) | `RouteController`, `LoadsController` |
| Seguimiento | Planeadores + Driver (el chofer solo ve sus cargas) | `TrackingController` |

**IT, Administrator y Direction** tienen vista global del flujo (`WorkflowDefinitions.SupervisoryRoles`), pero
**solo IT** puede actuar en cualquier etapa (`ActOnAnyStageRoles`); Administración y Dirección son de solo lectura
(`ReadOnlyRoleFilter`). Matriz completa: [MatrizDeRoles.md](MatrizDeRoles.md).

---

## 2. Gestión de almacenes y sucursales

Fuente: `Controllers/WarehousesController.cs`.

Un almacén (`Type = Warehouse`) o sucursal (`Type = Branch`) es a la vez punto de existencias, punto de
salida de rutas y **destino obligatorio de retorno** de las unidades.

```mermaid
flowchart TD
    A[Alta o edición de almacén] --> B{¿La clave ya existe en otro registro?}
    B -- Sí --> B1[409 warehouse.duplicate_code]
    B -- No --> C{¿Se está desactivando un almacén activo?}
    C -- No --> G[Guardar cambios]
    C -- Sí --> D{¿Hay cargas no retornadas ni canceladas<br/>con retorno a este almacén?}
    D -- Sí --> D1[422 warehouse.has_pending_returns<br/>No se puede desactivar]
    D -- No --> G
    G --> H[Listado admin muestra activo/inactivo,<br/>materiales con existencia y retornos pendientes]
```

Reglas clave:

- Solo los almacenes **activos** se aceptan como almacén de venta, origen o destino de traspaso, destino
  de compra, salida o retorno de una ruta. Cada uno de esos flujos lo valida por separado.
- El listado administrativo (`GET /api/warehouses/admin`) filtra por texto y por activo/inactivo; la ficha
  (`GET /api/warehouses/{id}`) agrega materiales con existencia y retornos pendientes.

---

## 3. Resolución de precios en cascada

Fuente: `Services/PriceListService.cs` (`QuoteAsync`, `SelectBest`, `Specificity`). Pruebas:
`Digipac.Tests/PriceResolutionTests.cs`. Pantalla: `/price-lists` (incluye un simulador).

**Orden de precedencia:** precio de cliente, luego de sucursal, luego de temporada, luego la lista general
y por último el precio sugerido del material. La especificidad pesa por puntos: cliente 4, sucursal 2,
temporada 1. Dentro de la misma especificidad se desempata por `Priority` (0–1000), después por la lista
editada más recientemente y por último por la de mayor Id.

```mermaid
flowchart TD
    Q[Cotizar material · cantidad · sucursal · cliente · fecha] --> V{¿Cantidad > 0?}
    V -- No --> V1[400 price_list.invalid_quantity]
    V -- Sí --> M{¿Existe el material?}
    M -- No --> M1[404 material.not_found]
    M -- Sí --> F[Filtrar listas candidatas]
    F --> F1{¿Lista activa?}
    F1 -- No --> X[Descartar]
    F1 -- Sí --> F2{¿La fecha cae dentro de ValidFrom–ValidTo?<br/>sin fechas = permanente}
    F2 -- No --> X
    F2 -- Sí --> F3{¿Sucursal de la lista vacía o igual a la pedida?}
    F3 -- No --> X
    F3 -- Sí --> F4{¿Cliente de la lista vacío o igual al pedido?}
    F4 -- No --> X
    F4 -- Sí --> R[Ordenar por especificidad → prioridad → más reciente]
    R --> T{¿La lista tiene una escala del material<br/>con MinQuantity ≤ cantidad?}
    T -- Sí --> P[Usar la escala de MinQuantity más alta alcanzada<br/>Fuente: PriceList]
    T -- No --> N{¿Quedan listas por revisar?}
    N -- Sí --> T
    N -- No --> S[Usar Material.SuggestedPrice<br/>Fuente: MaterialSuggestedPrice]
    P --> O[Responder precio unitario, subtotal,<br/>% vs. sugerido y explicación]
    S --> O
```

Puntos operativos:

- **Escalas por volumen:** una misma lista puede tener varias partidas del mismo material con distinto
  `MinQuantity` (por ejemplo 1, 100 y 500). Se aplica la escala más alta que la cantidad alcanza.
- **Caída a la siguiente lista:** si la lista más específica no contiene el material, o la cantidad no
  llega a su mínimo, se prueba la siguiente lista. No se cae directamente al precio sugerido.
- **Temporadas** (por ejemplo "El Buen Fin"): las fechas son inclusivas y el día se calcula en la zona
  de negocio (`IBusinessClock`, America/Merida).
- **Validaciones al guardar** (`ApplyAsync`): la clave debe ser única, una temporada necesita fecha de
  inicio y de fin, y la prioridad va de 0 a 1000. La edición usa concurrencia optimista (`rowVersion`).

---

## 4. Asignación de inventario: reserva, traspaso o compra

Fuentes: `Controllers/SalesController.cs`, `Services/SalesReservationService.cs`,
`Services/WarehouseTransferService.cs`, `Services/PurchaseOrderService.cs`,
`Services/InventoryPostingService.cs`, `Workflow/OrderTransitionService.cs`,
`Workflow/PartialDeliveryService.cs`.

### 4.1 Consulta de disponibilidad (`POST /api/sales/availability`)

- **Local:** existencia libre en el almacén de venta, es decir `QuantityOnHand − QuantityReserved`.
- **Traspaso:** suma de la existencia libre en los demás almacenes.
- **Recomendación:** si alcanza lo local, *reservar*; si no, pero alcanza en otros almacenes,
  *traspaso*; si tampoco y el material es comprable, *compra*; si nada aplica, *sin disponibilidad*.

### 4.2 Alta del pedido con forma de surtido (`POST /api/sales/orders`)

```mermaid
flowchart TD
    A[Venta: material, cantidad, almacén, forma de surtido] --> B{¿Forma = Reserve, Transfer o Purchase?}
    B -- No --> B1[400 sales.invalid_action]
    B -- Sí --> C{¿Material activo y almacén de venta activo?}
    C -- No --> C1[404 / 400]
    C -- Sí --> D{Forma de surtido}

    D -- Reserve --> R1{¿Existencia libre local ≥ cantidad?}
    R1 -- No --> R2[409 sales.insufficient_stock]
    R1 -- Sí --> R3[Crear pedido · Reservar en el almacén local<br/>kardex SaleReservation]

    D -- Transfer --> T1[Buscar el otro almacén con MÁS existencia libre]
    T1 --> T2{¿Ese almacén tiene ≥ cantidad?}
    T2 -- No --> T3[409 sales.insufficient_transfer_stock]
    T2 -- Sí --> T4{¿Almacén destino activo?}
    T4 -- No --> T5[400 warehouse.invalid]
    T4 -- Sí --> T6[Crear pedido · Reservar en ORIGEN<br/>Crear traspaso TR-xxxxxx en estado Requested]

    D -- Purchase --> P1{¿Material comprable y proveedor indicado?}
    P1 -- No --> P2[400 sales.purchase_requires_supplier]
    P1 -- Sí --> P3{¿Proveedor activo?}
    P3 -- No --> P4[400 supplier.invalid]
    P3 -- Sí --> P5[Crear pedido · Crear orden de compra REQ-xxxxxx<br/>PendingApproval, ligada al pedido]

    R3 --> Z[Pedido en estatus Created · historial · avisos a Ventas]
    T6 --> Z
    P5 --> Z
```

Todo ocurre en **una sola transacción**: si cualquier paso falla, no se crea el pedido ni la reserva.

### 4.3 Traspaso entre almacenes (Requested → Approved → Received)

```mermaid
flowchart TD
    A[Recibir traspaso] --> B{¿Estado Approved o InTransit?}
    B -- No --> B1[409 · no se puede recibir]
    B -- Sí --> C{¿Origen y destino activos?}
    C -- No --> C1[422 transfer.warehouse_inactive]
    C -- Sí --> D[Por cada línea]
    D --> E{¿El material controla inventario?}
    E -- No --> D
    E -- Sí --> F{¿El origen tiene registro de existencia?}
    F -- No --> F1[422 transfer.source_without_stock]
    F -- Sí --> G{¿El traspaso nació de una venta?}
    G -- Sí --> H[Liberar en ORIGEN lo reservado del pedido<br/>hasta la cantidad de la línea]
    G -- No --> I
    H --> I[TransferOut en origen al costo promedio del origen]
    I --> J[TransferIn en destino · crea existencia si no existía]
    J --> K{¿Se liberó reserva en el origen?}
    K -- Sí --> L[Reservar lo mismo en DESTINO para el pedido]
    K -- No --> D
    L --> D
    D -->|fin| M[Estado Received · una transacción con bloqueo UPDLOCK]
```

### 4.4 Compra a proveedor (PendingApproval → Approved → PartiallyReceived/Received)

```mermaid
flowchart TD
    A[Aprobar compra] --> A1{¿Proveedor activo?}
    A1 -- No --> A2[422 purchase.supplier_inactive]
    A1 -- Sí --> A3[Approved]
    A3 --> B[Recibir cantidades por línea]
    B --> C{¿Líneas válidas, sin repetir y sin exceder lo pendiente?}
    C -- No --> C1[400 / 422]
    C -- Sí --> D{¿Almacén destino activo?}
    D -- No --> D1[422 purchase.destination_inactive]
    D -- Sí --> E[PurchaseReceipt · costo promedio ponderado]
    E --> F{¿La compra está ligada a un pedido que NO está<br/>Cancelado, Entregado ni Finalizado?}
    F -- Sí --> G[Reservar lo recibido para ese pedido]
    F -- No --> H[Queda como existencia libre]
    G --> I{¿Todas las líneas completas?}
    H --> I
    I -- Sí --> J[Received]
    I -- No --> K[PartiallyReceived]
```

### 4.5 Salida o liberación de la reserva según el ciclo del pedido

| Evento del pedido | Efecto en inventario | Dónde |
|---|---|---|
| Cancelado | Se libera todo lo que siga reservado (`ReservationRelease`) | `OrderTransitionService` → `ReleaseForOrderAsync` |
| Entregado o Finalizado | Salida física de todo lo pendiente (`SaleDispatch`) | `OrderTransitionService` → `DispatchForOrderAsync(1)` |
| Entrega parcial | Salida proporcional al peso entregado | `PartialDeliveryService` → `DispatchForOrderAsync(fracción)` |

Lo **pendiente** de un pedido es lo reservado, menos lo liberado, menos lo despachado. Las operaciones
son idempotentes porque solo actúan sobre lo que siga pendiente.

---

## 5. Ciclo del pedido por departamento

Fuente: `Workflow/WorkflowDefinitions.cs` (catálogo único de etapas, responsables y acciones).

```mermaid
flowchart LR
    C[Created<br/>Ventas] -->|Validar| PIV[Pendiente inventario<br/>Inventario]
    PIV -->|Existencia OK| PLV[Pendiente logística<br/>Logística]
    PIV -.->|Devolver| C
    PLV -->|Liberar| PR[Pendiente de ruteo<br/>Logística]
    PLV -.->|Devolver| PIV
    PR -->|Ruteo automático/manual| RT[Ruteado]
    RT --> RL[Listo para cargar] --> LD[Cargado<br/>Supervisión]
    LD -->|Autorizar salida| SV[Validado supervisión<br/>Chofer]
    LD -.->|Rechazar| RL
    SV -->|Iniciar ruta| IT[En ruta<br/>Chofer]
    IT -->|Entrega completa + foto| CV[Validado cliente] --> DL[Entregado<br/>Supervisión] --> FN[Finalizado]
    IT -->|Parcial| PD[Entrega parcial<br/>Logística] -->|Remanente| PR
    IT -->|No entregado| RET[Devuelto] -->|Reprogramar| PR
    C -.->|Cancelar| X[Cancelado]
```

Reglas transversales:

- Cada transición deja historial (`OrderStatusHistory`) con usuario y motivo. Devolver, cancelar o
  registrar una entrega parcial exigen motivo.
- Una entrega completa exige al menos una fotografía de evidencia.
- Las notificaciones de la tarea anterior se cierran y se generan las de la etapa nueva.

---

## 6. Optimización de ruteo y cargas

Fuentes: `Services/RoutePlanningService.cs`, `Services/RouteOptimizer.cs`,
`Services/GoogleMapsService.cs`, `Workflow/LoadLifecycleService.cs`. Pruebas:
`Digipac.Tests/RouteOptimizerTests.cs`.

### 6.1 Armado de cargas (planeación automática)

```mermaid
flowchart TD
    A[Planear fecha · almacén de retorno obligatorio · salida opcional] --> B{¿Retorno y salida existen y están activos?}
    B -- No --> B1[400]
    B -- Sí --> C[Pedidos PendingRouting con fecha programada ≤ día de ruta]
    C --> D{¿Hay pedidos?}
    D -- No --> D1[Mensaje: no hay pedidos pendientes]
    D -- Sí --> E[Excluir pedidos que ya están en una carga activa<br/>y pedidos sin peso pendiente]
    E --> F[Ordenar: prioritarios → nivel de prioridad → fecha → sector → antigüedad]
    F --> G[Unidades activas, disponibles y sin carga · de mayor a menor capacidad]
    G --> H{¿Hay unidades?}
    H -- No --> H1[Mensaje: no hay vehículos disponibles]
    H -- Sí --> I[Por cada unidad]
    I --> J{¿Algún pedido cabe en su capacidad?}
    J -- No --> I
    J -- Sí --> K[Semilla = pedido más urgente que cabe; define el sector]
    K --> L[Llenar la unidad por nivel de urgencia y, dentro del nivel,<br/>primero el mismo sector · máx. 24 paradas · sin exceder capacidad]
    L --> M[Ordenar paradas · ver 6.2]
    M --> N[Trazar la ruta en ESE orden con Google Routes]
    N --> I
    I -->|sin unidades o pedidos| O[Transacción corta: revalidar RowVersion de pedidos y unidades]
    O --> P{¿Algo cambió desde la lectura?}
    P -- Sí --> P1[409 · no se guarda nada · volver a planear]
    P -- No --> Q[Crear cargas Planned · bloquear unidades ·<br/>pedidos → Routed · historial y avisos]
```

Las llamadas a Google se hacen **fuera de la transacción**, para no retener bloqueos en SQL Server.

### 6.2 Orden de paradas dentro de una carga

```mermaid
flowchart TD
    A[Paradas de la carga] --> B{¿Una sola parada?}
    B -- Sí --> B1[Método single-stop]
    B -- No --> C{¿GoogleMaps:ApiKey configurada en el servidor?}
    C -- Sí --> D[computeRouteMatrix con coordenadas<br/>o dirección de cada punto: tiempos reales de manejo]
    D --> E{¿Google respondió?}
    E -- Sí --> OPT[RouteOptimizer · método google-route-matrix]
    E -- No --> F
    C -- No --> F{¿Salida, paradas y retorno tienen coordenadas?}
    F -- Sí --> G[Matriz de distancias en línea recta · método haversine] --> OPT
    F -- No --> H[Conservar el orden prioridad + sector · método priority-sector]
    OPT --> I[1. Agrupar en niveles: prioritario → nivel 1…9<br/>2. Dentro de cada nivel: vecino más cercano, mismo sector ×0.9<br/>3. Mejora 2-opt dentro del nivel · tramos sin ruta se evitan]
```

Garantías del optimizador: **un pedido más urgente nunca se visita después de uno menos urgente**,
aunque esté más lejos. El método aplicado y una nota explicativa se guardan en la respuesta y se
muestran en la pantalla de rutas.

### 6.3 Ciclo de la carga y la unidad

`Planned → ReadyToLoad → Loaded → InTransit` (al despachar el primer pedido), luego `Finished` cuando
todos los pedidos concluyen, y `Returned` al registrar la llegada al almacén de retorno. **La unidad
permanece bloqueada hasta el retorno**, aunque las entregas ya hayan concluido.

### 6.4 Presentación en mapas

Cada carga recibe un **color único y estable** (`shared/route-palette.ts`, derivado del Id de la carga).
El trazo, los pines numerados de sus paradas y la flecha del camión comparten ese color en la pantalla
de rutas, en el seguimiento y en el mapa embebido del pedido.

---

## 7. Seguimiento en ruta y telemetría GPS

Fuentes: `Controllers/TrackingController.cs`, `Services/TelemetryService.cs`,
`Controllers/TelemetryController.cs`. Frontend: `features/tracking`, `shared/route-map`.

```mermaid
flowchart TD
    A[GET /api/tracking] --> B{¿Rol Driver sin rol supervisor?}
    B -- Sí --> C[Solo pedidos de cargas activas asignadas a él o sin chofer]
    B -- No --> D[Todos los pedidos]
    C --> E[Filtrar estatus EN RUTA: InTransit y ClientValidated]
    D --> E
    E --> F[Cargas en estado InTransit que contienen esos pedidos + sus unidades]
    F --> G[Pantalla: un único mapa de telemetría]
    I[POST /api/telemetry/positions] --> J{¿Origen de la lectura?}
    J -- Equipo GPS --> J1{¿X-Telemetry-Key válida y deviceId<br/>asignado a una unidad?}
    J -- App del chofer --> J2{¿La unidad pertenece a su carga activa?}
    J1 -- No --> R[Lectura rechazada con motivo]
    J2 -- No --> R
    J1 -- Sí --> T{¿Hora de la lectura dentro del rango aceptado?}
    J2 -- Sí --> T
    T -- No --> R
    T -- Sí --> K[Guardar posición · evento SignalR vehiclePosition]
    K --> G
    G --> L{¿Lectura con más de Telemetry:StaleAfterMinutes?}
    L -- Sí --> L1[Unidad en gris: sin señal reciente]
    L -- No --> L2[Unidad en el color de su ruta: en vivo]
```

- Los pedidos **entregados, parciales, devueltos o finalizados no aparecen** en seguimiento.
- El trazo usa la polilínea calculada por Google en el servidor, pedida con `polylineQuality = HIGH_QUALITY`
  (geometría completa por calles). Si no existe, el navegador traza la ruta con DirectionsService en el
  orden planeado (`shared/road-route.ts`). Solo el tramo que Google no puede unir por calles se dibuja
  **punteado** y con aviso; nunca se presenta como ruta real. Actualizado 10/11/2026; ver
  [FlujosCorporativos.md §4](FlujosCorporativos.md#4-tracking-rutas-y-seguimiento).
- Al seleccionar un pedido o una unidad, esa ruta se resalta y las demás se atenúan en el mismo mapa.

---

## 8. Observaciones y brechas detectadas

| # | Hallazgo | Impacto | Sugerencia |
|---|---|---|---|
| 1 | El alta de pedidos de Ventas (`SalesController.Create`) **no consulta las listas de precios**; el pedido no guarda precio unitario. La cascada de precios hoy solo opera vía `GET /api/price-lists/quote`, consultable por IT, Administración, Dirección y Ventas (solo lectura). | El precio aplicado no queda congelado en el pedido. | Calcular y guardar en el pedido el `PriceQuote` vigente al crearlo (precio, lista y fecha), (Ventas ya puede consultar las listas en solo lectura). |
| 2 | Con la forma *Transfer* se elige automáticamente el almacén con **más** existencia libre, sin considerar distancia ni costo. | Puede traspasarse desde una sucursal lejana. | Permitir elegir el origen o ponderar por distancia. |
| 3 | La forma *Purchase* usa `Material.UnitCost` como costo de la orden; no hay costo por proveedor. | El costo real puede diferir. | Catálogo de precios de proveedor. |
| 4 | La validación de existencia en la etapa de Inventario es manual: la etapa no vuelve a comprobar la reserva. | Un pedido podría avanzar sin reserva si se creó fuera de Ventas (por ejemplo, desde la integración MasAdmin). | Advertir en la etapa si `GetPendingAsync` regresa vacío. |
| 5 | Las paradas sin coordenadas se geocodifican solo en el navegador (en memoria). | El método haversine no aplica a esas cargas cuando Google no está configurado. | Persistir las coordenadas geocodificadas al validar en Logística. |
| 6 | El tope de 24 paradas por ruta lo impone la Route Matrix de Google. | Las unidades grandes pueden quedar subutilizadas. | Dividir en sub-rutas si se requiere más. |
