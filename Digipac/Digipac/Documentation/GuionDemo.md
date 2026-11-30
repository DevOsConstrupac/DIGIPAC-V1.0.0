# Guion de demostración · Digipac 1.0.1 Beta

> **Entorno:** solo `DIGIPAC_PRUEBA`, que se abre en **http://localhost:4280** (contenedores `digipac-api-prueba` y
> `digipac-front-prueba`). Producción (`:4200`, `LOGAPI_CON`) y `DIGIPAC_E2E` no se tocan.
> Datos sembrados el 20/11/2026 con `Digipac/e2e/demo/seed_demo.py`, a partir del escenario base `POST /api/dev/demo-data`.

## 0. Preparación (2 minutos)

| Paso | Comando o acción |
|---|---|
| Levantar el entorno | `cd Digipac\e2e\demo` y luego `.\prueba_stack.ps1 up`. Abre http://localhost:4280 o http://127.0.0.1:4280 (solo en este equipo) |
| Presentar desde otra computadora de la oficina | Publica la demo en `0.0.0.0:4280`, abre el firewall y autoriza `http://<IP>:4280/*` en la llave de Google ([Despliegue.md](Despliegue.md#compartir-la-demo-en-la-red-local)) |
| Mapas | La llave del navegador debe tener Geocoding API y los orígenes `http://localhost:4280/*` y `http://127.0.0.1:4280/*` ([NotasDeVersion.md](NotasDeVersion.md)) |
| Volver al inicio antes de cada ensayo | `.\reset_demo.ps1 -To lista` (restaura el respaldo «demo lista», unos 15 s) |
| Usuarios (contraseña `Demo#Digipac2026`) | `direccion.demo@digipac.local` (Dirección) · `contabilidad.demo@` · `ventas.demo@` · `logistica.demo@` · `almacen.demo@` · `chofer.demo@` (todos `@digipac.local`). IT: el usuario administrador del `.env`. |

> En este entorno el **timbrado automático está apagado** (`Cfdi__BackgroundStamping=false`). Así, los CFDI con error
> siguen ahí hasta que pulses «Timbrar ahora».

## 1. Datos disponibles

**Clientes**

| Clave | Cliente | Perfil para la demo |
|---|---|---|
| `DEMO-FREC` | Grupo Constructor Montebello | Frecuente, historial entregado con score 834. Línea de **$200,000 a 45 días** con saldo de $13,754.40, así que tiene crédito disponible. |
| `DEMO-LIM` | Constructora Peninsular del Mayab | Línea de **$80,000 a 30 días** autorizada por Dirección. Saldo de **$69,078 (86 %)**, disponible **$10,922**. |
| `DEMO-PEND` | Inmobiliaria Paseo Norte | Solicitud de línea de **$250,000 a 60 días pendiente de autorización** de Dirección. |
| `DEMO-RED` | Ferretería Ramírez Alcocer | Historial con score 506 y dictamen **desfavorable**, indicador rojo. Tiene una cotización cancelada. |
| `DEMO-CFDI` | Materiales y Acabados del Caribe | Su CFDI A-18 quedó en **Error** porque el PAC no respondió. |
| `DEMO-PTE` | Construcciones Itzaes del Poniente | Contado. Cotización vigente, CFDI cancelado y obras en Caucel y Francisco de Montejo. |
| `CLI-0003` | Público en general | RFC genérico `XAXX010101000`. |

**Sucursales**

| Código | Datos | Serie |
|---|---|---|
| `MTZ` | Matriz Mérida, con existencias de 10 materiales | — |
| `SUC-NTE` | Calle 60 Norte #320, Chuburná de Hidalgo, CP 97205 (21.0108, -89.6145), con existencias | `N` |
| `SUC-PTE` | Calle 59 #1080, Ciudad Caucel, CP 97314 (20.9986, -89.7039). Almacén nuevo sin existencias. | `C` |
| `SUC-ORI` | Calle 20 #295, Vergel III, CP 97173 (20.9539, -89.5677). Almacén nuevo sin existencias. | `V` |

**Ventas y pedidos**

| Folio | Qué es | Estado |
|---|---|---|
| VENTA-000001 | `DEMO-FREC`, contado con tarjeta ****1234, CFDI PUE | Creado |
| VENTA-000002 | `DEMO-FREC`, crédito PPD con anticipo SPEI y abono (REP P-3/P-4) | Pago parcial |
| VENTA-000003 | Público en general, efectivo (block y cal) | **Lista para devolución** |
| VENTA-000004 a 000008 | 5 entregas en la zona Norte, en las cargas #3 y #4 | En tránsito |
| VENTA-000009 | `DEMO-LIM`, crédito de $69,078 | Creado (por validar) |
| VENTA-000010 | `DEMO-PTE`, CFDI A-12 **cancelado** (motivo 02) | Creado |
| VENTA-000011 | `DEMO-FREC`, sale de la cotización COT-000002 | Creado (por validar) |
| VENTA-000012 y 000013 | Obras del Poniente en la **carga #5** (YUC-DEMO-03, chofer.demo, ruta del 21/11/2026) | Asignado |
| VENTA-000014 y 000015 | Las Américas y Gran Santa Fe (Poniente) | **Pendiente de ruteo** |
| VENTA-000016 | `DEMO-CFDI`, CFDI A-18 en **Error** `PAC_UNAVAILABLE` | Creado |
| VENTA-000017 | Mostrador, CFDI A-19 en **Error** `PAC_UNAVAILABLE` | Creado |

**Cotizaciones:** COT-000001 vigente (`DEMO-PTE`, $49,323.20), COT-000002 convertida y COT-000003 cancelada.
**Monitor fiscal:** 16 timbrados (incluye 2 REP), 0 pendientes, 2 con error y 1 cancelado.
**Cuentas por cobrar:** `DEMO-LIM` $69,078 (vence el 20/12/2026) y `DEMO-FREC` $13,754.40 (vence el 03/01/2027).
**Unidades:** YUC-DEMO-01 y 02 (en ruta) y YUC-DEMO-03 (Torton de 10 t, asignada).

## 2. Recorrido recomendado (de la venta al cierre)

| # | Módulo (usuario) | Qué hacer | Qué debe verse |
|---|---|---|---|
| 1 | **Tablero general** `/dashboard` (direccion.demo) | Entrar | La etiqueta `v1.0.1 Beta` junto a «DigiPac · CONSTRUPAC» y los indicadores del día. |
| 2 | **Sucursales** `/branches` (direccion.demo) | Abrir `SUC-PTE`, mover el pin en el mapa | Ficha con dirección, ciudad, estado, CP y coordenadas. Al mover el pin se autocompleta la dirección y aparece el desglose (calle, colonia, CP, país)*. |
| 3 | **Inventario** `/inventory` (almacen.demo) | Comparar MTZ, SUC-NTE y SUC-PTE | MTZ y Norte tienen existencias, Caucel está vacía. Opcional: traspasar 300 blocks de MTZ a SUC-PTE desde Almacenes. |
| 4 | **Clientes** `/customers` (contabilidad.demo) | Abrir `DEMO-LIM` → Historial crediticio; luego `DEMO-CFDI` y `DEMO-RED` | Sin consulta al buró: `DEMO-LIM` tiene un reporte de Buró **entregado** (score 838, PDF descargable). `DEMO-CFDI` tiene referencias **sin score** y `DEMO-RED` un dictamen desfavorable. «Calcular línea sugerida» propone la línea con ese historial. Opcional: registrar uno nuevo con PDF para «Edificaciones Yucatán». |
| 5 | **Clientes → Líneas de crédito pendientes** (direccion.demo) | `DEMO-PEND`, $250,000 a 60 días: escribir un motivo y pulsar **Autorizar** | La solicitud pasa a Autorizada y el cliente queda con su línea (control de cuatro ojos). |
| 6 | **Ventas → Cotizaciones** `/sales` (ventas.demo) | COT-000001 (`DEMO-PTE`), **Convertir en venta** con pago SPEI y entrega en Caucel | Se genera **VENTA-000018** con CFDI timbrado (UUID). COT-000002 aparece convertida y COT-000003 cancelada. |
| 7 | **Ventas** (ventas.demo) | Venta a crédito a `DEMO-LIM` por unos $15,000 | Muestra el historial vigente (favorable · score 838). La evaluación responde **Limitada: se aprueba hasta $10,922** y pide cubrir la diferencia con anticipo. Ya no se pide la autorización del buró. |
| 8 | **Pedidos pendientes** `/pending-orders` (cada etapa con su rol: ventas.demo → almacen.demo → logistica.demo; o IT para todas) | VENTA-000011: validar → inventario → logística | El pedido avanza por etapas hasta «Pendiente de ruteo», con su historial. |
| 9 | **Planificación de rutas** `/routes` (logistica.demo) | Filtrar el Poniente y elegir VENTA-000014 y 000015 (y la 000011 si ya se validó), **Crear planificación** | Paradas ordenadas en el mapa con la trayectoria. Asignar una unidad disponible. |
| 10 | **Cargas** `/loads` (logistica.demo) | Abrir la carga #5 | YUC-DEMO-03 con chofer.demo y 2 paradas (Caucel y Francisco de Montejo) para el 21/11. |
| 11 | **Tracking** `/tracking` | Ver las cargas #3 y #4 | Unidades en tránsito en la zona Norte y las entregas pendientes de VENTA-000004 a 000008. |
| 12 | **Contabilidad → Monitor fiscal SAT** `/accounting` (contabilidad.demo) | En A-18 pulsar **Detalle** | El detalle se abre **dentro de la fila**: importes, intentos, PAC, el error `PAC_UNAVAILABLE` y el formulario de corrección del receptor. |
| 13 | ídem | **Timbrar ahora** en A-18 y luego en A-19 | Ambos pasan a Timbrada con UUID y los contadores cambian de 2 con error a 0. |
| 14 | ídem | Abrir A-12 y P-3, descargar XML/PDF | A-12 aparece Cancelado (motivo 02). P-3 es un complemento de pago (REP) del crédito PPD. |
| 15 | **Contabilidad → Cuentas por cobrar** | `DEMO-FREC`: registrar un abono de $5,000 por SPEI | El saldo baja y se emite un REP nuevo. Revisar el semáforo y los vencimientos de `DEMO-LIM` (20/12). |
| 16 | **Contabilidad → Devoluciones** | VENTA-000003: devolver 20 blocks con reembolso en efectivo | Se emite y timbra una nota de crédito (CFDI tipo E) y el reembolso entra al corte de caja. |
| 17 | **Contabilidad → Corte de caja** | Arqueo y cierre de la Matriz | Totales de efectivo, tarjeta y SPEI del día, más la devolución. |
| 18 | **Contabilidad → Reporte fiscal** | Exportar PDF y Excel | Reporte con ventas, IVA y el estatus de los CFDI. |

\* El autocompletado del pin requiere **Geocoding API** en la llave del navegador y que `http://localhost:4280/*` esté
autorizado (Pendientes F-11). Sin eso, el pin fija las coordenadas y avisa `REQUEST_DENIED`.

Si la demo es **otro día distinto del 21/11/2026**, la carga #5 queda con fecha pasada o futura. En ese caso muestra la
creación de una carga en vivo en el paso 9 y presenta la #5 solo como ejemplo.

## 3. Revertir o limpiar

| Necesidad | Comando (desde `Digipac\e2e\demo`) |
|---|---|
| Repetir la demo desde el inicio | `.\reset_demo.ps1 -To lista` |
| Quitar todo lo sembrado el 20/11 (volver al estado previo) | `.\reset_demo.ps1 -To pre` |
| Además, apagar el entorno de pruebas | `.\reset_demo.ps1 -To pre -KeepStopped` o `.\prueba_stack.ps1 down` |
| Volver a sembrar (idempotente) | `.\prueba_stack.ps1 up` y luego `python seed_demo.py`. Para los CFDI con error: `.\prueba_stack.ps1 up -PacOutage`, después `python seed_demo.py cfdi_outage` y por último `.\prueba_stack.ps1 up`. Si restauraste `pre`, borra antes `demo_state.json`. |

Respaldos dentro de `digipac-sqlserver` (volumen `digipac-sqlserver-data`): `/var/opt/mssql/backup/DIGIPAC_PRUEBA_pre_demo_20261120.bak`
y `DIGIPAC_PRUEBA_demo_lista_20261120.bak`. `reset_demo.ps1` restaura **solo** `DIGIPAC_PRUEBA` y no reinicia SQL Server.
