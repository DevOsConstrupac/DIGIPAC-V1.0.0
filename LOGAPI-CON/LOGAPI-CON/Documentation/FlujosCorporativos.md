# LOGAPI-CON · Diagramas de flujo corporativos

> Versión consolidada al **10/11/2026**, generada a partir del código vigente (backend .NET 10 / EF Core,
> frontend Angular 21). Cubre los flujos funcionales implementados: **Autenticación, Órdenes, Inventarios,
> Tracking y Almacenes**, más los transversales de **trazabilidad** e **importación masiva**.
>
> El detalle fino de algunos flujos ya está en otros documentos; aquí se resume y se enlaza:
> [CurrentBusinessFlows.md](CurrentBusinessFlows.md) (precios, surtido, ruteo),
> [FlujoPorDepartamento.md](FlujoPorDepartamento.md) (bandejas y retorno de unidades),
> [ArquitecturaFlujosYCasosDeUso.md](ArquitecturaFlujosYCasosDeUso.md) (ventas multi-línea, IT, compras).
> Lo que falta por hacer está en [Pendientes.md](Pendientes.md).
>
> Códigos de error (ProblemDetails con `message`, `errorCode`, `traceId`): 400 inválido · 401 sin sesión ·
> 403 sin permiso · 404 no existe · 409 conflicto/duplicado · 422 regla de negocio · 429 demasiados intentos.

## Índice

0. [Mapa general de módulos](#0-mapa-general-de-módulos)
1. [Autenticación y sesión](#1-autenticación-y-sesión)
2. [Órdenes (ciclo del pedido)](#2-órdenes-ciclo-del-pedido)
3. [Inventarios](#3-inventarios)
4. [Tracking (rutas y seguimiento)](#4-tracking-rutas-y-seguimiento)
5. [Almacenes y sucursales](#5-almacenes-y-sucursales)
6. [Trazabilidad de cambios](#6-trazabilidad-de-cambios)
7. [Casos de uso](#7-casos-de-uso)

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

## 2. Órdenes (ciclo del pedido)

Fuentes: `Workflow/WorkflowDefinitions.cs` (catálogo único de etapas), `Workflow/OrderTransitionService.cs`
(única puerta para cambiar `Status`), `Services/SalesOrderService.cs`. Pantallas: `/sales`, `/orders`
(bandeja por departamento), `/sales-history`. Detalle: [FlujoPorDepartamento.md](FlujoPorDepartamento.md).

### 2.1 Alta del pedido

```mermaid
flowchart TD
    A[Ventas captura cliente, líneas y almacén] --> B[Disponibilidad por línea:<br/>local · otros almacenes · comprable]
    B --> C{Forma de surtido por línea}
    C -- Reservar --> R[Reserva en el almacén de venta]
    C -- Traspaso --> T[Reserva en el almacén con más existencia libre<br/>+ traspaso TR-xxxxxx Requested]
    C -- Compra --> P[Orden de compra REQ-xxxxxx PendingApproval]
    R --> Z
    T --> Z
    P --> Z
    Z{¿Todo válido?} -- No --> E[Nada se guarda · 400/409 con el motivo]
    Z -- Sí --> OK[Pedido Created · pagos · historial · aviso a Ventas<br/>una sola transacción]
```

### 2.2 Etapas y responsables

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
SignalR **después** del commit. Administración, Dirección e IT pueden actuar en cualquier etapa.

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

Fuentes: `Controllers/WarehousesController.cs`, `Models/Warehouse.cs`. Pantalla: `/warehouses`
(`features/warehouses`), para Administración, Dirección, IT, Inventario y Logística.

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
de compra, salida o retorno de ruta.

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
| **CU-17 · Importar catálogo o precios desde Excel** | Inventario (materiales) · Administración, Dirección, IT (precios) | Descargar plantilla → capturar → Validar → Importar | Columnas faltantes, filas inválidas o más de 5,000: reporte por fila sin guardar nada |
| **CU-18 · Ver una ruta sobre calles reales** | Logística, supervisión, chofer | Mapa con la geometría HIGH_QUALITY de Google o trazada por calles en el navegador | Tramo sin camino: punteado y aviso · dirección no localizada: se omite y se informa |
