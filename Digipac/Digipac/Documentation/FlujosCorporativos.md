# Digipac · Diagramas de flujo corporativos

> **Versión de la aplicación: 1.0.1 Beta** (pre-producción, 19/11/2026; cambios en [NotasDeVersion.md](NotasDeVersion.md)) ·
> documento consolidado al **11/11/2026**, generado a
> partir del código vigente (backend .NET 10 / EF Core, frontend Angular 21) del **repositorio unificado**.
> Cubre los flujos funcionales implementados: **Autenticación, Ventas y Órdenes, Inventarios, Tracking y
> Almacenes** (incluidos los traspasos y el autocompletado georreferenciado), más los transversales de
> **trazabilidad**, **importación masiva** y **reportes ejecutivos en PDF**.
> La aplicación se llama oficialmente **Digipac** (antes LOGAPI-CON). Inventario de pruebas:
> [ValidacionYPruebas.md](ValidacionYPruebas.md): backend **383/383** y frontend **206/206** en la 1.0.1 Beta.
>
> **Novedades de la 1.0.1 Beta:**
> - **Tablero:** etiqueta `v1.0.1 Beta` junto a «DigiPac · CONSTRUPAC».
> - **Sucursales:** el pin autocompleta la dirección y llena el nuevo campo **Estado** (§5.2).
> - **Monitor fiscal SAT:** el detalle de cada CFDI se despliega dentro de su fila ([Contabilidad.md](Contabilidad.md) §9).
>
> **Entornos:**
> - Producción local: http://localhost:4200 (`LOGAPI_CON`).
> - Demostración/pruebas: http://localhost:4280 (`DIGIPAC_PRUEBA`), con el guion en [GuionDemo.md](GuionDemo.md).
> - Detalle en [Despliegue.md](Despliegue.md#entornos-y-puertos).
>
> El detalle fino de algunos flujos ya está en otros documentos; aquí se resume y se enlaza:
> [CurrentBusinessFlows.md](CurrentBusinessFlows.md) (precios, surtido, ruteo),
> [FlujoPorDepartamento.md](FlujoPorDepartamento.md) (bandejas y retorno de unidades),
> [ArquitecturaFlujosYCasosDeUso.md](ArquitecturaFlujosYCasosDeUso.md) (ventas multi-línea, IT, compras).
> Lo que falta por hacer está en [Pendientes.md](Pendientes.md). Quién puede hacer qué (gobernanza de 4 niveles,
> vigente desde el 12/11/2026): [MatrizDeRoles.md](MatrizDeRoles.md).
>
> Códigos de error (ProblemDetails con `message`, `errorCode`, `traceId`): 400 inválido · 401 sin sesión ·
> 403 sin permiso · 404 no existe · 409 conflicto/duplicado · 422 regla de negocio · 429 demasiados intentos.

## Índice

0. [Mapa general de módulos](#0-mapa-general-de-módulos) · [estructura del repositorio](#01-estructura-del-repositorio-unificado-v100)
1. [Autenticación y sesión](#1-autenticación-y-sesión)
2. [Ventas y órdenes (ciclo del pedido)](#2-ventas-y-órdenes-ciclo-del-pedido)
3. [Inventarios](#3-inventarios)
4. [Tracking (rutas y seguimiento)](#4-tracking-rutas-y-seguimiento)
5. [Almacenes y sucursales](#5-almacenes-y-sucursales)
6. [Trazabilidad de cambios](#6-trazabilidad-de-cambios)
7. [Casos de uso](#7-casos-de-uso)
8. [Reportes ejecutivos en PDF](#8-reportes-ejecutivos-en-pdf)
9. [Gobernanza de roles (4 niveles)](#9-gobernanza-de-roles-4-niveles)

---

## 0. Mapa general de módulos

El panel principal agrupa los módulos en cuatro secciones, en el orden del flujo de negocio. Las tarjetas
se numeran **01…N de forma consecutiva** entre las que el rol puede ver (`features/dashboard`).

```mermaid
flowchart LR
    subgraph COM["Comercial"]
        V[Ventas] --> O[Órdenes]
        O --> H[Historial de ventas]
        LP[Listas de precios]
        DV[Dashboard de ventas]
    end
    subgraph LOG["Operación logística"]
        VE[Vehículos] --> CA[Cargas] --> RU[Rutas] --> SE[Seguimiento]
        TL[Tablero logístico]
    end
    subgraph SUP["Inventario y abasto"]
        IN[Inventario]
        AL[Almacenes]
        CO[Compras]
    end
    subgraph ADM["Administración y soporte"]
        US[Usuarios y roles]
        ST[Soporte técnico] --> IT[IT y mesa de ayuda]
    end

    V -- reserva / traspaso / compra --> IN
    V -- forma Purchase --> CO
    CO -- recepción --> IN
    O -- PendingRouting --> RU
    AL -- origen y retorno --> RU
    SE -- entrega --> O
    O -- entregado: salida de inventario --> IN
```

### 0.1 Estructura del repositorio unificado (v1.0.0)

Desde la versión 1.0.0 backend, pruebas, frontend y documentación viven en **un solo repositorio git**
(rama `main`). El frontend dejó de tener su propio `.git`. Desde el renombrado oficial todo vive bajo la
carpeta `Digipac/` (namespace raíz `Digipac`). Los archivos con credenciales reales **no se versionan**:
cada equipo los crea a partir de su plantilla.

```mermaid
flowchart TB
    ROOT["Raíz del repositorio git (rama main)<br/>.gitignore: secretos, bin/obj, .vs, node_modules, dist, evidencias"]
    ROOT --> SLN["Digipac/Digipac.slnx"]
    SLN --> API["Digipac/Digipac · API .NET 10 (Digipac.csproj, namespace Digipac)<br/>Controllers → Services / Workflow → Data (EF Core) → SQL Server<br/>SignalR (Notifications) · Migrations · Database/*.sql"]
    SLN --> TST["Digipac/Digipac.Tests · xUnit (383 pruebas en la 1.0.1 Beta)"]
    ROOT --> WEB["Digipac/Digipac-Front · Angular 21 + Tailwind 4 (paquete digipac-front)<br/>core (servicios, interceptores, seguridad, títulos) · features/* · shared/*<br/>tipografía Roboto Flex obligatoria · pruebas Vitest (206 en 38 archivos)"]
    API --> DOC["Digipac/Digipac/Documentation · este documento y los demás .md"]

    subgraph CFG["Configuración por equipo (ignorada por git)"]
        direction LR
        E1["appsettings.Example.json → appsettings.json"]
        E2["appsettings.Development.Example.json → appsettings.Development.json"]
        E3["environment.example.ts → environment.ts / environment.prod.ts"]
    end
    API -.-> E1
    API -.-> E2
    WEB -.-> E3
    WEB -- "HTTPS /api + JWT · SignalR /hubs" --> API
```

La versión se declara en dos lugares y debe moverse junta: `<Version>` de `Digipac.csproj` (la API la
reporta como `ErrorLogService.ApiVersion`) y `appVersion` de los `environment*.ts` (se adjunta a cada error
del frontend); `package.json` la replica.

---

## 1. Autenticación y sesión

Fuentes: `Controllers/AuthController.cs`, `Services/AuthServices.cs`, `Program.cs` (JWT),
`Services/PasswordResetService.cs`. Frontend: `core/services/auth.ts`, `core/interceptors/*`,
`core/security/access.ts` (`roleGuard`).

### 1.1 Inicio de sesión y validación en cada petición

```mermaid
sequenceDiagram
    autonumber
    actor U as Usuario
    participant W as Angular
    participant A as API
    participant DB as SQL Server

    U->>W: Usuario y contraseña
    W->>A: POST /api/auth/login (límite: 10 intentos/min por IP → 429)
    A->>DB: Buscar usuario
    alt Inexistente, inactivo o contraseña incorrecta
        Note over A: Se calcula un hash ficticio: el tiempo de respuesta<br/>no revela si la cuenta existe
        A-->>W: 401 · mensaje genérico
    else Credenciales válidas
        opt El hash usa un formato anterior
            A->>DB: Re-hash de la contraseña
        end
        A-->>W: JWT 30 min (sub, unique_name, role, jti)
        W->>W: Sesión en sessionStorage · menú según rol (roleGuard)
    end

    loop Cada petición
        W->>A: Authorization: Bearer token
        A->>A: Firma, emisor, audiencia y vigencia
        A->>DB: Estado del usuario (caché 30 s)
        alt Cuenta desactivada o rol cambiado
            A-->>W: 401 → el interceptor cierra sesión y vuelve al login
        else Vigente
            A-->>W: Respuesta según el rol (403 si no tiene permiso)
        end
    end
```

### 1.2 Recuperación de contraseña

```mermaid
flowchart TD
    A[Olvidé mi contraseña: usuario o correo] --> B["POST /api/auth/password-reset/request<br/>(con límite de frecuencia)"]
    B --> C{¿Cuenta existe y activa?}
    C -- No --> Z[Misma respuesta genérica · no revela nada]
    C -- Sí --> D{¿SMTP configurado y la cuenta tiene correo?}
    D -- No --> T[Ticket a IT: verificar identidad en persona]
    D -- Sí --> E{¿Hubo una solicitud propia en los últimos 2 min?}
    E -- Sí --> Z
    E -- No --> F[Token aleatorio · se guarda solo su hash SHA-256<br/>vigencia Auth:PasswordReset:TokenMinutes]
    F --> G{¿Correo enviado?}
    G -- No --> T
    G -- Sí --> Z
    T --> IT[IT genera el enlace desde Usuarios y lo entrega]
    Z --> L[El usuario abre el enlace]
    IT --> L
    L --> V["POST .../validate · ¿token vigente, sin usar y cuenta activa?"]
    V -- No --> X[Enlace inválido o vencido]
    V -- Sí --> P["POST .../confirm · nueva contraseña"]
    P --> Q{12–128 caracteres, letras y números,<br/>sin el usuario y distinta de la actual}
    Q -- No --> P1[400 auth.reset_weak_password / reset_same_password]
    Q -- Sí --> R[Guardar hash · consumir este y cualquier otro token pendiente]
```

---

## 2. Ventas y órdenes (ciclo del pedido)

Fuentes: `Controllers/SalesController.cs` (`/api/sales`, política `SalesModule`), `Services/SalesOrderService.cs`,
`Services/PriceListService.cs` (cotización), `Workflow/WorkflowDefinitions.cs` (catálogo único de etapas),
`Workflow/OrderTransitionService.cs` (única puerta para cambiar `Status`). Pantallas: `/sales`, `/orders`
(bandeja por departamento), `/sales-history`, `/sales-dashboard`. Detalle: [FlujoPorDepartamento.md](FlujoPorDepartamento.md).

### 2.1 Registro de la venta (captura, precio, surtido y cobro)

```mermaid
flowchart TD
    A["Ventas elige almacén de venta ACTIVO, cliente activo<br/>(o datos de contacto, celular de 10 dígitos) y partidas"] --> B["POST /api/sales/availability<br/>por partida: disponible local · en otros almacenes · ¿comprable?"]
    B --> C{"Validaciones generales"}
    C -- "sin partidas / material repetido" --> E1["400 sales.lines_required / sales.duplicated_materials"]
    C -- "almacén o cliente inválido" --> E2["400 warehouse.invalid / customer.invalid"]
    C -- OK --> P["Precio unitario por partida: el capturado o, si no hay,<br/>la cotización de la lista de precios vigente<br/>(material · cantidad · almacén · cliente)"]
    P --> S{Forma de surtido por partida}
    S -- Reserve --> R["Reserva en el almacén de venta<br/>sin existencia → 400 sales.insufficient_stock"]
    S -- Transfer --> T["Reserva en el almacén con más existencia libre + traspaso TR-xxxxxx Requested<br/>sin origen suficiente → 400 sales.insufficient_transfer_stock"]
    S -- Purchase --> PU["Orden de compra REQ-xxxxxx PendingApproval<br/>sin proveedor → 400 sales.purchase_requires_supplier"]
    R --> PAY
    T --> PAY
    PU --> PAY
    PAY{"Forma de pago"}
    PAY -- "Cash" --> PC["Efectivo ≥ importe (si no: sales.cash_insufficient) · cambio calculado → Paid"]
    PAY -- "Card" --> PK["Autorización de ≥ 4 caracteres → Paid"]
    PAY -- "Credit" --> PR["Anticipo opcional < total<br/>sin anticipo → Pending · con anticipo → Partial"]
    PC --> OK
    PK --> OK
    PR --> OK
    OK["Una sola transacción: pedido Created · folio VENTA-000123 · partidas con impuestos<br/>· reservas · traspasos · compras · pagos · historial · auditoría"]
    OK --> N["Commit → aviso por SignalR a los departamentos"]
```

Si cualquier partida o el pago fallan **no se guarda nada**. El folio temporal `TMP-…` se reemplaza dentro de
la misma transacción por `VENTA-{Id:000000}`.

### 2.2 Cobro y abonos de ventas a crédito

```mermaid
stateDiagram-v2
    [*] --> Paid: Contado (efectivo o tarjeta)
    [*] --> Pending: Crédito sin anticipo
    [*] --> Partial: Crédito con anticipo
    Pending --> Partial: Abono menor al saldo
    Pending --> Paid: Abono = saldo
    Partial --> Partial: Abono menor al saldo
    Partial --> Paid: Abono = saldo
    Paid --> [*]
```

`POST /api/sales/orders/{id}/payments` con instrumento efectivo, tarjeta (autorización) o transferencia
(referencia o clave de rastreo). Rechazos: pedido que no es venta (422 `sales.not_a_sale`), venta cancelada
(409 `sales.cancelled`), ya liquidada (409 `sales.already_paid`), abono mayor al saldo (422 `sales.overpayment`).
El historial (`/sales-history`) y el tablero (`/sales-dashboard`: materiales más vendidos, mapa de calor y
comparativo por almacén, `GET /api/sales/analytics/*`) leen estas mismas ventas.

### 2.3 Etapas y responsables

```mermaid
stateDiagram-v2
    [*] --> Created: Ventas / MAS-Admin
    Created --> PendingInventoryValidation: Ventas valida
    PendingInventoryValidation --> PendingLogisticsValidation: Inventario confirma existencia
    PendingInventoryValidation --> Created: Devolver (motivo)
    PendingLogisticsValidation --> PendingRouting: Logística libera
    PendingRouting --> Routed: Ruteo automático o carga manual
    Routed --> ReadyToLoad
    ReadyToLoad --> Loaded: Material cargado
    Loaded --> SupervisorValidated: Supervisión autoriza salida
    Loaded --> ReadyToLoad: Rechazo
    SupervisorValidated --> InTransit: Chofer inicia ruta
    InTransit --> Delivered: Entrega completa (requiere foto)
    InTransit --> PartiallyDelivered: Entrega parcial
    InTransit --> Returned: No entregado
    PartiallyDelivered --> PendingRouting: Reprogramar remanente
    Returned --> PendingRouting: Reprogramar
    Delivered --> Finished: Supervisión cierra
    Created --> Cancelled: Cancelar (libera reservas)
    Finished --> [*]
    Cancelled --> [*]
```

Reglas: cada transición deja `OrderStatusHistory` (usuario, hora, motivo) y además queda en la bitácora de
auditoría (§6). Devolver, cancelar y la entrega parcial exigen motivo. Las notificaciones salen por
SignalR **después** del commit. Solo **IT** puede actuar en cualquier etapa; **Administración y Dirección** ven
todas las etapas en solo lectura; **Almacén** apoya a Logística en «Preparar carga» y «Confirmar carga en unidad»
(solo puede avanzarlas) y el **chofer** solo trabaja las órdenes de su carga activa (ver §9).

---

## 3. Inventarios

Fuentes: `Services/InventoryPostingService.cs` (kardex y costo promedio), `Services/MaterialLifecycleService.cs`,
`Services/WarehouseTransferService.cs`, `Services/PurchaseOrderService.cs`, `Services/Imports/*`.
Pantallas: `/inventory`, `/purchases`. Detalle de traspasos y compras:
[CurrentBusinessFlows.md §4](CurrentBusinessFlows.md#4-asignación-de-inventario-reserva-traspaso-o-compra).

### 3.1 Movimientos de existencia

```mermaid
flowchart LR
    subgraph Entradas
        PR[Recepción de compra<br/>PurchaseReceipt] 
        TI[Traspaso recibido<br/>TransferIn]
        AJ[Ajuste manual ±<br/>AdjustmentIncrease / Decrease]
    end
    subgraph Existencia["WarehouseStock por almacén"]
        OH[QuantityOnHand]
        RS[QuantityReserved]
        AV["Disponible = OnHand − Reserved"]
    end
    subgraph Salidas
        SD[Entrega del pedido<br/>SaleDispatch total o proporcional]
        TO[Traspaso enviado<br/>TransferOut]
    end
    PR --> OH
    TI --> OH
    AJ --> OH
    VR[Venta: reservar] --> RS
    CX[Pedido cancelado: liberar] -.-> RS
    OH --> SD
    OH --> TO
    OH --> AL{¿Disponible ≤ punto de reposición?}
    AL -- Sí --> ALR[Alerta de reposición en el dashboard]
```

Cada movimiento queda en el kardex (`InventoryMovements`) con el costo promedio ponderado vigente; salir
más de lo disponible responde 422 `inventory.insufficient_stock`. Un material **obsoleto** es una baja
lógica reversible y se bloquea si tiene compras abiertas.

### 3.2 Importación masiva desde Excel (materiales y listas de precios)

```mermaid
flowchart TD
    A[Descargar plantilla .xlsx] --> A1["Hoja «Datos» (la que se importa) +<br/>hoja «Instrucciones» · encabezados con colores de marca,<br/>validación Si/No y números ≥ 0"]
    A1 --> B[Capturar y subir .xlsx o .csv ≤ 10 MB]
    B --> C[SpreadsheetReader: primera hoja · primera fila = encabezados<br/>normalizados sin acentos · alias aceptados]
    C --> D{¿Columnas obligatorias presentes?}
    D -- No --> D1[400 import.missing_columns]
    D -- Sí --> E{¿≤ 5,000 filas con datos?}
    E -- No --> E1[400 import.too_many_rows]
    E -- Sí --> F[Validar cada fila: tipos, rangos, duplicados,<br/>material existente y no obsoleto]
    F --> G{¿Modo «Validar»?}
    G -- Sí --> H[Reporte por fila · no se guarda nada]
    G -- No --> I{¿Algún error?}
    I -- Sí --> H
    I -- No --> J[Guardar todo en una transacción · altas, cambios y sin cambios]
```

---

## 4. Tracking (rutas y seguimiento)

Fuentes: `Services/RoutePlanningService.cs`, `Services/RouteOptimizer.cs`, `Services/GoogleMapsService.cs`,
`Services/TelemetryService.cs`. Frontend: `shared/road-route.ts` (trazador común),
`features/routes`, `features/tracking`, `shared/route-map`. Detalle del optimizador:
[CurrentBusinessFlows.md §6](CurrentBusinessFlows.md#6-optimización-de-ruteo-y-cargas).

### 4.1 De la planeación al mapa (solo geometría real de calles)

```mermaid
flowchart TD
    A[Logística planea la fecha: salida y retorno obligatorio] --> B[Armar cargas por capacidad, urgencia y sector]
    B --> C[Ordenar paradas: matriz de Google · haversine · prioridad]
    C --> D["Google Routes computeRoutes · polylineQuality = HIGH_QUALITY"]
    D --> E[Guardar Load.PlannedPolyline · cargas Planned · pedidos Routed]
    E --> M{¿La carga tiene polilínea del servidor?}
    M -- Sí --> M1[Dibujar la polilínea tal cual · sin simplificar]
    M -- No --> N[Trazar en el navegador con DirectionsService<br/>en el orden planeado · tramos de 25 puntos · reintentos]
    N --> N1{¿Cada tramo tiene camino por calles?}
    N1 -- Sí --> N2[Usar los vértices de cada paso · step.path]
    N1 -- No --> N3[Ese tramo se dibuja PUNTEADO + aviso<br/>nunca como si fuera la ruta real]
    M1 --> P[Pines numerados · color único por carga · flechas de sentido]
    N2 --> P
    N3 --> P
```

### 4.2 Posición en vivo

```mermaid
sequenceDiagram
    autonumber
    participant G as GPS / App del chofer
    participant A as API
    participant H as SignalR
    participant W as Pantalla de seguimiento
    G->>A: POST /api/telemetry/positions
    alt GPS sin X-Telemetry-Key válida, chofer ajeno a la unidad u hora fuera de rango
        A-->>G: Lectura rechazada con motivo
    else Válida
        A->>A: Guardar VehiclePosition
        A->>H: vehiclePosition
        H-->>W: Mover la unidad (color de su ruta)
    end
    W->>W: Sin lectura en Telemetry:StaleAfterMinutes → unidad en gris
```

El chofer solo ve las cargas activas asignadas a él. Los pedidos entregados, parciales, devueltos o
finalizados salen del seguimiento. La unidad queda bloqueada hasta registrar su **retorno** al almacén.

---

## 5. Almacenes y sucursales

Fuentes: `Controllers/WarehousesController.cs`, `Controllers/WarehouseTransfersController.cs`,
`Services/WarehouseTransferService.cs`, `Models/Warehouse.cs`. Pantalla: `/warehouses` (`features/warehouses`),
para Administración, Dirección, IT, Inventario y Logística.

| Endpoint | Quién | Uso |
|---|---|---|
| `GET /api/warehouses?type=&includeInactive=` | Cualquier sesión | Catálogo para selectores (por omisión solo activos) |
| `GET /api/warehouses/admin?isActive=` · `GET /api/warehouses/{id}` | Editores | Ficha completa con descripción y estado |
| `POST /api/warehouses` · `PUT /api/warehouses/{id}` | Editores | Alta y edición (modal) |

### 5.1 Alta y edición

```mermaid
flowchart TD
    A[«Nuevo almacén» o editar fila] --> B[Modal: clave, tipo, nombre, dirección,<br/>coordenadas opcionales, descripción]
    B --> C{Validación en pantalla:<br/>longitudes · latitud y longitud juntas o ninguna}
    C -- No --> C1[Error junto al campo · no se llama a la API]
    C -- Sí --> D[POST o PUT /api/warehouses · clave en MAYÚSCULAS]
    D --> E{¿Rol con permiso?}
    E -- No --> E1[403]
    E -- Sí --> F{¿Clave usada por otro registro?}
    F -- Sí --> F1[409 warehouse.duplicate_code → error en el campo «Clave»]
    F -- No --> G{¿Se desactiva un almacén con unidades por regresar?}
    G -- Sí --> G1[422 warehouse.has_pending_returns]
    G -- No --> H[Guardar · se audita usuario, hora y campos]
    H --> I[La API devuelve la ficha completa → la tabla se actualiza<br/>sin recargar · fila resaltada · aviso de éxito]
```

Solo los almacenes **activos** se aceptan como almacén de venta, origen o destino de traspaso, destino
de compra, salida o retorno de ruta. El bloqueo de desactivación revisa cargas cuyo almacén de retorno es
este y que aún no están `Returned` ni `Cancelled`.

### 5.2 Autocompletado georreferenciado de la dirección

> **1.0.1:** en sucursales, mover el pin del mapa reemplaza toda la dirección (dirección, ciudad, estado, CP y
> coordenadas) con la geocodificación inversa y muestra el desglose calle · colonia · país ([Comercial.md](Comercial.md) §9).

Fuentes: `core/services/places-autocomplete.ts` (Google Places API New + respaldo Geocoding),
`features/warehouses` (combobox accesible). Columnas `City`, `State`, `PostalCode` y coordenadas
`decimal(11,8)` (migración `20261111120000_AddWarehouseGeoFields` / `Database/004_AddWarehouseGeoFields.sql`).

```mermaid
sequenceDiagram
    autonumber
    actor U as Usuario
    participant F as Formulario de sucursal
    participant G as Google Places / Geocoding
    participant A as API

    U->>F: Escribe parte de la dirección (≥ 3 letras)
    F->>F: Espera 300 ms sin teclear (debounce)
    F->>G: AutocompleteSuggestion (México, español, token de sesión)
    alt Places (New) no habilitado en la llave
        F->>G: Geocoder.geocode (respaldo)
    end
    G-->>F: Hasta 6 sugerencias
    U->>F: Elige una (clic, Enter o flechas)
    F->>G: Place.fetchFields (dirección, componentes, ubicación)
    G-->>F: Dirección completa, ciudad, estado, CP, lat/lng
    F->>F: Llena los campos · coordenadas a 8 decimales (≈ 1.1 mm) · «Ubicación georreferenciada»
    U->>F: Guardar
    F->>A: POST/PUT /api/warehouses (CP = 5 dígitos o vacío)
    A->>A: Redondeo a 8 decimales · guardado
```

Si Google no responde, el formulario lo indica y todos los campos siguen siendo editables a mano.

### 5.3 Traspasos entre almacenes

Nacen de una venta con surtido «Traspaso» (§2.1). `/api/transfers` es para Administración, Dirección, IT,
Inventario y Almacén; aprobar requiere rol aprobador.

```mermaid
stateDiagram-v2
    [*] --> Requested: Venta con surtido Transfer<br/>(reserva en el almacén origen)
    Requested --> Approved: POST /api/transfers/{id}/approve
    Approved --> Received: POST /api/transfers/{id}/receive
    InTransit --> Received: POST .../receive
    Requested --> Cancelled: Pedido cancelado
    Received --> [*]
    Cancelled --> [*]
```

Al recibir, en una transacción: la reserva del pedido pasa del origen al destino, el origen registra
`TransferOut` y el destino `TransferIn` al costo promedio vigente (kardex, §3.1). Aprobar algo que no está
`Requested` o recibir algo que no está aprobado responde con el estado actual del traspaso.

---

## 6. Trazabilidad de cambios

Fuentes: `Data/AuditInterceptor.cs` (escritura), `Controllers/AuditTrailController.cs` (consulta de
negocio), `Controllers/DiagnosticsController.cs` (bitácora completa, solo IT). Componente:
`shared/audit-trail` (`<app-audit-trail>`).

```mermaid
sequenceDiagram
    autonumber
    actor U as Usuario
    participant A as API
    participant I as AuditInterceptor
    participant DB as AUDITENTRIES
    participant C as Tarjeta «Trazabilidad»

    U->>A: Crear / modificar / eliminar (cualquier módulo)
    A->>I: SaveChanges
    I->>I: Capturar entidad, llave y campos antes → después<br/>(contraseñas y tokens ocultos)
    A->>DB: Guardar el cambio
    I->>DB: AuditEntry: usuario, rol, hora UTC, acción,<br/>petición de origen, correlación e IP
    C->>A: GET /api/audit/trail?entityType=Warehouse&entityKey=5
    A->>A: ¿Entidad habilitada y rol del módulo (o supervisión)?
    alt No
        A-->>C: 400 / 403 → «Tu rol no tiene acceso…»
    else Sí
        A-->>C: Creado por · Última modificación · 8 cambios recientes<br/>(solo NOMBRES de campos, sin valores ni IP)
    end
```

Entidades habilitadas: Warehouse, Material, PriceList, Customer, Supplier, Vehicle, DeliveryOrder, Load y
PurchaseOrder. Hoy la tarjeta se muestra en la edición de almacenes.

---

## 7. Casos de uso

Los CU-01 a CU-12 están en [ArquitecturaFlujosYCasosDeUso.md §7](ArquitecturaFlujosYCasosDeUso.md#7-casos-de-uso-funcionales).
Se agregan:

| CU | Actor | Flujo principal | Alternativas / errores |
|---|---|---|---|
| **CU-13 · Iniciar sesión** | Cualquier empleado | Usuario y contraseña → JWT de 30 min → panel con los módulos de su rol, numerados 01…N por sección | Credenciales inválidas: 401 genérico · más de 10 intentos/min: 429 · cuenta desactivada o rol cambiado: sesión cerrada en ≤ 30 s |
| **CU-14 · Recuperar contraseña** | Empleado · IT | Solicitar → correo con enlace de un solo uso → nueva contraseña robusta | Sin correo o SMTP: ticket a IT, que entrega el enlace en persona · enlace vencido o usado: inválido |
| **CU-15 · Registrar o editar un almacén** | Inventario, Logística, supervisión | Modal → validación → guardar → fila actualizada y resaltada | Clave duplicada: error en el campo · desactivar con retornos pendientes: 422 |
| **CU-16 · Consultar la trazabilidad de un registro** | Rol del módulo, supervisión | Abrir el registro → tarjeta con quién lo creó, quién lo cambió por última vez y qué campos | Sin permiso: aviso en la tarjeta · registro anterior a la auditoría: se indica |
| **CU-17 · Importar catálogo o precios desde Excel** | IT (materiales y precios) | Descargar plantilla → capturar → Validar → Importar | Columnas faltantes, filas inválidas o más de 5,000: reporte por fila sin guardar nada |
| **CU-18 · Ver una ruta sobre calles reales** | Logística, supervisión, chofer | Mapa con la geometría HIGH_QUALITY de Google o trazada por calles en el navegador | Tramo sin camino: punteado y aviso · dirección no localizada: se omite y se informa |
| **CU-19 · Registrar una venta** | Ventas | Almacén activo y cliente → partidas con disponibilidad → precio de lista → surtido por partida → cobro → folio VENTA-000123 | Sin existencia, sin origen para traspaso o sin proveedor: 400 por partida · efectivo insuficiente o tarjeta sin autorización: 400 · nada se guarda |
| **CU-20 · Abonar a una venta a crédito** | Ventas | Buscar la venta → abono con instrumento y referencia → saldo y estado (Partial / Paid) actualizados | Abono mayor al saldo: 422 · venta liquidada o cancelada: 409 |
| **CU-21 · Aprobar y recibir un traspaso** | Inventario / Almacén (aprobador para autorizar) | Traspaso Requested → aprobar → recibir en destino → kardex TransferOut/TransferIn y reserva movida | Estado distinto al esperado: rechazo con el estado actual · almacén inactivo: no seleccionable |
| **CU-22 · Registrar una sucursal con autocompletado** | Inventario, Logística, supervisión | Escribir parte de la dirección → elegir sugerencia → dirección, ciudad, estado, CP y coordenadas llenas → guardar | Sin Places: respaldo Geocoding · sin coincidencias o Google caído: captura manual · CP inválido: 400 |
| **CU-23 · Generar un reporte ejecutivo PDF** | Rol del módulo (IT, Ventas, Logística/Inventario, Compras) y Administración/Dirección (sin el de IT para Dirección) | «Reporte PDF» → periodo → la API calcula métricas → PDF con huella SHA-256 y constancia de auditoría | Sin permiso: 403 · rango invertido o mayor a un año: 400 · dato no capturado: «N/D» |
| **CU-24 · Dirección revisa la operación sin modificarla** | Dirección | Panel sin IT ni Usuarios → consulta y PDF | Cualquier mutación: 403 `auth.read_only_role` · `/it` o `/users`: regresa al panel |
| **CU-25 · Administración audita usuarios y mesa de ayuda** | Administrador | Consulta cuentas, tickets y diagnóstico | Sin botones de alta, rol, estatus ni atención · mutación: 403 |
| **CU-26 · IT administra cuentas y roles** | IT | Alta, rol (incluido Dirección), correo, sucursal, estatus, enlace de restablecimiento | Última cuenta IT: 409 · su propio rol: 400 |
| **CU-27 · Almacén surte y confirma la carga** | Almacén | Órdenes → «Listo para cargar» → «Material cargado» (sin importes) | «Sacar de la ruta» o asignar cargas: 403 |
| **CU-28 · Almacén recibe una compra** | Almacén | Compras aprobadas → recibir por línea (sin costos) | Solicitudes o por autorizar: 404 · tablero/reporte de compras: 403 |
| **CU-29 · Ventas consulta tabuladores y existencias** | Ventas | Listas de precios y cotización · disponibilidad por sucursal | Editar precios o ajustar existencias: 403 · kárdex: 403 · costos ocultos |
| **CU-30 · El chofer trabaja solo su carga** | Chofer | Órdenes de su carga activa → ruta, evidencia y entrega | Orden de otra carga o sin chofer: 404 · importes en 0 |

---

## 8. Reportes ejecutivos en PDF

Fuentes: `Controllers/ReportsController.cs` (`GET /api/reports/{area}?from&to`), `Services/Reports/ExecutiveReportService.cs`
(todo el cálculo), frontend `shared/reports/report-button.ts` y `report-pdf.ts` (pdfmake, carga diferida).

```mermaid
flowchart TD
    A["«Reporte PDF» en IT, Ventas, Logística, Inventario o Compras"] --> B[Periodo: 30 días · 90 días · mes en curso · mes anterior · personalizado]
    B --> C["GET /api/reports/{area}"]
    C --> D{¿El rol tiene la política del módulo?}
    D -- No --> D1[403]
    D -- Sí --> E[Periodo de negocio ≤ 1 año + periodo anterior de igual duración]
    E --> F[Indicadores con variación % · tablas · notas de metodología]
    F --> G[Navegador: huella SHA-256 del JSON · carga pdfmake]
    G --> H[PDF A4 horizontal: lienzo oscuro, acento carmesí, tarjetas con tendencia,<br/>tablas limpias y constancia de auditoría]
```

| Área | Política | Indicadores |
|---|---|---|
| IT | `ItSupport` | Tareas registradas y activas, tasa de resolución, tiempo medio de atención, críticas abiertas; carga por técnico, pendientes por criticidad, categorías |
| Ventas | `SalesModule` | Ingresos, ventas, ticket promedio, tasa de concreción, cobrado, saldo; ventas por sucursal con variación, estado de cobros/abonos, cobranza por instrumento |
| Logística e inventarios | `LogisticsBoard` | Valor de inventario, rotación, stock bajo, traspasos y su tiempo, efectividad y puntualidad de entrega, duración de ruta; trazabilidad de traspasos, alertas, valor por almacén |
| Compras | `PurchasingModule` | Órdenes emitidas y recibidas, monto, cumplimiento de surtido, pendientes de autorización; rendimiento de proveedores, fluctuación de costos, órdenes por autorizar |

Lo que el sistema no registra se muestra como **N/D** con la razón, nunca estimado: la conversión de prospectos
(no hay módulo de prospectos/cotizaciones) y la hora de primera respuesta de IT (se usa el tiempo hasta la
resolución).

---

## 9. Gobernanza de roles (4 niveles)

> Vigente desde el **12/11/2026**. Detalle completo, matriz por módulo, capas de control, diagramas y casos de uso
> CU-24 a CU-30: [MatrizDeRoles.md](MatrizDeRoles.md).

| Nivel | Roles | Alcance |
|---|---|---|
| 1 · Control total | IT | Lee, crea, edita, elimina y configura en todos los módulos, incluidos «Usuarios y roles» e «IT y mesa de ayuda». Único que administra cuentas y atiende la mesa de ayuda. |
| 2 · Visibilidad ejecutiva | Administrador | Solo lectura y reportes PDF en todos los módulos (también consulta Usuarios e IT). |
| 2 · Visibilidad ejecutiva | Dirección | Solo lectura y reportes PDF en módulos operativos y comerciales; **sin** «IT y mesa de ayuda» ni «Usuarios y roles». |
| 3 · Accesos operativos acotados | Ventas, Inventario, Compras, Almacén, Logística, Supervisor, Chofer | Su módulo y su sucursal. Almacén: surtido/carga en Órdenes y Cargas, solo recepción en Compras, sin importes ni costos. Ventas: Listas de precios e Inventario en solo lectura, sin costos. Chofer: solo su carga activa, sin importes. |

```mermaid
flowchart LR
    U[Usuario autenticado] --> R{Rol}
    R -- IT --> C["Control total<br/>todas las rutas y acciones"]
    R -- Administrador --> A["Solo lectura + PDF<br/>todos los módulos"]
    R -- Dirección --> D["Solo lectura + PDF<br/>sin IT ni Usuarios"]
    R -- Operativo --> O["Su módulo y sucursal<br/>datos recortados por rol"]
    A --> F["ReadOnlyRoleFilter<br/>POST/PUT/PATCH/DELETE → 403"]
    D --> F
```

Cómo se hace cumplir: filtro global de la API (`ReadOnlyRoleFilter`), políticas con escritura exclusiva de IT
(`AppPolicies`), reglas del flujo (`WorkflowDefinitions.CanAct/CanExecute`), recorte de datos
(`RoleDataVisibility`), interceptor del navegador (`read-only.interceptor.ts`) y la interfaz (`access.ts`:
guardas, menú, aviso «Modo consulta» y botones ocultos).
