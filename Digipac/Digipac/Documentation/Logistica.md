# Digipac · Logística: ruteo, mapas y ubicación de sucursales

> Versión del **19/11/2026**. Complementa [ArquitecturaFlujosYCasosDeUso.md §6 y §12](ArquitecturaFlujosYCasosDeUso.md),
> [Comercial.md](Comercial.md) y [DatosMuestra.md](DatosMuestra.md) (pedidos de prueba en la Zona Norte de Mérida).

## 1. Qué se corrigió y por qué

| Síntoma en el navegador | Causa raíz | Corrección |
|---|---|---|
| Una ruta de la Zona Norte rodeaba todo Mérida por el periférico | La unidad se llenaba con **cualquier** pedido que cupiera; el orden por sector solo ponía primero los del mismo sector, así que un pedido del sur entraba en la misma carga. | **Una carga = una zona de ruteo** (`RoutePlanningService.SameCluster`): misma zona y a menos de 12 km del primer pedido. Los pedidos de otra zona van a otra unidad o quedan sin asignar. |
| Pines faltantes, en el mar o encima de otro; trazos hacia el centro | Las coordenadas `(0,0)`, fuera de la península o el punto por defecto del formulario (Plaza Grande / centro del mapa) se usaban como ubicaciones reales. | `GeoSanity` (API) y `geo-sanity.ts` (navegador) las descartan. Al planear se **vuelven a geocodificar** con Google y se guardan en el pedido; la parada sale marcada «Ubicación corregida». |
| Orden de visita mejorable | Vecino más cercano + 2-opt (óptimo local). | Hasta 8 paradas se prueban **todos** los órdenes respetando la prioridad (óptimo exacto); con Google se usa `optimizeWaypointOrder`. |
| Google elegía la ruta «más rápida» por vías rápidas aunque fuera mucho más larga | Solo se pedía la alternativa sin vías rápidas cuando todas las paradas estaban dentro del periférico. | Si los km por calle superan 1.6× la distancia en línea recta, se pide la alternativa sin vías rápidas y gana la que gasta menos (`GoogleMapsService.PickEfficient`: ≥ 8 % menos km con ≤ 15 % más de tiempo). |
| En Planificación no se veía el almacén de salida | El mapa solo dibujaba las paradas. | Pin **S** (salida) y **R** (retorno, si es otro almacén). |
| La ruta del navegador regresaba al almacén de salida aunque el retorno fuera otro | Se repetía el origen como destino. | `routeWaypoints`: salida → paradas en secuencia → almacén de retorno. |
| «Orden de paradas: Google optimizeWaypointOrder» sin traducir | Faltaba la etiqueta del método. | `routeOptimizationLabels` en español. |
| Mapa de Órdenes con pines faltantes | Igual que arriba (coordenadas inválidas) y, sin retorno registrado, el circuito no cerraba. | `RouteMap` usa `usablePoint` y cierra el circuito en el punto de salida. |
| La sucursal solo se ubicaba con el buscador | — | **Mapa interactivo** en el alta/edición: clic o pin arrastrable con geocodificación inversa (`LocationPicker`). La API rechaza `(0,0)` y el centro por defecto (`branch.invalid_coordinates`). |

## 2. Zonas de ruteo

Cuadrantes de 90° medidos desde la Plaza Grande (más amplios que los 8 sectores de cobro de «Fuera de Mérida»), dentro o
fuera del periférico:

| Clave | Zona | Rumbo | Ejemplos |
|---|---|---|---|
| `CENTRO` | Centro | ≤ 2.5 km | Centro histórico |
| `N` | Norte | 315°–45° | Montebello, Montes de Amé, Altabrisa, Temozón Norte, San Ramón Norte |
| `E` | Oriente | 45°–135° | Vergel, Kanasín |
| `S` | Sur | 135°–225° | Dzununcán, San José Tecoh |
| `O` | Poniente | 225°–315° | Caucel, Ciudad Industrial |

Sin coordenadas válidas, la zona sale del sector o zona capturados en la venta (p. ej. «Noreste» → `N`).

## 3. Flujo de planeación

```mermaid
flowchart TD
  A[Logística elige fecha, zona o pedidos] --> B[GET /api/Route/pending<br/>zona y diagnóstico de coordenadas]
  B --> C[POST /api/Route/plan<br/>orderIds / zone]
  C --> D{¿Coordenadas válidas?}
  D -- no: 0,0 / fuera / punto por defecto --> E[Geocoding de la dirección<br/>máx. 40 por planeación]
  D -- sí --> F
  E --> F[Agrupar por zona<br/>misma zona y ≤ 12 km]
  F --> G[Orden: matriz de Google o línea recta<br/>exacto hasta 8 paradas]
  G --> H[Routes API computeRoutes<br/>optimizeWaypointOrder=true<br/>HIGH_QUALITY polyline]
  H --> I{¿Rodeo > 1.6×?}
  I -- sí --> J[Alternativa sin vías rápidas<br/>gana la de menor gasto]
  I -- no --> K
  J --> K[Respeta prioridad por nivel<br/>y vuelve a trazar si cambió]
  K --> L[Carga: salida → paradas → retorno<br/>coordenadas corregidas guardadas]
```

```mermaid
sequenceDiagram
  autonumber
  actor L as Logística
  participant F as Front (Planificación)
  participant A as API RoutePlanningService
  participant G as Google Routes / Geocoding
  L->>F: Elige «Norte» y marca 4 pedidos
  F->>A: POST /api/Route/plan {orderIds, zone:"N", returnWarehouseId}
  A->>G: geocode (solo coordenadas inválidas)
  A->>G: computeRoutes (optimizeWaypointOrder, intermedios = paradas)
  G-->>A: polilínea + optimizedIntermediateWaypointIndex
  A-->>F: RoutePlan {zone, stops 1..n con lat/lng, polyline}
  F->>F: Pines 1..n + S/R, polilínea por calles, fitBounds
```

Sin API key en el servidor (`GoogleMaps:ApiKey`), el orden se calcula en línea recta (óptimo exacto) y el navegador
traza por calles con Directions API en tramos de 25 puntos.

## 4. Mapas en el navegador

| Pantalla | Pines | Trazo | Encuadre |
|---|---|---|---|
| Logística → Planificación de rutas | Paradas numeradas en orden de visita (`spreadOverlappingPins` separa las de la misma dirección ~12 m), **S** salida y **R** retorno | Polilínea codificada del servidor (`HIGH_QUALITY`) o Directions en el navegador; tramos sin camino se dibujan punteados | `fitBounds` con almacén, paradas y trazo |
| Órdenes → detalle del pedido (`RouteMap`) | Igual, con «Este pedido» resaltado y paradas cerradas en gris; GPS de la unidad en vivo | Igual | Igual |
| Sucursales → alta/edición (`LocationPicker`) | Pin arrastrable; clic en el mapa lo mueve | — | Se centra al elegir una sugerencia de Places |

La lista «Pedidos pendientes de ruteo» de Planificación filtra por zona, muestra el peso elegido y avisa en cada pedido
cuyas coordenadas no sirven («⚠ coordenadas (0,0): se ubicará por dirección al planear»). Al cambiar de zona se
desmarcan los pedidos de otras zonas.

## 5. API

| Método | Ruta | Política | Notas |
|---|---|---|---|
| GET | `/api/Route/pending?date=` | CanPlanRoutes | Pendientes con `zone`, `zoneName` y `coordinateProblem`. |
| POST | `/api/Route/plan` | CanPlanRoutes | `orderIds` (≤ 200) y `zone` (`N`, `E`, `S`, `O`, `CENTRO`) opcionales. La respuesta trae `zone`/`zoneName` por carga y `zone`/`regeocoded` por parada. |
| GET | `/api/loads/{id}/route` | Viewers + Driver | Lo usa el mapa de Órdenes. |
| POST/PUT | `/api/branches`, `/api/branches/{id}` | BranchManagement | Rechaza coordenadas inválidas (400 `branch.invalid_coordinates`). |

## 6. Configuración de Google Maps Platform

| Llave | Dónde | APIs que debe tener habilitadas |
|---|---|---|
| `GoogleMaps:ApiKey` (servidor) | appsettings / variable `GoogleMaps__ApiKey` | **Routes API** (computeRoutes y computeRouteMatrix) y **Geocoding API** |
| `googleMapsApiKey` (navegador) | `environment.ts` (en Docker: `GOOGLE_MAPS_BROWSER_KEY`) | **Maps JavaScript API**, **Directions API**, **Geocoding API** y **Places API (New)**; restringida por dominio (HTTP referrer) |

Orígenes que deben estar en las restricciones de sitios web de la llave del navegador:
- `http://localhost:4200/*`: producción local (Docker Compose, `LOGAPI_CON`) y `ng serve`.
- `http://localhost:4280/*` y `http://127.0.0.1:4280/*`: entorno de demostración/pruebas (`DIGIPAC_PRUEBA`).
- `http://<IP-de-la-PC>:4280/*`: solo si la demo se comparte en la red local
  ([Despliegue.md](Despliegue.md#compartir-la-demo-en-la-red-local)).
- `https://<dominio-de-producción>/*`.

Sin el origen, Google responde `RefererNotAllowedMapError` y `/tracking` muestra cuál agregar.

Sin Geocoding API, el pin de sucursales responde `REQUEST_DENIED`: fija las coordenadas, pero no llena la dirección ni
el campo **Estado** (1.0.1 Beta). Los pasos para habilitarla están en [NotasDeVersion.md](NotasDeVersion.md).

En la demo (`DIGIPAC_PRUEBA`, [GuionDemo.md](GuionDemo.md)) hay:
- La carga #5 asignada a YUC-DEMO-03 con `chofer.demo` y dos paradas en el Poniente.
- Las cargas #3 y #4 en tránsito en la Zona Norte.
- VENTA-000014 y 000015 pendientes de ruteo, para crear una planificación en vivo.

## 7. Pruebas

- xUnit `LogisticsMapsAndDemoTests`:
  - Zonas de Mérida (8 casos).
  - Coordenadas inválidas (6 casos).
  - Selección de la ruta más eficiente.
  - Carga Norte en orden óptimo, comparada contra los 24 órdenes posibles, con el pedido del sur en otra unidad.
  - Regeocodificación persistida con el orden de Google respetado.
  - Lista de pendientes.
  - Sucursal con las coordenadas del pin.
- xUnit `RouteOptimizerTests`: los existentes siguen en verde con la búsqueda exacta.
- Vitest `maps-logistics.spec.ts`: coordenadas, pines separados, `routeWaypoints`, lista por zona, `LocationPicker` y validación de sucursal.
  Desde la 1.0.1 también cubre `mergeGeocoderResults` (domicilio en vez de *plus code*, con CP, estado y país), el
  reemplazo completo de la dirección al mover el pin y la detección de `REQUEST_DENIED`.
- Totales de la 1.0.1 Beta: backend **383/383** y frontend **206/206**
  ([ValidacionYPruebas.md §10](ValidacionYPruebas.md#10-verificación-de-la-versión-101-beta-19112026)).
- E2E I2 y I3 contra SQL Server (ver [ValidacionYPruebas.md §8](ValidacionYPruebas.md)).
