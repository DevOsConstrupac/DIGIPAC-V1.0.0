# Digipac · Pendientes por desarrollar o configurar

> Corte al **11/11/2026** (versión 1.0.0). Cada punto se verificó contra el código, la configuración o el repositorio.
> Prioridad: 🔴 bloquea producción · 🟠 importante · 🟢 mejora.
> Flujos vigentes: [FlujosCorporativos.md](FlujosCorporativos.md). Gobernanza de roles: [MatrizDeRoles.md](MatrizDeRoles.md).

## Resumen

| Área | 🔴 | 🟠 | 🟢 |
|---|---|---|---|
| Seguridad y configuración | 4 | 1 | — |
| Base de datos y despliegue | 3 | 2 | — |
| Repositorio | — | 1 | — |
| Pruebas y calidad | — | 4 | 1 |
| Funcionalidad e integraciones | — | 6 | 5 |
| Optimizaciones | — | — | 4 |

---

## 1. Seguridad y configuración

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| S-1 | **Rotar los secretos expuestos** | 🔴 | Desde v1.0.0 `appsettings*.json` y `environment*.ts` ya **no se versionan** (plantillas `*.Example.json` / `environment.example.ts`). Siguen visibles en el historial de GitHub: **rotar las llaves de Google y la contraseña de SQL Server**. En producción usar variables de entorno o un almacén de secretos. |
| S-2 | Llaves de Google Maps de producción | 🔴 | `environment.prod.ts` (local, ignorado por git) aún tiene la llave de ejemplo `YOUR_*`. Crear una llave de navegador restringida por dominio y otra de servidor restringida por IP. Ambas con **Routes API, Directions API y Geocoding API** habilitadas. La llave de desarrollo de `environment.ts` debe quedar restringida a `localhost`. |
| S-3 | JWT de producción | 🔴 | Definir `Auth:Jwt:SigningKey` (≥ 32 bytes aleatorios), `Issuer` y `Audience` propios por ambiente, fuera del repositorio. |
| S-4 | CORS de producción | 🔴 | Desarrollo quedó solo con `http://localhost:4200`. En producción configurar `Cors:AllowedOrigins` con los dominios definitivos (el respaldo en `Program.cs` es `construpac.com` / `www.construpac.com`), sin comodines. |
| S-6 | Comunicar la gobernanza de roles (12/11/2026) | 🟠 | Administración y Dirección pasaron a **solo lectura**; solo IT crea, edita, borra, administra usuarios y atiende la mesa de ayuda. El rol `Owner` se renombró a `Direction` (migración automática). Avisar a los usuarios afectados y, si alguna tarea diaria la hacía Administración (p. ej. altas de usuarios o listas de precios), asignarla a IT o al rol operativo correspondiente. |
| S-7 | Revisar las excepciones de solo lectura | 🟢 | Administración y Dirección pueden levantar tickets de soporte, marcar avisos y consultar disponibilidad/zonas por POST (`[AllowReadOnlyRoles]`). Confirmar con Dirección que esa lista es la deseada. |
| S-5 | SMTP para recuperar contraseñas | 🟠 | `Email:Smtp:Host` y `From` están vacíos. Mientras tanto, toda solicitud se convierte en ticket para IT. Configurar también `Auth:PasswordReset:ResetUrl` con la URL pública. |

## 2. Base de datos y despliegue

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| D-1 | **Aplicar las migraciones `AddWarehouseDescription` y `AddWarehouseGeoFields`** | 🔴 | Ejecutar en orden `Database/003_AddWarehouseDescription.sql` y `Database/004_AddWarehouseGeoFields.sql` (idempotentes) o `dotnet ef database update`. Sin ellas la API no arranca, porque detecta migraciones pendientes. La base de datos conserva su nombre físico anterior; renombrarla es una tarea de DBA y obliga a actualizar la cadena de conexión. |
| D-2 | Estrategia de migraciones en producción | 🟡 | Desde 2026-11-11 la API aplica las migraciones al arrancar (`Database:ApplyMigrationsOnStartup = true` por defecto, con reintentos) y siembra el usuario IT inicial de forma idempotente (ver `Despliegue.md`). Si el DBA prefiere scripts revisados, poner `false` en producción. Pendiente: cambiar la contraseña por defecto del usuario IT y desactivar `Database:SeedSampleData` fuera de desarrollo. |
| D-3 | Publicación | 🔴 | Definir hosting (IIS o proxy inverso) con HTTPS y **WebSockets habilitados** para SignalR. Construir el frontend con `ng build --configuration production` (apunta a `https://api.construpac.com/api`). |
| D-4 | Telemetría GPS | 🟠 | Configurar `Telemetry:DeviceApiKey` para los equipos GPS y asignar `GpsDeviceId` a cada unidad. Sin la llave solo se reciben posiciones de la app del chofer. |
| D-5 | Respaldos y monitoreo | 🟠 | Plan de respaldo de SQL Server, retención de `AUDITENTRIES` y `VehiclePositions` (tablas de alto volumen) y alertas sobre la bitácora de errores. |

## 3. Repositorio

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| R-1 | Subir la versión 1.0.0 | 🟠 | ✅ Repositorio unificado (el frontend ya no tiene `.git` propio) y commit `474c1bc` sobre `origin/main`. Falta `git push` y, a partir de aquí, trabajar en ramas. |
| R-2 | Limpiar archivos generados | ✅ | Hecho en v1.0.0: `.vs/`, `bin/`, `obj/` y las fotos de evidencia salieron del índice y están cubiertos por `.gitignore`. |

## 4. Pruebas y calidad

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| Q-1 | Verificación visual en navegador | 🟠 | No se han revisado en pantalla los cambios recientes: módulo de Almacenes, tarjeta de trazabilidad, spinner y loader nuevos, efectos hover, mapa de Rutas con tramos punteados, panel con secciones numeradas y plantillas `.xlsx` abiertas en Excel. |
| Q-2 | Pruebas de extremo a extremo | 🟠 | No hay pruebas E2E (Playwright o similar). Mínimo: login → venta → bandejas → ruteo → entrega → retorno, más el registro de almacén. |
| Q-3 | Pruebas del backend faltantes | 🟠 | `AuditTrailController` (permisos por entidad, nombres de campos sin valores), alta y edición con `Description` en `WarehousesController`, y la petición `HIGH_QUALITY` de `GoogleMapsService`. |
| Q-4 | Pruebas del frontend faltantes | 🟠 | `routes-page` (trazado con `traceRoadRoute`, aviso de tramos punteados) no tiene pruebas unitarias. |
| Q-5 | Smart App Control en la máquina de desarrollo | 🟢 | Bloquea de forma intermitente `dotnet test` y `dotnet ef`. Funciona compilando las pruebas en una carpeta temporal; para CI usar un agente sin esa política. |

## 5. Funcionalidad e integraciones

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| F-1 | Volver a planificar las cargas anteriores | 🟠 | Las cargas planificadas antes del 10/11/2026 guardaron la polilínea simplificada (OVERVIEW), que puede cortar manzanas. Replanificarlas, o vaciar su `PlannedPolyline` para que el navegador las trace por calles. |
| F-2 | Unificar la importación de materiales | 🟠 | Inventario tiene dos caminos: el botón directo `POST /api/materials/import` (`MaterialImportController`, sin modo «Validar») y el diálogo nuevo `POST /api/imports/materials` (validación previa, todo o nada, plantilla con formato). Dejar solo el segundo. |
| F-3 | Precio congelado en el pedido | 🟠 | El alta de pedidos no guarda el precio de la lista vigente ([CurrentBusinessFlows.md §8](CurrentBusinessFlows.md#8-observaciones-y-brechas-detectadas), #1). |
| F-4 | Integración MAS-Admin | 🟠 | Existe `POST /api/integrations/mas-admin/orders`, pero los pedidos que entran por ahí no pasan por la reserva de Ventas: la etapa de Inventario no vuelve a comprobarla (brecha #4). Definir el contrato definitivo y la conciliación con el ERP. |
| F-5 | Tarjeta de trazabilidad en más pantallas | 🟢 | Hoy solo está en Almacenes. El backend ya admite Material, PriceList, Customer, Supplier, Vehicle, DeliveryOrder, Load y PurchaseOrder: basta `<app-audit-trail entityType="…" [entityKey]="…" />`. |
| F-6 | Origen de traspasos | 🟢 | Se elige el almacén con más existencia, sin considerar distancia ni costo (brecha #2). |
| F-7 | Costo por proveedor | 🟢 | Las compras usan `Material.UnitCost` (brecha #3). |
| F-8 | Rutas de más de 24 paradas | 🟢 | Límite de la matriz de Google; dividir en sub-rutas (brecha #6). |
| F-9 | Prospectos y cotizaciones | 🟠 | El reporte ejecutivo de ventas muestra «Conversión de prospectos: N/D» porque el sistema no registra prospectos ni cotizaciones. Con ese módulo, la conversión = cotizaciones convertidas en venta ÷ cotizaciones emitidas. |
| F-10 | Hora de primera respuesta en tickets | 🟢 | El reporte de IT usa el tiempo hasta la resolución; registrar la primera respuesta permitiría medir el tiempo de respuesta real. |
| F-11 | Habilitar Places API (New) en la llave de navegador | 🟠 | El autocompletado de sucursales la usa; sin ella funciona con el respaldo de Geocoding, con sugerencias menos precisas para negocios. |

## 6. Optimizaciones futuras

| # | Pendiente | Detalle |
|---|---|---|
| O-1 | Persistir coordenadas geocodificadas | Las paradas sin coordenadas se ubican solo en el navegador y en memoria (brecha #5); guardarlas evitaría cuotas de Geocoding y habilitaría el método haversine. |
| O-2 | Caché de trazos por carga | El trazado en navegador se cachea solo en memoria de la pestaña; guardar la geometría en el servidor reduciría llamadas a Directions API. |
| O-3 | Paginación del listado de almacenes | `/admin` devuelve todo y la pantalla filtra en el cliente; suficiente hoy, a revisar si crecen las sucursales. |
| O-4 | Depuración de bitácoras | Tarea programada que archive `AUDITENTRIES`, `ERRORLOGS` y posiciones GPS antiguas. |

---

## Orden sugerido para salir a producción

1. R-1 (versionar) → S-1 (secretos y rotación de la llave) → D-1 (migración).
2. S-2, S-3, S-4, D-2, D-3: configuración por ambiente y publicación.
3. Q-1 y Q-2 en un ambiente de pruebas con datos reales; F-1 (replanificar cargas).
4. S-5, D-4, D-5 y los 🟠 restantes; después, las mejoras 🟢.
