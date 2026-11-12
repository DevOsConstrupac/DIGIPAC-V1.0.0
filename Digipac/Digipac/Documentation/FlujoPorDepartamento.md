# Flujo por departamento, retorno de unidades y notificaciones

**Versión:** 06/11/2026 · Migración `20261106230000_AddWorkflowReturnAndNotifications`

## 1. Qué cambió

| Tema | Antes | Ahora |
|---|---|---|
| Panel de órdenes | `/pending-orders`: lista de solo lectura | `/orders`: bandeja de tareas por departamento. `/orders/:id`: interfaz de trabajo de la etapa |
| Retorno de unidad | Inalcanzable (siempre respondía 409) | Destino **obligatorio** al rutear (sucursal o almacén). La unidad se libera solo al registrar su llegada |
| Ciclo de la carga | Se quedaba en `Planned` | `Planned → Loaded → InTransit → Finished → Returned` (o `Cancelled` si se vacía antes de salir) |
| Avisos | No existían | Campanita en tiempo real (SignalR) más historial persistente |
| Usuarios | El Administrador cambiaba roles y desactivaba usuarios | Desde el 12/11/2026 **solo IT** da de alta, cambia roles, activa/desactiva y restablece contraseñas. Administración solo **consulta**; Dirección no entra al módulo ([MatrizDeRoles.md](MatrizDeRoles.md)) |
| Errores | 500 genérico, formatos distintos | ProblemDetails uniforme con `message`, `errorCode` y `traceId` |
| Auditoría | Ruteo y alta de pedidos sin historial | Toda transición pasa por `OrderTransitionService` y deja historial |

## 2. Arquitectura

```mermaid
flowchart LR
  subgraph FE[Angular]
    BELL[Campanita] --> NS[NotificationsService]
    PANEL["/orders"] --> WS[WorkflowService]
    WORK["/orders/:id"] --> WS
    WORK --> EV[Evidencias]
    INT[errorInterceptor] --> TOAST[Toasts]
  end
  NS <-->|WebSocket /hubs/notifications| HUB[NotificationsHub]
  WS -->|REST /api/workflow| WC[WorkflowController]
  WC --> WSV[WorkflowService]
  WSV --> OTS[OrderTransitionService]
  RPS[RoutePlanningService] --> OTS
  LC[LoadsController] --> OTS
  OSS[OrderStatusService] --> OTS
  OTS --> LLS[LoadLifecycleService]
  OTS --> NSV[NotificationService]
  NSV -->|después del commit| HUB
  OTS --> DB[(SQL Server)]
  GEH[GlobalExceptionHandler] -.->|ProblemDetails| FE
```

**Regla de oro:** ningún código cambia `DeliveryOrder.Status` directamente. Todo pasa por `OrderTransitionService.ApplyAsync`, que en una misma transacción escribe el historial, reinicia el responsable y la antigüedad de la tarea, ajusta la carga y la unidad, cierra los avisos anteriores y encola los nuevos. Los avisos se envían por SignalR **después** del commit.

## 3. Flujo por departamento

La fuente de verdad es `Workflow/WorkflowDefinitions.cs`.

```mermaid
stateDiagram-v2
  [*] --> Created: alta (Ventas / MAS-Admin / captura)
  state "VENTAS" as V {
    Created --> PendingInventoryValidation: Validar
  }
  state "INVENTARIO" as I {
    PendingInventoryValidation --> PendingLogisticsValidation: Existencia confirmada
  }
  state "LOGÍSTICA" as L {
    PendingLogisticsValidation --> PendingRouting: Liberar a ruteo
    PendingRouting --> Routed: Ruteo auto/manual + destino de retorno
    Routed --> ReadyToLoad: Listo para cargar
    ReadyToLoad --> Loaded: Material cargado
  }
  state "SUPERVISIÓN" as S {
    Loaded --> SupervisorValidated: Autorizar salida
  }
  state "CHOFER" as D {
    SupervisorValidated --> InTransit: Iniciar ruta
    InTransit --> Delivered: Entrega completa (requiere foto)
    InTransit --> PartiallyDelivered: Entrega parcial
    InTransit --> Returned: No se pudo entregar
  }
  Delivered --> Finished: Supervisión cierra
  PartiallyDelivered --> PendingRouting: Logística reprograma remanente
  Returned --> PendingRouting: Logística reprograma
  Created --> Cancelled: Cancelar (libera reservas)
```

- **Responsable de la tarea:** cualquier usuario del departamento puede usar **Tomar tarea**. El panel muestra quién la tomó. La asignación se limpia al cambiar de etapa.
- **Vista global** (IT, Administración, Dirección): ven todas las bandejas. **Solo IT** puede actuar en cualquier etapa; Administración y Dirección son de solo lectura.
- **Almacén** apoya a Logística: ve y **solo avanza** «Preparar carga» y «Confirmar carga en unidad» (no saca de ruta), sin importes.
- **Chofer:** solo ve y opera las órdenes de **su** carga activa (`DriverUserId`); las cargas sin chofer ya no le aparecen. Sin importes.
- **Devoluciones** (`Return`) y **cancelaciones** exigen motivo. La entrega completa exige al menos una evidencia subida en la etapa actual.

## 4. Ciclo de la carga y retorno obligatorio

```mermaid
sequenceDiagram
  autonumber
  participant L as Logística
  participant API
  participant DB
  participant D as Chofer
  L->>API: POST /api/Route/plan {date, returnWarehouseId*}
  API->>DB: TX: Loads(ReturnWarehouseId) + bloquear unidades + pedidos→Routed + historial
  API-->>L: rutas con paradas ordenadas (orden optimizado por Google)
  Note over API: Pedidos Loaded → Load=Loaded · primer InTransit → Load=InTransit
  D->>API: acciones del flujo (entrega/parcial/no entregado)
  API->>DB: todos los pedidos concluidos → Load=Finished (unidad SIGUE bloqueada)
  API-->>L: aviso "Te toca: registrar retorno de unidad"
  L->>API: POST /api/Loads/{id}/return {returnWarehouseId?, notes?}
  API->>DB: TX: Load=Returned · pedidos aún a bordo → Returned · unidad disponible
```

- Si llega a un destino distinto al planeado, `notes` es obligatorio (≥ 5 caracteres).
- Si un pedido sale de una carga que aún no parte (devolución o cancelación), se retira de la carga. Si la carga queda vacía, se cancela y la unidad se libera.
- Una unidad con `CurrentLoadId` no puede marcarse disponible a mano.

## 5. Endpoints nuevos o modificados

| Método | Ruta | Roles | Descripción |
|---|---|---|---|
| GET | `/api/workflow/inbox?department&search&mine&page` | Autenticado | Bandeja: tareas de mi departamento (todas para supervisión), conteo por departamento y retornos pendientes |
| GET | `/api/workflow/orders/{id}` | Autenticado | Detalle de trabajo: etapa, acciones, carga, historial, evidencias, parciales y `rowVersion` |
| POST | `/api/workflow/orders/{id}/claim` · `/release` | Departamento de la etapa | Tomar o liberar la tarea |
| POST | `/api/workflow/orders/{id}/actions/{code}` | Departamento de la etapa | Ejecutar la acción. Body: `{reason?, comments?, deliveredWeight?, rescheduledDate?, rowVersion?}` |
| GET | `/api/workflow/stages` | Autenticado | Catálogo de etapas |
| GET | `/api/notifications?unreadOnly&take` | Autenticado | Avisos del usuario y conteo de no leídos |
| POST | `/api/notifications/{id}/read` · `/read-all` | Autenticado | Marcar como leído |
| WS | `/hubs/notifications?access_token=` | Autenticado | Evento `notification` |
| GET/POST/PUT | `/api/warehouses` | GET: autenticado · escritura: IT/Inventario/Logística | Catálogo de almacenes y sucursales (`type`: `Warehouse` o `Branch`) |
| POST | `/api/Route/plan` | `CanPlanRoutes` | **Nuevo obligatorio:** `returnWarehouseId`. Opcional: `originWarehouseId` |
| POST | `/api/Loads/assign` | IT, Logística, Supervisor | **Nuevo obligatorio:** `returnWarehouseId`. Opcionales: `originWarehouseId`, `driverUserId`. Solo acepta pedidos `PendingRouting` |
| POST | `/api/Loads/{id}/return` | IT, Logística, Supervisor | `{returnWarehouseId?, notes?, returnLatitude?, returnLongitude?}` |
| GET | `/api/Loads/{id}/route` | Planeadores + Almacén + Chofer | Salida, paradas en orden y destino de retorno (para el mapa) |
| GET | `/api/Loads/drivers` | Planeadores | Choferes activos |
| GET | `/api/Users/capabilities` | `CanManageUsers` | Qué puede hacer el usuario actual (para la UI) |
| PUT | `/api/Users/{id}/role` | **Solo IT** | No permite dejar el sistema sin IT activo |
| PATCH | `/api/Users/{id}/status` | **Solo IT** | Activar/desactivar |
| GET | `/api/Orders/{id}` | Personal autenticado | **Ya no es anónimo** |

### Formato de error (todas las rutas)

```json
{
  "type": "https://httpstatuses.io/409",
  "title": "Conflicto con el estado actual",
  "status": 409,
  "detail": "Los pedidos #12 ya están en una carga activa.",
  "message": "Los pedidos #12 ya están en una carga activa.",
  "errorCode": "load.order_already_assigned",
  "traceId": "00-4b1c…"
}
```

| HTTP | Cuándo |
|---|---|
| 400 | Validación de DTO o datos inválidos (`errors` por campo) |
| 401 | Sin sesión, token expirado, cuenta desactivada o rol cambiado (en ≤ 30 s) |
| 403 | El rol no tiene permiso o la tarea es de otro departamento o chofer |
| 404 | Recurso inexistente |
| 409 | Conflicto de estado, duplicado o concurrencia (otro usuario modificó el registro) |
| 422 | Regla de negocio (sin evidencia, sobrecapacidad, sin peso pendiente…) |
| 429 | Más de 10 intentos de login por minuto desde la misma IP |
| 502/503 | Google o la base de datos no disponibles |
| 500 | Inesperado. El mensaje es genérico y el `traceId` permite localizarlo en el log |

## 6. Despliegue y pruebas

1. **Backend**
   ```powershell
   cd Digipac\Digipac
   dotnet build
   dotnet run      # aplica la migración automáticamente al arrancar
   ```
   La migración es idempotente: se puede aplicar sobre cualquier base existente.
2. **Registra al menos una sucursal o almacén con coordenadas** (`POST /api/warehouses`). Sin destino de retorno no se puede rutear.
3. **Frontend**
   ```powershell
   cd Digipac\Digipac-Front
   npm install     # agrega @microsoft/signalr
   ng serve
   ```
4. Borra la carpeta `src/app/features/pending-orders/`: ya no se usa (la ruta redirige a `/orders`).
5. Borra también, por estar en desuso, `Services/IOrderStatusService.cs` y los tres `Services/InMemory*Repository.cs`.
6. **Opcional (recomendado):** sincroniza el snapshot de EF. Ejecuta `dotnet ef migrations add SyncSnapshot` y **vacía** sus métodos `Up`/`Down`, porque las tablas ya existen.
7. **IIS o proxy inverso:** habilita WebSockets. Si no, SignalR cae a long-polling automáticamente.

### Prueba de punta a punta

1. Ventas crea un pedido. Los usuarios de Ventas reciben el aviso **"Te toca: Validar pedido de venta"**.
2. Ventas → Validar. Inventario recibe el aviso. Inventario → Confirmar. Logística → Liberar a ruteo.
3. Logística → Rutas automáticas, eligiendo destino de retorno. El pedido pasa a Ruteado.
4. Logística → Listo para cargar → Material cargado. Supervisión → Autorizar salida.
5. Chofer → Iniciar ruta → sube una foto → Entrega completa. Logística recibe **"registrar retorno de unidad"**.
6. Logística → Panel → Registrar retorno. La unidad aparece disponible. Supervisión cierra el pedido.
