# Digipac · Matriz de roles y gobernanza de accesos

> **Vigente desde el 12/11/2026** (v1.0.0). Fuente única del backend: `Security/AppRoles.cs`,
> `Security/AppPolicies.cs`, `Security/ReadOnlyRoleFilter.cs` y `Security/RoleDataVisibility.cs`.
> Espejo en el frontend: `core/security/access.ts` y `core/interceptors/read-only.interceptor.ts`.
> Este documento está escrito para leerse solo (sin el código) y servir de base a manuales y reportes en PDF.
>
> Documentos relacionados: [FlujosCorporativos.md](FlujosCorporativos.md) ·
> [ArquitecturaFlujosYCasosDeUso.md](ArquitecturaFlujosYCasosDeUso.md) · [Pendientes.md](Pendientes.md).

## Índice

1. [Los cuatro niveles](#1-los-cuatro-niveles)
2. [Matriz por módulo](#2-matriz-por-módulo)
3. [Segregación de funciones por rol operativo](#3-segregación-de-funciones-por-rol-operativo)
4. [Cómo se hace cumplir (capas)](#4-cómo-se-hace-cumplir-capas)
5. [Diagramas](#5-diagramas)
6. [Casos de uso](#6-casos-de-uso)
7. [Excepciones permitidas a los roles de solo lectura](#7-excepciones-permitidas-a-los-roles-de-solo-lectura)
8. [Cambio de rol «Owner» → «Direction»](#8-cambio-de-rol-owner--direction)
9. [Pruebas que lo garantizan](#9-pruebas-que-lo-garantizan)

---

## 1. Los cuatro niveles

| Nivel | Nombre | Roles (identificador · etiqueta) | Qué puede hacer |
|---|---|---|---|
| 1 | **Control total** | `IT` · IT | Único rol con lectura, escritura, edición, eliminación y configuración técnica en **todos** los módulos, incluidos «Usuarios y roles» e «IT y mesa de ayuda». Única cuenta que administra usuarios (alta, rol, estatus, correo, sucursal, restablecer contraseña) y atiende la mesa de ayuda. |
| 2 | **Visibilidad ejecutiva** | `Administrator` · Administrador | Ve todos los módulos operativos y comerciales **y además** consulta «Usuarios y roles» e «IT y mesa de ayuda». Solo lectura, consulta y descarga de reportes PDF. No crea, edita ni elimina nada. |
| 2 | **Visibilidad ejecutiva** | `Direction` · Dirección | Ve todos los módulos operativos y comerciales. Solo lectura y reportes PDF. **No** entra (ni por ruta ni por menú) a «IT y mesa de ayuda» ni a «Usuarios y roles». |
| 3 | **Accesos operativos acotados** | `Sales` Ventas · `Inventory` Inventario · `Purchasing` Compras · `Warehouse` Almacén · `Logistics` Logística · `Supervisor` Supervisor · `Driver` Chofer | Cada rol trabaja solo en su módulo, en su sucursal y con los datos que necesita (ver §3). |

> Los **cuatro niveles** de la gobernanza son: (1) control total, (2a) visibilidad ejecutiva con módulos técnicos
> (Administrador), (2b) visibilidad ejecutiva sin módulos técnicos (Dirección) y (3) accesos operativos acotados.

Reglas transversales:

- Administración y Dirección pueden marcar sus avisos como leídos, levantar un ticket de soporte para sí mismos y
  descargar reportes PDF; nada de eso modifica registros operativos (§7).
- IT, Administración y Dirección tienen **vista global** (todas las sucursales). Los roles operativos ven solo su
  sucursal (`UserScope`).
- El rol viaja en el token. Si cambia en la base, la sesión se invalida en ≤ 30 s y el usuario vuelve a entrar.

---

## 2. Matriz por módulo

**Leyenda:** **C** = control (crear, editar, eliminar, configurar) · **O** = opera (las acciones de su función) ·
**L** = solo lectura · **R** = solo recepción física · **—** = sin acceso (ni ruta ni menú).

| Módulo (ruta) | IT | Administrador | Dirección | Ventas | Inventario | Compras | Almacén | Logística | Supervisor | Chofer |
|---|---|---|---|---|---|---|---|---|---|---|
| Ventas · captura y cobro (`/sales`) | C | L | L | O | — | — | — | — | — | — |
| Dashboard de ventas (`/sales-dashboard`) | C | L | L | L | — | — | — | — | — | — |
| Historial de ventas (`/sales-history`) | C | L | L | L | — | — | — | — | — | — |
| Órdenes (`/orders`) | C | L | L | O | O | — | O¹ | O | O | O² |
| Tablero logístico (`/logistics`) | C | L | L | — | L | — | L | L | L | — |
| Cargas (`/loads`) | C | L | L | — | — | — | L¹ | O | O | — |
| Rutas (`/routes`) | C | L | L | — | — | — | — | O | O | — |
| Seguimiento (`/tracking`) | C | L | L | — | — | — | — | L | L | L² |
| Vehículos (`/vehicles`) | C | L | L | — | — | — | — | O | — | — |
| Inventario (`/inventory`) | C | L | L | L³ | L | L | L | — | — | — |
| Compras (`/purchases`) | C | L | L | — | O | O | R⁴ | — | — | — |
| Listas de precios (`/price-lists`) | C | L | L | L | — | — | — | — | — | — |
| Almacenes y sucursales (`/warehouses`) | C | L | L | — | O | — | — | O | — | — |
| Usuarios y roles (`/users`) | C | L | — | — | — | — | — | — | — | — |
| IT y mesa de ayuda (`/it`) | C | L | — | — | — | — | — | — | — | — |
| Soporte técnico · mis tickets (`/support`) | C | O | O | O | O | O | O | O | O | O |
| Reportes PDF por área | ✓ | ✓ | ✓ (sin IT) | Ventas | Logística | Compras | Logística | Logística | Logística | — |

Notas: ¹ Almacén consulta las listas de surtido y carga y **solo avanza** las etapas «Preparar carga» y «Confirmar
carga en unidad»; no ve importes ni asigna cargas. ² El chofer ve solo las órdenes de **su** carga activa, sin
importes. ³ Ventas consulta disponibilidad por sucursal **sin** costo promedio, valor de inventario ni kárdex.
⁴ Almacén ve solo las compras aprobadas o recibidas, sin costos de proveedor ni precios unitarios, y su única
acción es recibir mercancía.

---

## 3. Segregación de funciones por rol operativo

| Rol | Puede | No puede | Dónde se aplica |
|---|---|---|---|
| **Almacén** | Ver en Órdenes las tareas de surtido y carga (etapas `Routed` y `ReadyToLoad`) y **avanzarlas** («Listo para cargar», «Material cargado»). Consultar Cargas y la ruta de cada carga. Recibir mercancía en Compras. Consultar Inventario. | Ver subtotal, IVA, total, pagado o cargo por zona de las órdenes. Sacar pedidos de ruta, devolver o cancelar. Asignar o cerrar cargas. Crear, convertir, autorizar o cancelar compras. Ver costos de proveedor o precios unitarios. Ver el tablero o el reporte de compras (montos). | `WorkflowDefinitions.SupportDepartments` + `CanExecute`, `RoleDataVisibility`, `LoadsController.Operators`, `PurchasesController.Requesters/Approvers/DashboardViewers` |
| **Ventas** | Capturar ventas y abonos. Consultar Listas de precios (tabuladores) y cotizar. Consultar Inventario (disponibilidad por sucursal). | Crear o editar listas de precios. Ajustar existencias, cargar catálogos o editar materiales. Ver costos, valor de inventario o kárdex. | `AppPolicies.PriceListRead/PriceListWrite`, `InventoryRead/InventoryWrite`, `RoleDataVisibility.HidesInventoryCosts` |
| **Chofer** | Ver en Órdenes y Seguimiento solo las órdenes de la carga activa que tiene asignada; iniciar ruta, subir evidencia y registrar la entrega. | Ver el historial global, cargas sin chofer o de otros choferes, ni importes de ninguna orden. | `WorkflowService.GetInboxAsync/GetDetailAsync`, `OrdersController.GetById`, `RoleDataVisibility` |
| **Inventario** | Validar existencias en Órdenes, solicitar compras y recibirlas, aprobar traspasos, mantener almacenes. | Ajustes, altas y cargas masivas de inventario (solo IT). | `AppPolicies.InventoryWrite` |
| **Compras** | Solicitudes, proveedor, conversión, aprobación y cancelación de compras. | Ajustes de inventario. | `PurchasesController.Approvers` |
| **Logística / Supervisor** | Su flujo de órdenes, ruteo, cargas y seguimiento (vehículos solo Logística). | Acciones en masa (solo IT). | `LoadsController.Operators`, `AppPolicies.CanPlanRoutes` |

---

## 4. Cómo se hace cumplir (capas)

| Capa | Qué hace | Archivo |
|---|---|---|
| 1 · Filtro global de la API | Cualquier POST/PUT/PATCH/DELETE de Administración o Dirección responde **403 `auth.read_only_role`**, sin importar qué roles liste el endpoint. Solo se exceptúan los endpoints marcados con `[AllowReadOnlyRoles]` (§7). | `Security/ReadOnlyRoleFilter.cs` (registrado en `Program.cs`) |
| 2 · Políticas y `[Authorize]` | Las políticas de escritura (`InventoryWrite`, `PriceListWrite`, `WorkflowBulkActions`, `ItSupportManage`, administración de usuarios) contienen **solo IT**. Las listas de escritura de cada controlador ya no incluyen a Administración ni a Dirección. | `Security/AppPolicies.cs`, controladores |
| 3 · Reglas de servicio | El flujo de órdenes no deja actuar a Administración ni a Dirección (`CanAct`), Almacén solo avanza (`CanExecute`), el chofer solo trabaja su carga, la mesa de ayuda la atiende solo IT y solo IT administra cuentas (`RoleHierarchy`). | `Workflow/WorkflowDefinitions.cs`, `Workflow/WorkflowService.cs`, `Services/TicketService.cs`, `Security/RoleHierarchy.cs` |
| 4 · Recorte de datos | Las respuestas se recortan en el servidor: importes en 0 para Almacén y Chofer, costos de compra en 0 y solo la acción «recibir» para Almacén, costos de inventario en 0 y kárdex bloqueado para Ventas, compras sin acciones para Administración y Dirección. | `Security/RoleDataVisibility.cs` |
| 5 · Interceptor del navegador | Si Administración o Dirección intentan una mutación, la petición no sale del navegador y se muestra el mismo mensaje 403. | `core/interceptors/read-only.interceptor.ts` |
| 6 · Interfaz | Guardas de ruta y menú (`moduleRoles`, `canAccess`), aviso «Modo consulta» y botones de crear, editar o borrar ocultos (`canWrite`); columnas de costo ocultas para Almacén y Ventas. | `core/security/access.ts`, páginas |

---

## 5. Diagramas

### 5.1 Niveles de la gobernanza

```mermaid
flowchart TB
    subgraph N1["Nivel 1 · Control total"]
        IT["IT<br/>lee · crea · edita · elimina · configura<br/>todos los módulos"]
    end
    subgraph N2["Nivel 2 · Visibilidad ejecutiva (solo lectura + PDF)"]
        ADM["Administrador<br/>todos los módulos, incluidos<br/>Usuarios e IT (lectura)"]
        DIR["Dirección<br/>módulos operativos y comerciales<br/>sin Usuarios ni IT"]
    end
    subgraph N3["Nivel 3 · Accesos operativos acotados"]
        VEN["Ventas<br/>+ Precios e Inventario (lectura, sin costos)"]
        ALM["Almacén<br/>surtido/carga · recepción de compras<br/>sin importes ni costos"]
        CHO["Chofer<br/>solo su carga activa, sin importes"]
        OTR["Inventario · Compras · Logística · Supervisor<br/>su flujo y su sucursal"]
    end
    IT -->|administra cuentas y configura| N2
    IT -->|administra cuentas y configura| N3
    N2 -.->|consulta y descarga PDF| N3
```

### 5.2 Qué pasa con una petición

```mermaid
flowchart TD
    A[Petición a la API] --> B{¿Tiene sesión?}
    B -- No --> B1["401 · o endpoint anónimo: login, recuperación, portal"]
    B -- Sí --> C{¿Método GET/HEAD?}
    C -- Sí --> E
    C -- No --> D{¿Rol Administrador o Dirección?}
    D -- No --> E{"¿El rol cumple la política o el Authorize?"}
    D -- Sí --> D1{"¿Endpoint con AllowReadOnlyRoles?"}
    D1 -- No --> X["403 auth.read_only_role<br/>visibilidad ejecutiva: solo lectura"]
    D1 -- Sí --> E
    E -- No --> Y["403 auth.forbidden"]
    E -- Sí --> F["Reglas de servicio<br/>CanAct · CanExecute · carga del chofer · soporte IT"]
    F -- Rechaza --> Z["403 workflow.* o ticket.forbidden"]
    F -- Acepta --> G[RoleDataVisibility recorta importes y costos]
    G --> H[200 respuesta]
```

### 5.3 Administración o Dirección intenta editar

```mermaid
sequenceDiagram
    actor D as Dirección
    participant UI as Digipac (Angular)
    participant INT as readOnlyInterceptor
    participant API as API · ReadOnlyRoleFilter
    D->>UI: Abre Listas de precios
    UI->>API: GET /api/price-lists
    API-->>UI: 200 listas (lectura)
    Note over UI: Banner «Modo consulta» y botones de alta/edición ocultos
    D->>UI: (si forzara un guardado)
    UI->>INT: PUT /api/price-lists/7
    INT-->>UI: 403 auth.read_only_role (no sale del navegador)
    Note over API: Aunque llegara (otro cliente, Postman), el filtro global responde 403 igual
```

### 5.4 Almacén en el flujo de órdenes

```mermaid
stateDiagram-v2
    direction LR
    PendingRouting --> Routed: Logística asigna carga
    Routed --> ReadyToLoad: Almacén o Logística · «Listo para cargar»
    ReadyToLoad --> Loaded: Almacén o Logística · «Material cargado»
    Loaded --> SupervisorValidated: Supervisor autoriza salida
    Routed --> PendingRouting: Solo Logística · «Sacar de la ruta»
    ReadyToLoad --> PendingRouting: Solo Logística · «Sacar de la ruta»
```

### 5.5 Almacén en Compras

```mermaid
flowchart LR
    S[Solicitud SOL-…<br/>Compras · Inventario · IT] --> C[Orden OC-… pendiente<br/>Compras · IT]
    C --> A[Aprobada<br/>Compras · IT]
    A --> R[Recepción física<br/>Almacén · Inventario · IT]
    R --> P[Parcialmente recibida] --> R
    R --> F[Recibida]
    classDef wh fill:#e8f4ff,stroke:#0272ea
    class R,P,F wh
```

Almacén solo ve los estados resaltados (aprobada, parcialmente recibida y recibida), sin importes.

---

## 6. Casos de uso

### CU-24 · Dirección revisa la operación sin poder modificarla
- **Actor:** Dirección. **Precondición:** sesión activa.
- **Flujo:** entra al panel → ve las tarjetas de todos los módulos operativos y comerciales (sin «IT y mesa de
  ayuda» ni «Usuarios y roles») → abre Ventas, Órdenes, Inventario o Compras → consulta y descarga el reporte PDF.
- **Alternativas:** escribe `/users` o `/it` en la barra → vuelve al panel. Intenta guardar algo (otro cliente) →
  403 `auth.read_only_role`.
- **Prueba:** `ReadOnlyRoleFilterTests`, `RbacPolicyTests`, `access.spec.ts`, `read-only.interceptor.spec.ts`.

### CU-25 · Administración audita usuarios y la mesa de ayuda
- **Actor:** Administrador. **Flujo:** abre «Usuarios y roles» y «IT y mesa de ayuda» → ve el listado de cuentas,
  el tablero de tickets y el diagnóstico → no ve botones de alta, cambio de rol, activación, restablecimiento,
  asignación ni avance de tickets.
- **Alternativas:** cualquier intento de mutación → 403. Puede levantar su propio ticket en «Soporte técnico».
- **Prueba:** `RbacPolicyTests.Role_matrix`, `TicketServiceTests`, `Only_IT_manages_accounts`.

### CU-26 · IT administra cuentas y roles
- **Actor:** IT. **Flujo:** «Usuarios y roles» → alta, cambio de rol (incluido Dirección), correo, sucursal,
  activación y enlace de restablecimiento.
- **Alternativas:** no puede quitar el rol ni desactivar la última cuenta IT activa (409 `users.last_it`); no puede
  modificar su propio rol.
- **Prueba:** `RbacPolicyTests.Only_IT_manages_accounts`, `IT_has_every_policy`.

### CU-27 · Almacén surte y confirma la carga
- **Actor:** Almacén. **Flujo:** «Órdenes» → bandeja con las tareas «Preparar carga» y «Confirmar carga en unidad» →
  abre la orden (sin importes) → «Listo para cargar» → «Material cargado · enviar a Supervisión». En «Cargas»
  consulta la lista de carga y la ruta.
- **Alternativas:** «Sacar de la ruta» → 403 `workflow.action_not_allowed_for_role`; asignar una carga → 403.
- **Prueba:** `WorkflowRoleGovernanceTests` (Almacén ve y avanza; no saca de ruta; importes en 0).

### CU-28 · Almacén recibe una compra
- **Actor:** Almacén. **Flujo:** «Compras» → solo las órdenes aprobadas o en recepción → «Recibir» por línea.
- **Alternativas:** no ve importes, costos ni precios unitarios; no ve solicitudes ni órdenes por autorizar (404);
  no ve el tablero ni el reporte de compras (403).
- **Prueba:** `RoleDataVisibilityTests`.

### CU-29 · Ventas consulta tabuladores y existencias
- **Actor:** Ventas. **Flujo:** «Listas de precios» → consulta listas y cotiza un material para una sucursal, cliente
  y cantidad. «Inventario» → disponibilidad por sucursal.
- **Alternativas:** no ve botones de alta, importación ni edición de listas; no ve costo promedio, valor de
  inventario ni kárdex (403 `inventory.kardex_forbidden`).
- **Prueba:** `RbacPolicyTests.Role_matrix`, `RoleDataVisibilityTests`, `access.spec.ts`.

### CU-30 · El chofer trabaja solo su carga
- **Actor:** Chofer. **Flujo:** «Órdenes» → solo las órdenes de su carga activa → inicia ruta, sube evidencia y
  registra la entrega.
- **Alternativas:** una orden de otra carga o de una carga sin chofer → 404 (no se revela que existe); importes en 0.
- **Prueba:** `WorkflowRoleGovernanceTests.Driver_only_sees_the_orders_of_their_own_active_load`.

---

## 7. Excepciones permitidas a los roles de solo lectura

Lista cerrada; una prueba (`Only_the_documented_endpoints_are_open_to_read_only_roles`) falla si alguien agrega otra
sin actualizarla.

| Endpoint | Por qué no es una mutación operativa |
|---|---|
| `POST /api/notifications/{id}/read`, `/dismiss`, `/read-all` | Marca o descarta los avisos propios. |
| `POST /api/tickets` | Reportar un problema a IT (solicitud personal). |
| `POST /api/sales/availability` | Consulta de disponibilidad que viaja por POST. |
| `POST /api/zones/quote` | Cotización de zona que viaja por POST. |
| `POST /api/Auth/*`, `POST /api/diagnostics/errors` | Sesión y reporte automático de errores; son anónimos. |

---

## 8. Cambio de rol «Owner» → «Direction»

- El identificador de Dirección pasó de `Owner` a `Direction`. La migración `20261112090000_RenameOwnerRoleToDirection`
  (se aplica sola al arrancar la API) actualiza `AUTHUSERS.Role` y `WORKFLOWNOTIFICATIONS.Department`.
- La bitácora de auditoría conserva el valor histórico `Owner`.
- Quien tenía sesión abierta como `Owner` la pierde en ≤ 30 s y vuelve a iniciar sesión.
- El usuario IT inicial (`Data/DatabaseInitializer.cs`) se crea si no hay **ningún IT activo**; un Administrador o
  Dirección ya no evita su creación, porque no pueden administrar cuentas.

---

## 9. Pruebas que lo garantizan

| Suite | Qué valida |
|---|---|
| `RoleGovernanceTests.cs` → `ReadOnlyRoleFilterTests` | Administración y Dirección no pueden hacer POST/PUT/PATCH/DELETE; GET, IT y roles operativos pasan; lista cerrada de excepciones. |
| `RoleGovernanceTests.cs` → `RoleDataVisibilityTests` | Almacén sin costos y solo «recibir»; Almacén y Chofer sin importes; Ventas sin costos de inventario. |
| `RoleGovernanceTests.cs` → `WorkflowRoleGovernanceTests` | Administración y Dirección ven todo y no actúan; Almacén ve y avanza surtido/carga sin poder sacar de ruta; el chofer solo su carga. |
| `SecurityAndNotificationsTests.cs` → `RbacPolicyTests` | Matriz de políticas, IT con todas, escritura exclusiva de IT, solo IT administra cuentas. |
| `WorkflowStateMachineTests.cs` → `WorkflowBulkActionsTests` | Acciones en masa solo para IT. |
| `access.spec.ts` | Matriz del frontend de los 4 niveles por rol. |
| `read-only.interceptor.spec.ts` | El navegador bloquea las mutaciones de Administración y Dirección. |
| `warehouses-page.spec.ts` | Dirección y Administración no ven botones de alta ni edición. |
