# Digipac · Área comercial: cotizaciones, clientes, crédito, inventario y ruteo

> Versión del **17/11/2026**. Complementa [Contabilidad.md](Contabilidad.md) (CFDI, CxC, buró) y
> [MatrizDeRoles.md](MatrizDeRoles.md). Migración: `20261117192609_AddQuotesCustomerCreditAndOfficeSupplies`.

## 1. Cotización → Venta → Factura (CFDI)

Flujo encadenado dentro de **Ventas** (pestañas *Venta*, *Cotizaciones* e *Historial de ventas*; el antiguo módulo
`/sales-history` redirige a `/sales?tab=history` y su tarjeta desapareció del panel).

```mermaid
flowchart LR
  A[Vendedor elige cliente del catálogo] --> B[Partidas con precio de lista<br/>cliente / frecuente / sucursal / temporada]
  B --> C[Guardar cotización<br/>COT-000001 · Draft · vigencia 1–90 días]
  C -->|Convertir en venta| D[Pestaña Venta con partidas y precios congelados]
  D --> E[Entrega + pago]
  E --> F[SalesOrderService.CreateAsync<br/>reserva, cobro, CxC]
  F --> G[CFDI 4.0 PUE/PPD al RFC del cliente]
  G --> H[Cotización Converted<br/>ligada a la venta y su factura]
```

| Regla | Implementación |
|---|---|
| Precios congelados | `QuoteService.ConvertAsync` envía a la venta el precio y descuento de cada partida cotizada, aunque la lista cambie después. |
| Una sola conversión | La cotización se marca `Converted` con `RowVersion` **antes** de crear la venta; un segundo intento → 409 `quote.already_converted`. Si la venta falla (p. ej. sin existencia), vuelve a `Draft`. |
| Vigencia | Vencida → 422 `quote.expired`; se muestra «Vencida» en la lista. |
| Sucursal | Solo se cotiza/convierte/cancela dentro del almacén permitido al usuario (`IUserScope`). |
| Estado fiscal | La lista de cotizaciones muestra el estatus del CFDI de la venta (timbrada, error, cancelada) y descarga el PDF. |

### Existencias por almacén

`GET /api/sales/stock?warehouseId=` devuelve existencia, apartado y disponible del almacén seleccionado. La pantalla
recarga al cambiar de almacén y después de vender, muestra «Disponible en este almacén» en cada partida, permite filtrar
el buscador con «Solo con existencia en este almacén» y bloquea reservar más de lo disponible (la API lo vuelve a validar).

### Tarjetas

Solo se capturan los **últimos 4 dígitos**. La API guarda `MaskedCardNumber = ************1234` y pasa la referencia y
las notas por `CardMasking.Scrub`, que sustituye cualquier PAN (13–19 dígitos) por su versión enmascarada antes de
guardar o registrar en el log. La E2E F1 envía `4111 1111 1111 1234` y comprueba que la respuesta no contiene `4111`.

## 2. Clientes

Pantalla `/customers` (área Comercial). Catálogo editable (razón social, contacto, teléfono, correo, dirección y sector).

| Indicador | Regla |
|---|---|
| 🟢 Frecuente | 3 o más ventas no canceladas en 180 días (`CustomerDirectoryService.FrequentSalesThreshold`). |
| 🔴 No frecuente / nuevo | Menos de 3 ventas en la ventana. |
| Reclasificación manual | Ventas/Contabilidad/IT pueden forzar frecuente o no frecuente **con motivo** (p. ej. cliente antiguo o amigo de la empresa); «Automática» vuelve a la regla. |
| Precios especiales | Una lista de precios con `FrequentCustomersOnly = true` solo aplica a clientes frecuentes; gana sobre listas generales. |

### Buró en tiempo real y línea de crédito

> **Reemplazado el 23/11/2026:** ya no se consulta el buró. La línea sugerida usa el historial crediticio que entrega el
> cliente (`POST …/credit-report`, §10 y [Contabilidad.md §10.4](Contabilidad.md)). Lo siguiente describe la versión anterior.

`POST /api/customer-directory/{id}/bureau-report` consultaba el buró en ese momento y combinaba el score con el historial
interno (compras de 12 meses, pagos a tiempo, saldo vencido, días máximos de atraso):

| Resultado | Cálculo |
|---|---|
| Tacómetro | Rojo < mínimo de la política (600), amarillo hasta mínimo + 80, verde arriba. Se usa en Clientes, Ventas y Contabilidad. |
| Acreedor | Score ≥ mínimo, RFC válido y sin atraso mayor a 30 días. |
| Monto sugerido | Con historial: 2 × compra mensual promedio de 12 meses, acotado a ingreso × razón máxima de endeudamiento de la política. Sin historial: la mitad de esa capacidad por ingreso. Se multiplica por el factor del score (≥ 750 → 100 %, ≥ 680 → 75 %, menor → 50 %), se redondea hacia abajo a miles y se resta el saldo abierto. |
| Plazo sugerido | 45 días con score ≥ 750 y ≥ 95 % de pagos a tiempo; 30 con score ≥ 680; 15 en otro caso. |

```mermaid
stateDiagram-v2
  [*] --> AutoApplied: acepta la sugerencia sin cambios
  [*] --> Pending: edita monto o plazo (motivo obligatorio)
  Pending --> Approved: Administración o Dirección
  Pending --> Rejected: Administración o Dirección (motivo)
  Approved --> [*]: se aplica al cliente
  AutoApplied --> [*]: se aplica al cliente
```

- Los cambios de crédito capturados en el **perfil fiscal** de Contabilidad también quedan en `Pending`; ya no se aplican
  directamente.
- Quien solicita no puede autorizar (`credit_line.self_approval`). IT **no** autoriza (política `CreditLineApproval`).
- Administración y Dirección siguen en solo lectura en todo lo demás; `approve`/`reject` son excepciones documentadas
  (`[AllowReadOnlyRoles]` y la lista del interceptor del front).
- Plazo 0 = sin crédito; monto 0 con plazo > 0 = candidato sin tope fijo (el buró fija el monto en cada evaluación).

## 3. Inventario

| Función | Detalle |
|---|---|
| Catálogo editable por Inventario | Nueva política `MaterialCatalogWrite` (IT + Inventario): alta, edición, obsoleto/reincorporar, carga masiva y baja masiva. Las **existencias** siguen en `InventoryWrite` (solo IT). |
| Baja masiva segura | `POST /api/materials/bulk-delete` con alcance seleccionados / grupo / todo. Siempre vista previa (`dryRun`) y la baja exige escribir `ELIMINAR`. Con existencia o apartado → bloqueado; con ventas, compras, traspasos o kárdex → se retira (inactivo + obsoleto); sin historial → se elimina. |
| Auditoría | `GET /api/inventory/audit` y `/export` (Excel): existencia, apartado, saldo del kárdex, entradas/salidas del periodo, último movimiento y usuario, y hallazgos (negativo, apartado mayor que la existencia, bajo mínimo, kárdex que no coincide, existencia sin movimientos, sin movimientos en 90 días). |
| Insumos de oficina | Tablas `INSUMOSOFICINA` y `MOVIMIENTOSINSUMOS`: entradas, salidas a un área (obligatoria) y ajustes por conteo; alerta «Bajo mínimo». |
| Reporte en móvil | El desplegable «Reporte PDF» se abre como hoja inferior fija de ancho completo en pantallas ≤ 640 px. |

## 4. Logística

| Cambio | Detalle |
|---|---|
| `optimizeWaypointOrder` | Al planificar, `RoutePlanningService` pide a Google el orden óptimo (2 a 23 paradas) y lo respeta **dentro de cada nivel de prioridad** (`OrderByPriorityTier`); si el orden cambia, vuelve a trazar la ruta. `OptimizationMethod = "Google optimizeWaypointOrder"`. |
| Todos los pines | Las paradas con la misma dirección se separan unos metros (`spreadOverlappingPins`) y las que no se pudieron ubicar se listan como «Sin ubicar en el mapa (revisa la dirección)». |
| Polilínea por calles | El trazado en navegador va de almacén de salida → paradas → almacén de retorno. |

## 5. API

| Método | Ruta | Política |
|---|---|---|
| GET/POST | `/api/sales/quotes`, `/{id}` | SalesModule |
| POST | `/api/sales/quotes/{id}/convert`, `/{id}/cancel` | SalesModule |
| GET | `/api/sales/stock?warehouseId=` | SalesModule |
| GET | `/api/customer-directory`, `/{id}` | CustomersRead |
| POST | `/api/customer-directory` (alta rápida, RFC opcional) | CustomersWrite (IT, Ventas, Contabilidad) |
| POST | `/api/imports/customers?dryRun=` · GET `/api/imports/customers/template` | CustomersWrite |
| PUT/POST | `/api/customer-directory/{id}`, `/{id}/classification`, `/{id}/credit-report` (antes `bureau-report`), `/{id}/credit-line` | CustomersWrite |
| GET/POST | `/api/customer-directory/{id}/credit-history` (POST multipart con PDF opcional) · GET `/{id}/credit-history/{historialId}/attachment` | CustomersRead / CustomersWrite |
| GET | `/api/credit-lines` | CustomersRead |
| POST | `/api/credit-lines/{id}/approve`, `/{id}/reject` | CreditLineApproval (Administración, Dirección) |
| POST | `/api/materials/bulk-delete` | MaterialCatalogWrite |
| GET | `/api/inventory/audit`, `/api/inventory/audit/export` | InventoryAudit |
| GET/POST/PUT | `/api/office-supplies`, `/{id}`, `/{id}/movements` | OfficeSuppliesRead / OfficeSuppliesWrite |

## 6. Pruebas

- xUnit `CommercialModuleTests` (13): cotización con oferta de frecuente y conversión timbrada, vencida y conversión
  fallida, sugerencia de crédito, autoaplicación vs pendiente y aprobación de Dirección, cola desde el perfil fiscal,
  regresión del candidato sin tope, frecuencia automática/manual, enmascarado de tarjeta, baja masiva, auditoría,
  insumos y orden por prioridad.
- Vitest `commercial-helpers.spec.ts`: tacómetro, pines, mensajes de validación, tarjetas, existencias y permisos.
- E2E C1b, F1–F3 y G1 (ver [ValidacionYPruebas.md](ValidacionYPruebas.md)).

## 7. Cambios del 18/11/2026

### Sucursales y aislamiento

Módulo **Sucursales** (`/branches`, IT, Administración y Dirección): consulta de sucursales con usuarios, ventas del día
y cortes abiertos; alta y edición (clave, nombre, dirección con búsqueda de Google Maps, coordenadas base para ruteo,
serie fiscal propia, almacén principal existente o creado al momento como «CLAVE-ALM», activa/inactiva). No se puede
desactivar con usuarios asignados, un corte abierto o unidades por regresar. La sucursal de trabajo elegida viaja en
`X-Branch-Context` y aísla Ventas, Cotizaciones, Caja, Inventario, Logística y reportes locales (ver
[MatrizDeRoles.md §10](MatrizDeRoles.md)).

```mermaid
flowchart LR
  U[Usuario] -->|rol de sucursal| S1[Solo su sucursal]
  U -->|IT / Administración / Dirección / Contabilidad| G{¿Sucursal de trabajo?}
  G -->|no| T[Vista consolidada]
  G -->|sí: X-Branch-Context| S2[Operan como esa sucursal]
```

### Clientes

- La **ficha del cliente se despliega debajo de su fila** (fila de detalle en la misma tabla), con botón Cerrar.
- Antes de consultar el buró se registra la **autorización explícita** del cliente (folio, canal, fecha y usuario).

### Ventas: dirección y zona automáticas

La dirección de entrega sugiere direcciones de Google Places; al elegir una, sus coordenadas clasifican la zona (dentro o
fuera del periférico de Mérida) y el sector se llena solo. La API vuelve a clasificar con las coordenadas al guardar la
venta y cobra el cargo «Fuera de Mérida». La tarjeta de zona ocupa toda la fila del formulario y ajusta su texto: ya no se
sale del contenedor en escritorio ni en móvil.

## 8. Cambios del 19/11/2026

### Sucursales: ubicación con mapa interactivo

El alta y la edición de sucursales (`/branches`) incluyen un mapa de Google (`LocationPicker`). La ubicación se fija de
tres formas:
- Con el buscador de Places.
- Con un **clic** en el mapa.
- **Arrastrando el pin**.

Cada cambio actualiza latitud y longitud (8 decimales) y, con la geocodificación inversa, la dirección, la ciudad, el
estado y el CP. Si Google no devuelve dirección, la que se escribió se conserva. Tanto la API como el formulario rechazan
`(0,0)`, los puntos fuera de la península y el centro por defecto del mapa (`branch.invalid_coordinates`), porque esas
coordenadas son la salida y el regreso de las unidades.

```mermaid
sequenceDiagram
  actor D as Dirección / IT
  participant M as Mapa (LocationPicker)
  participant G as Google Geocoder
  participant A as API /branches
  D->>M: clic o arrastra el pin
  M->>G: geocode({location})
  G-->>M: dirección, ciudad, estado, CP
  M-->>D: formulario actualizado (lat/lng + dirección)
  D->>A: Guardar sucursal
  A->>A: GeoSanity (0,0 / fuera / punto por defecto → 400)
  A-->>D: sucursal con coordenadas exactas
```

### Clientes de prueba

Los datos muestra ([DatosMuestra.md](DatosMuestra.md)) dejan un cliente de cada tipo:

| Clave | Tipo |
|---|---|
| `DEMO-FREC` | Frecuente 🟢, buró 834 con autorización y línea activa |
| `DEMO-PEND` | Solicitud editada pendiente de Dirección |
| `DEMO-RED` | No frecuente 🔴, buró 506 |
| `CLI-0003` | Público en general |

Además, el entorno de demostración (`DIGIPAC_PRUEBA`, http://localhost:4280, `Digipac/e2e/demo/seed_demo.py`) agrega:

| Clave | Tipo |
|---|---|
| `DEMO-LIM` | Línea de $80,000 a 30 días autorizada por Dirección y usada al 86 %. Una venta a crédito de $15,000 sale «Limitada», hasta $10,922. |
| `DEMO-CFDI` | CFDI A-18 en Error `PAC_UNAVAILABLE`, para «Timbrar ahora» |
| `DEMO-PTE` | Contado. COT-000001 vigente y CFDI A-12 cancelado. |

Las cotizaciones de la demo están en tres estados: COT-000001 vigente, COT-000002 convertida en venta y COT-000003
cancelada. Las sucursales `SUC-NTE`, `SUC-PTE` y `SUC-ORI` tienen dirección completa, estado, CP, coordenadas y serie.
El recorrido completo está en [GuionDemo.md](GuionDemo.md).

### Logística por zona

El ruteo ya no mezcla zonas en una carga y corrige coordenadas inválidas antes de trazar; los detalles están en
[Logistica.md](Logistica.md).

| Método | Ruta | Política |
|---|---|---|
| GET | `/api/Route/pending?date=` | CanPlanRoutes |
| POST | `/api/Route/plan` (`orderIds`, `zone`) | CanPlanRoutes |
| POST | `/api/dev/demo-data` | IT, Dirección (solo Development) |
| GET/POST | `/api/diagnostics/email`, `/api/diagnostics/email/test` | IT |

## 9. Cambios de la versión 1.0.1 Beta (19/11/2026)

### Sucursales: el pin autocompleta toda la dirección

- Con un clic o al arrastrar el pin, la geocodificación inversa **reemplaza** la dirección completa, la ciudad o
  municipio, el **estado** (campo nuevo y visible en el formulario), el CP y las coordenadas (8 decimales). Así no
  quedan datos del punto anterior. Si Google no devuelve dirección, se conserva lo capturado y solo cambian las
  coordenadas (`applyPickedLocation`).
- `mergeGeocoderResults` elige, entre los resultados de Google, el que es un domicilio (`street_address`, `premise`,
  `route`…), no un *plus code*. Completa el CP, el estado y el país con los resultados más generales.
- Debajo del mapa aparece el desglose detectado: calle y número, colonia, CP, ciudad, estado, país y coordenadas.
  Colonia y país se guardan dentro de «Dirección» (Pendientes F-12).
- Requisito: la llave del navegador debe tener **Geocoding API**. Si no la tiene, el mapa avisa `REQUEST_DENIED`
  ([NotasDeVersion.md](NotasDeVersion.md)).

### Tablero general

Junto a «DigiPac · CONSTRUPAC» aparece la etiqueta discreta `v1.0.1 Beta` (`versionLabel`, `RELEASE_CHANNEL`).

### Pruebas de la 1.0.1

`maps-logistics.spec.ts` (pin y campo Estado) y `dashboard.spec.ts` (etiqueta) forman parte de los **206/206** del
frontend. El backend sigue en **383/383** ([ValidacionYPruebas.md §10](ValidacionYPruebas.md#10-verificación-de-la-versión-101-beta-19112026)).
Para el pin, la llave del navegador debe autorizar `http://localhost:4200/*`, `http://localhost:4280/*` y
`http://127.0.0.1:4280/*`.

## 10. Ajustes del 23/11/2026 (Ventas y Clientes, pendientes de publicar)

### Ventas: campos estables

- **Fila de cliente:** el select del catálogo ya no sube al elegir un cliente. Antes, la insignia «Frecuente / No
  frecuente» aparecía debajo del select y, con la fila alineada al pie, lo desplazaba unos 30 px. Ahora la insignia va
  en la línea de la etiqueta, que reserva su altura desde el inicio (si no cabe, se recorta y el texto completo queda en
  el *tooltip*). El enlace **«+ Nuevo cliente»** está en la línea de ayuda, debajo del select.
- **Alineación por fila:** cada campo usa tres filas compartidas (etiqueta · control · ayuda, con CSS `subgrid`). Los
  controles de una misma fila quedan a la misma altura aunque una etiqueta ocupe dos líneas o aparezca «Calculado: … kg».
- **Tabla de partidas:** tiene anchos de columna fijos. Al calcular el importe, Cantidad, Precio y Surtido ya no se
  recorren (antes se movían 15 px).
- **Cambio y saldo:** se muestran en una caja de solo lectura de la misma altura que un input.
- **Pie del formulario:** son dos zonas, los totales a la izquierda y la vigencia y los botones a la derecha. Las cifras
  grandes ya no empujan los botones a otra línea. El aviso «Hay partidas sin precio» reserva su línea aunque esté oculto,
  así el pie no cambia de alto al capturar precios.
- **Verificado en navegador (23/11/2026, entorno de demo `:4280`):** al elegir cliente y al calcular un total de
  $2,173,058.16 no se movió ninguno de los 29 controles visibles del formulario.

### Cotizaciones: carga desde el inicio

- **Causa:** la página tomaba por omisión el **primer almacén de la lista** (orden alfabético, p. ej. «Construpac
  Oficinas»). Para un vendedor asignado a otra sucursal, la API responde 403 «Solo puedes operar con tu almacén o
  sucursal», así que las cotizaciones y existencias quedaban vacías. Además, la primera carga salía con el almacén vacío.
- **Corrección:** el almacén por omisión es el del usuario (`/api/Auth/me`). Un vendedor con sucursal asignada solo ve la
  suya en «Almacén de venta» y en Cotizaciones; los roles globales siguen viendo todos y los destinos de traspaso no
  cambian. La pestaña se carga en cuanto se conoce el almacén, incluso al entrar con `/sales?tab=quotes`, y se recarga al
  cambiar de almacén.
- **Selector y estados:** la cabecera tiene selector de almacén y estados «Cargando…» / error con «Reintentar».

### Clientes: alta rápida y registro de los existentes

| Flujo | Dónde | Reglas |
|---|---|---|
| **Nuevo cliente** | Clientes → «Nuevo cliente», o Ventas → «+ Nuevo cliente» (queda seleccionado en la venta en curso) | Solo el nombre es obligatorio. Sin RFC se factura como público en general. Con RFC («Requiere factura») se exigen régimen y CP fiscal, y el uso de CFDI es G03 por omisión. Se rechazan duplicados por RFC, nombre o clave. La clave se genera (`CLI-RFC` o `CLI-N000001`) o se respeta la del sistema anterior. |
| **Registrar clientes existentes** | Clientes → «Registrar clientes existentes» (plantilla .xlsx o .csv, con «Validar» e «Importar») | Busca por Clave, RFC y nombre, así que reimportar no duplica y las columnas vacías no borran datos. «Frecuente = Sí» conserva al cliente como frecuente. **LimiteCredito y DiasCredito quedan pendientes de Dirección** (cuatro ojos), nunca se aplican solos. Con un solo error no se guarda nada. |

Roles: IT, Ventas y Contabilidad (`CustomersWrite`). Pruebas: `CustomerOnboardingTests` (4) y
`customer-quick-create.spec.ts` (3). En el entorno de demo, la plantilla se descarga (.xlsx y .csv) y «Validar» con la
propia plantilla responde 2 altas y 0 errores sin guardar nada.

### Crédito sin buró automático (implementado el 23/11/2026)

Ya no se consulta el buró. El cliente **entrega** su historial y se registra en Clientes → ficha → **Historial crediticio**:
- **Documento:** reporte de Buró o de Círculo que él obtiene, referencias comerciales o estados de cuenta.
- **Datos:** folio, fecha, score **opcional**, deuda mensual externa, dictamen (con notas si es desfavorable) y PDF opcional.

Lo registran Contabilidad o Ventas, y la línea de crédito la sigue aprobando **Dirección**.

| Pantalla | Qué cambió |
|---|---|
| Clientes → ficha | «Historial crediticio y comportamiento» sustituye a «Buró de crédito»: lista con el vigente marcado, el revisor y el PDF descargable; formulario «Registrar historial entregado»; «Calcular línea sugerida» con el historial. |
| Ventas → Crédito | Ya no aparece «El cliente autorizó consultar su buró». Muestra el historial vigente del cliente (dictamen, score o «sin score», documento y vencimiento). Sin historial vigente, «Evaluar crédito» queda deshabilitado e indica registrarlo en Clientes. Sin score no se dibuja el medidor: deciden el dictamen y la capacidad de pago. |
| Contabilidad → Evaluación de riesgo | «Consultar buró» y la autorización pasan a «Evaluar crédito» con el historial vigente. |

Verificado en navegador en la demo: DEMO-LIM (historial con score 838 y PDF) pide unos $15,000 y sale «Aprobado
parcialmente hasta $10,922». El detalle técnico está en [Contabilidad.md §10.4](Contabilidad.md).
