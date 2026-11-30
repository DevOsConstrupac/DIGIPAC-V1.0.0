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

### 2.1 Rol Contabilidad (`Accounting`, 17/11/2026)

Rol operativo nuevo con **alcance global de sucursales** (`AppRoles.GlobalScope`: no requiere almacén asignado,
como IT, Administración y Dirección). Detalle del módulo en [Contabilidad.md](Contabilidad.md).

| Función (`/accounting` y API) | Política | IT | Administrador | Dirección | Contabilidad | Ventas | Resto |
|---|---|---|---|---|---|---|---|
| Monitor fiscal, cortes, pólizas, reporte fiscal | `AccountingModule` | C | L | L | O | — | — |
| Timbrar, cancelar CFDI, cerrar corte, perfil fiscal de clientes | `AccountingWrite` | C | — | — | O | — | — |
| Evaluar crédito (buró) | `CreditEvaluation` | C | L | L | O | O | — |
| Abonos a CxC y emisión de REP | `ReceivablesWrite` | C | — | — | O | O | — |
| XML/PDF de CFDI, ticket, cartera y clientes fiscales | `FiscalDocuments` | C | L | L | O | L | — |
| Registrar ventas (`/sales`) | `SalesModule` | C | L | L | — | O | — |

---

### 2.2 Área comercial e inventario (17/11/2026, ver [Comercial.md](Comercial.md))

| Política | Roles | Uso |
|---|---|---|
| `MaterialCatalogWrite` | IT, Inventario | Alta, edición, obsoleto, carga masiva y baja masiva del catálogo de materiales. Las existencias siguen en `InventoryWrite` (solo IT). |
| `InventoryAudit` | IT, Administración, Dirección, Inventario | Auditoría de inventario y su exportación. |
| `OfficeSuppliesRead` / `OfficeSuppliesWrite` | Lectura: supervisión + Inventario, Compras, Almacén · Escritura: IT, Inventario, Compras | Insumos de oficina. |
| `CustomersRead` / `CustomersWrite` | Lectura: supervisión + Ventas, Contabilidad, Logística, Compras · Escritura: IT, Ventas, Contabilidad | Catálogo de clientes, reclasificación, buró y solicitud de línea. |
| `BranchManagement` | IT, Administración, Dirección | Módulo de Sucursales: alta, configuración y contexto de trabajo. Administración y Dirección pueden crear y editar sucursales (excepción documentada). |
| `SalesReturns` | IT, Ventas, Contabilidad | Devoluciones con nota de crédito y reembolso, dentro de la sucursal del usuario. |
| `CreditLineApproval` | **Administración, Dirección** | Autorizar/rechazar líneas de crédito pendientes. Única política sin IT; nadie autoriza su propia solicitud. |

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
| `POST /api/branches`, `PUT /api/branches/{id}` | Crear y configurar sucursales es función de IT, Administración y Dirección (dueño). |
| `POST /api/credit-lines/{id}/approve`, `/reject` | Autorizar o rechazar líneas de crédito es función exclusiva de Administración y Dirección (política `CreditLineApproval`, IT excluido). |
| `POST /api/payables/invoices/{id}/authorize`, `/reject` | Autorizar o rechazar facturas de proveedor de excepción (captura manual o diferencia del match de tres vías) es función exclusiva de Administración y Dirección (`PayablesApproval`, IT excluido). 1.2.0. |
| `POST /api/expenses/{id}/approve`, `/reject` | Los gastos por encima de `Expenses:DirectionThresholdMxn` solo los aprueba Dirección o Administración; los demás, el gerente del departamento o un Supervisor. 1.2.0. |
| `POST /api/cash-shifts/{id}/approve` | Aprobar una diferencia de caja fuera de umbral (Supervisor, Dirección o Administración; nunca el propio cajero). 1.2.0. |
| `POST /api/supplier-returns/{id}/approve` | Segunda autorización de una devolución a proveedor (Compras, Supervisor, Dirección o Administración; nunca quien la capturó). 1.2.0. |
| `POST /api/Auth/*`, `POST /api/diagnostics/errors` | Sesión y reporte automático de errores; son anónimos. |
| `POST /api/Auth/refresh`, `POST /api/Auth/logout` | Renovar o cerrar la **propia** sesión (con token); no modifica registros operativos. 1.2.0 · 021. |
| `POST /api/time-clock/heartbeat` | Latido del reloj checador: registra la actividad **propia**. 1.2.0 · 021. |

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

## 10. Aislamiento por sucursal y contexto de trabajo (18/11/2026)

- Los roles de sucursal (Ventas, Inventario, Compras, Almacén, Logística, Supervisor, Chofer) solo ven y operan su
  sucursal: ventas, cotizaciones, devoluciones, caja, inventario, compras (por almacén destino), traspasos (origen o
  destino), ruteo (pedidos, salida y regreso), analítica de ventas y reportes ejecutivos.
- Los roles globales (IT, Administración, Dirección y Contabilidad) ven todo, o eligen una **sucursal de trabajo** en
  `/branches`; el front envía `X-Branch-Context` y la API (`UserScope`) los trata exactamente como a un usuario de esa
  sucursal. Un rol de sucursal que envíe el encabezado lo ignora la API; uno inexistente responde 400.


## Inventario ampliado (1.1.0 Beta)

| Acción | IT | Inventario | Almacén | Admin / Dirección | Encargado de departamento (cualquier rol) |
|---|---|---|---|---|---|
| Prefijo de folio del almacén | ✔ | ✔ | — | consulta | — |
| Apartados: separar, listo para revisión, contar, reubicar | ✔ | ✔ | ✔ | consulta | — |
| Traspasos: solicitar, despachar, confirmar entrada | ✔ | ✔ | ✔ | consulta | — |
| Traspasos: aprobar (origen) y cancelar | ✔ | ✔ | — | consulta | — |
| Departamentos: alta, encargado, revisión manual | ✔ | ✔ | — | consulta | — |
| Insumos del departamento: consumo, niveles, pedir resurtido | ✔ | ✔ | consumo y pedido | consulta | ✔ (solo los suyos, en **Mis insumos**) |
| Solicitudes de insumos: aprobar, rechazar, surtir | ✔ | ✔ | ✔ | — | cancelar las suyas |
| Auditorías: programar, cerrar (ajustes con cuatro ojos), cancelar | ✔ | ✔ | — | consulta | — |
| Auditorías: iniciar conteo, capturar conteo y hallazgo, enviar a revisión | ✔ | ✔ | ✔ | consulta | — |
| Hallazgos: reporte y Excel | ✔ | ✔ | ✔ | ✔ | — |
| Hallazgos: captura manual / seguimiento y resolución | ✔ / ✔ | ✔ / ✔ | ✔ / — | consulta | — |

Todo con alcance por sucursal: un usuario de sucursal opera su sucursal y el almacén principal de ésta.

## Logística avanzada (1.1.0 Beta, scripts 012–015)

| Acción | IT | Logística | Supervisor | Almacén | Chofer | Ventas | Admin / Dirección |
|---|---|---|---|---|---|---|---|
| Consolidados (`/api/logistics/consolidations`): consultar y ver sugerencias | ✔ | ✔ | ✔ | ✔ | — | — | consulta |
| Consolidados: crear, aplicar sugerencias, quitar pedido, cancelar | ✔ | ✔ | ✔ | — | — | — | — |
| Rutas extraordinarias / urgentes: solicitar | ✔ | ✔ | ✔ | ✔ | — | — | — |
| Rutas extraordinarias / urgentes: aprobar o rechazar (**nunca quien la solicitó**) | — | ✔ | ✔ | — | — | — | — |
| Rutas extraordinarias: consultar, línea de tiempo y reporte por motivo y km | ✔ | ✔ | ✔ | ✔ | — | — | consulta |
| Evidencia fotográfica: subir foto de entrega | ✔ | ✔ | ✔ | — | ✔ (solo su carga) | ✔ | — |
| Evidencia fotográfica: ver y descargar | ✔ | ✔ | ✔ | — | ✔ (solo su carga) | ✔ | consulta |
| Autorizar entrega **sin foto** (levanta incidencia `INC`) | — | — | ✔ | — | — | — | — |
| Retorno de unidad: lista de verificación y registro con GPS en rango | ✔ | ✔ | ✔ | — | — | — | — |
| Retorno **sin GPS válido o fuera de rango** (motivo obligatorio, levanta incidencia `INC`) | — | — | ✔ | — | — | — | — |
| Incidencias de logística (`/api/logistics/incidents`): consultar | ✔ | ✔ | ✔ | ✔ | — | — | consulta |
| Incidencias: resolver con notas (**nunca quien la levantó**) | — | ✔ | ✔ | — | — | — | — |
| Venta «recoge en sucursal» (exenta de foto) | ✔ | — | — | — | — | ✔ | — |

Reglas que aplica el servidor:
- **Cuatro ojos**: `extraordinary.four_eyes` (la ruta la aprueba otra persona) e `incident.four_eyes` (la incidencia la
  resuelve otra persona). IT no aprueba rutas ni resuelve incidencias: solo Supervisor y Logística
  (`ExtraordinaryRoutesController.Approvers`).
- **Salida**: una ruta extraordinaria no aprobada no pasa a «En ruta» (`extraordinary.approval_required`); la urgente sí
  sale y queda pendiente de aprobación posterior.
- **Entrega**: completa, parcial o en masa sin foto «Entrega» de la etapa responde `workflow.evidence_required`, salvo
  recogida en sucursal o autorización del supervisor (`DeliveryEvidencePolicy`).
- **Retorno**: `load.return_stops_unconfirmed`, `load.return_undelivered_required`, `load.return_gps_required`,
  `load.return_out_of_range` y `load.return_override_role` (`LoadReturnService`). Límites: lectura ≤ 10 min,
  precisión ±100 m, distancia ≤ 300 m.
- Administración y Dirección siguen en solo lectura (filtro global `auth.read_only_role`).

Pruebas: `ConsolidationTests`, `ExtraordinaryRouteTests`, `DeliveryEvidenceTests`, `LoadReturnTests` (backend);
`consolidation-panel`, `extraordinary-routes-panel`, `incidents-panel`, `delivery-evidence` y `orders-panel-return`
(frontend); prueba integral 45/45 en `DIGIPAC_PRUEBA` (25/11/2026).

## Compras, proveedores, cuentas por pagar, tesorería, caja y devoluciones (1.2.0 Beta, scripts 016–020)

Políticas nuevas en `Security/AppPolicies.cs` (el frontend las replica en `core/security/access.ts`). «Supervisión» =
IT, Administración y Dirección (`AppRoles.Oversight`); Administración y Dirección siguen en **solo lectura** salvo las
excepciones de §7.

| Política | Roles | Qué permite |
|---|---|---|
| `PayablesRead` | Supervisión, Contabilidad, Compras | Facturas de proveedor, pagos, antigüedad (y su Excel) y recepciones por facturar. Compras, solo su sucursal. |
| `PayablesWrite` | IT, Contabilidad | Registrar y cancelar facturas de proveedor y pagos. |
| `PayablesApproval` | **Solo** Administración y Dirección | Autorizar o rechazar facturas de excepción (captura manual, diferencia del match de 3 vías). |
| `TreasuryRead` | Supervisión, Contabilidad | Cuentas de tesorería, libro de movimientos y saldos. |
| `TreasuryWrite` | IT, Contabilidad | Alta y edición de cuentas, depósitos y retiros, traspasos, reposición de caja chica y reversas. |
| `ExpensesRead` | Supervisión, Contabilidad, Supervisor | Gastos y comprobantes; también gastos y cortes en el tablero de la Etapa 6. |
| `ExpensesWrite` | IT, Contabilidad | Capturar, adjuntar comprobante, enviar, pagar y cancelar gastos; categorías. |
| `CashShiftRead` | Supervisión, Supervisor, Contabilidad, Ventas | Turnos de caja (el cajero ve solo los suyos). |
| `CashShiftOperate` | IT, Ventas, Contabilidad, Supervisor | Abrir el turno propio, ingresos y retiros, arqueo y cierre. |
| `SupplierReturnsRead` | Supervisión, Compras, Inventario, Almacén, Contabilidad, Supervisor | Devoluciones a proveedor, recepciones devolvibles y cuarentena. |
| `SupplierReturnsWrite` | IT, Compras, Inventario, Almacén | Capturar y cancelar devoluciones a proveedor. |
| `QuarantineWrite` | IT, Inventario, Almacén | Resolver la cuarentena: regresar a existencia, dar de baja o devolver al proveedor. |
| `PurchasingReports` | Supervisión, Contabilidad, Compras, Supervisor | Tablero y reportes de Compras y Tesorería (Etapa 6). |

### Matriz de acciones

| Acción | IT | Admin / Dirección | Contabilidad | Compras | Inventario | Almacén | Supervisor | Ventas |
|---|---|---|---|---|---|---|---|---|
| Proveedores: listado | ✔ | consulta | ✔ | ✔ | ✔ | ✔ | — | ✔ |
| Proveedores: ficha con crédito y banco enmascarado | ✔ | consulta | ✔ | ✔ | ✔ | — | — | — |
| Proveedores: alta, edición, baja y reactivación (016) | ✔ | — | — | ✔ | — | — | — | — |
| Compras: solicitar / convertir y aprobar OC | ✔ / ✔ | consulta | — | ✔ / ✔ | ✔ / — | — | — | — |
| Recibir mercancía (documento `REC`) | ✔ | — | — | — | ✔ | ✔ (sin costos) | — | — |
| Capturar costo real o tipo de cambio en la recepción | ✔ | — | — | — | ✔ | — (`purchase.cost_capture_forbidden`) | — | — |
| CxP: facturas, pagos y antigüedad (017) | ✔ | consulta | ✔ | consulta (su sucursal) | — | — | — | — |
| CxP: autorizar o rechazar factura de excepción | — | ✔ | — | — | — | — | — | — |
| Tesorería: cuentas, libro y saldos (018) | ✔ | consulta | ✔ | — | — | — | — | — |
| Tesorería: movimientos, traspasos, reposición, reversas | ✔ | — | ✔ | — | — | — | — | — |
| Gastos: capturar, enviar, pagar, cancelar | ✔ | — | ✔ | — | — | — | — | — |
| Gastos: aprobar hasta el umbral | — | ✔ | — | — | — | — | ✔ | — |
| Gastos: aprobar por encima del umbral | — | ✔ | — | — | — | — | — | — |
| Caja: abrir turno propio, movimientos, arqueo y cierre (019) | ✔ | — | ✔ | — | — | — | ✔ | ✔ |
| Caja: ver todos los turnos de la sucursal | ✔ | consulta | ✔ | — | — | — | ✔ | solo los suyos |
| Caja: aprobar diferencia fuera de umbral | ✔ | ✔ | — | — | — | — | ✔ | — |
| Devolución a proveedor: capturar o cancelar (020) | ✔ | — | — | ✔ | ✔ | ✔ | — | — |
| Devolución a proveedor: autorizar (segunda firma) | ✔ | ✔ | — | ✔ | — | — | ✔ | — |
| Devolución a proveedor: aplicar saldo a factura o reembolso | ✔ | — | ✔ | — | — | — | — | — |
| Cuarentena: consultar / resolver | ✔ / ✔ | consulta | consulta | consulta | ✔ / ✔ | ✔ / ✔ | consulta | — |
| Tablero de Compras y Tesorería: compras, proveedores, variación de costos (Etapa 6) | ✔ | ✔ | ✔ | ✔ (su sucursal) | — | — | ✔ (su sucursal) | — |
| Tablero: bloque de tesorería, gastos y cortes de caja | ✔ | ✔ | ✔ | — | — | — | ✔ (su sucursal) | — |

En los reportes, IT, Administración, Dirección y Contabilidad eligen la sucursal (o ven todas). Compras y Supervisor ven
solo la suya; pedir otra responde 403 `scope.foreign_warehouse`.

### Reglas que aplica el servidor

- **016 · Proveedores y recepción**: el RFC (formato SAT) y la CLABE (dígito verificador) se validan; la cuenta bancaria
  se guarda completa, se muestra enmascarada y se oculta en la bitácora (`AuditInterceptor`). Cada recepción crea un
  documento `{PREFIJO}-REC-000001` con sus partidas, que es también el historial de costos. Si el costo real difiere más
  de `Purchasing:CostVarianceTolerancePercent` (5 %) del de la OC, se exige un motivo de al menos 10 caracteres
  (`purchase.cost_variance_reason_required`). Póliza de provisión: Dr 115.01 / Cr 201.02.
- **017 · Cuentas por pagar**: el XML CFDI es obligatorio y se valida contra el RFC del proveedor y de la empresa. Se
  permite la captura manual con justificación, pero queda `PendingAuthorization` hasta que la autoriza Dirección o
  Administración (Contabilidad no: 403). Match de 3 vías OC–recepción–factura con tolerancia
  `Payables:MatchTolerancePercent` / `MatchToleranceAmount` (1 % / $1). Una diferencia mayor también pide
  autorización. Al facturar se reclasifica 201.02 → 201.01. Los pagos no pueden exceder el saldo.
- **018 · Tesorería y gastos**: el libro de tesorería es inmutable; las correcciones se hacen con reversa y solo una
  vez por movimiento. Un retiro no puede dejar la cuenta en negativo. Para enviar un gasto se exige un comprobante (CFDI
  o foto del ticket, `expenses.voucher_required`), y la misma foto no sirve para otro gasto. Nadie aprueba un gasto que
  capturó o envió (`expenses.self_approval`). Por encima de `Expenses:DirectionThresholdMxn` (5,000) aprueban solo
  Dirección o Administración (`expenses.direction_required`); por debajo, también el gerente del departamento o un
  Supervisor.
- **019 · Caja por turno**: un turno abierto por cajero (`UX_CORTECAJA_CashierOpen`), con fondo inicial propio. El arqueo
  es ciego y por denominación. Si la diferencia en efectivo, tarjeta o transferencia supera
  `CashRegister:DifferenceThresholdMxn` (200), se exige motivo (`cash.difference_reason_required`) y el turno queda
  `PendingApproval` hasta que lo aprueba un Supervisor, Dirección o Administración, nunca el propio cajero
  (`cash.self_approval`). `CashRegister:RequireOpenShift=false`: los cortes por sucursal y día siguen funcionando.
- **020 · Devoluciones y cuarentena**: solo se devuelve material de recepciones **facturadas** en MXN
  (`supplier_return.receipt_not_invoiced`), y como máximo lo aceptado no devuelto, limitado por la existencia libre. Doble
  autorización: quien captura no autoriza (`supplier_return.self_approval`). Al autorizar sale del kárdex (movimiento
  `SupplierReturn`), con póliza Dr 201.01 / Cr 115.01. El saldo a favor lo aplica solo Contabilidad
  (`supplier_return.not_settler`): a una factura abierta del mismo proveedor, en cuyo caso la nota de crédito baja la
  factura **con el IVA** a la tasa de la factura de origen, o como reembolso a una cuenta de tesorería MXN (Dr banco /
  Cr 201.01), solo si la factura de origen ya está pagada. En devoluciones de cliente, el material dañado va a cuarentena
  y no a existencia. Por encima de `Returns:ApprovalThresholdMxn` (3,000) las autoriza solo Contabilidad, IT, Supervisor,
  Dirección o Administración. El reembolso en efectivo no puede superar el efectivo del turno abierto.
- **Etapa 6 · Reportes**: son de solo lectura. Un periodo con la fecha inicial posterior a la final responde 400
  `reports.invalid_range`. Por omisión, del día 1 del mes a hoy. Importes en MXN, salvo el saldo de cuentas en USD.

Pruebas: `ProcurementReceiptTests`, `PayablesTests`, `TreasuryTests`, `CashShiftTests`, `SupplierReturnTests`,
`PurchasingReportsTests` y `RoleGovernanceTests` (lista cerrada de §7) en el backend; `suppliers-panel`,
`payables-page`, `treasury-page`, `cash-register-page`, `supplier-returns-page`, `purchasing-reports-page` y
`access.spec.ts` en el frontend. Prueba integral 57/57 en `DIGIPAC_PRUEBA` (29/11/2026).

## Sesión y reloj checador (1.2.0 Beta, script 021)

| Política / acceso | Roles | Alcance |
|---|---|---|
| Iniciar, renovar y cerrar la propia sesión (`/api/auth/login`, `/refresh`, `/logout`) | Todos | Solo la sesión del token. Refresh exige la sesión abierta (`auth.session_ended`) y dentro del límite de jornada (`auth.session_limit`); revalida cuenta activa. |
| Latido y «Mi jornada» (`POST /api/time-clock/heartbeat`, `GET /api/time-clock/me`) | Todos (`[Authorize]`, incluidos Administración y Dirección) | Solo lo propio. |
| Contador de la barra superior (`GET /api/time-clock/current`) | Todos | Solo lo propio: tiempo activo acumulado hoy y estado (Activo / Inactivo / Pausado). |
| `TimeClockReports` · **chequeo de jornada completo**: detalle por usuario y día, periodos, sesiones y Excel (`GET /api/time-clock/report`, `/report/export`, `/sessions`) | **IT y Administración** (desde el script 022; antes también Dirección y Supervisor) | Todas las sucursales o la del contexto de trabajo. Dirección y Supervisor reciben 403. |
| **KPIs por área** para RH y gerencia (`GET /api/time-clock/kpis`) | IT, Administración y Dirección; Supervisor; encargado de cualquier departamento (cualquier rol) | IT, Administración y Dirección: todas las sucursales (o la del contexto). Supervisor: solo su sucursal (`scope.foreign_warehouse`). Encargado: solo los integrantes de los departamentos a su cargo (`timeclock.foreign_department` si pide otro). Los demás: 403 `timeclock.kpis_forbidden`. |
| Asignar el área (departamento) de un usuario (`PUT /api/users/{id}/department`) | IT (`CanCreateUsers`) | Departamento activo de la misma sucursal del usuario (`users.invalid_department`). Administración y Dirección lo ven, pero no lo cambian (solo lectura). |
| `GET /api/health` | Anónimo | Solo «API y base arriba»; sin datos. |

Reglas que aplica el servidor:
- Un solo periodo abierto por usuario (`UX_RELOJCHECADOR_UserOpen`), aunque tenga varias pestañas o equipos.
- La sucursal del periodo es la asignada al usuario al checar la entrada. Los roles globales sin sucursal quedan como «Sin sucursal» y solo los ven IT, Administración y Dirección.
- Activo = intervalo entre actividades de hasta `TimeClock:IdleThresholdMinutes` (5). Inactivo = el intervalo completo si lo supera.
- Sin actividad por `TimeClock:AutoClockOutMinutes` (120) el periodo se cierra con salida = última actividad.
- Periodo de hasta 93 días (`timeclock.range_too_long`); una fecha inicial posterior a la final responde 400 `timeclock.invalid_range`.
- Nadie puede editar ni borrar periodos desde la API: no hay endpoints de escritura salvo el latido propio, la entrada al iniciar sesión y la salida al cerrarla.

- RH: no existe un rol de RH. Mientras no se cree, Administración cumple esa función (chequeo completo, solo lectura).
- Área = departamento asignado al usuario (`AUTHUSERS.DepartmentId`, script 022). Sin departamento, el usuario se agrupa
  como «Sin departamento» y solo lo ven IT, Administración, Dirección y la supervisión de su sucursal.

Pruebas: `TimeClockTests`, `TimeClockInsightsTests` y `RoleGovernanceTests` en el backend; `session-keeper.spec.ts`,
`time-clock-page.spec.ts` y `work-clock.spec.ts` en el frontend. Pruebas de humo en `DIGIPAC_PRUEBA` vía `:4280`:
021 25/25 y 022 32/32 (30/11/2026).
