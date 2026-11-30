<!-- Documento generado para exportar a PDF. Tipografía recomendada al exportar: Roboto Flex. -->

# DigiPac · Versión 1.0.1 Beta · Fase 1

## Documentación integral del sistema

> **Sistema de automatización del flujo de trabajo empresarial de Construpac**  
> Manual de usuario por rol, arquitectura, seguridad, flujos de negocio, contabilidad y facturación, modelo de datos, API, pruebas y despliegue.

| Ficha del documento |  |
|---|---|
| Sistema | DigiPac (antes LOGAPI-CON) |
| Versión | **1.0.1 Beta** |
| Fase | Fase 1 · pre-producción |
| Fecha | 20 de noviembre de 2026 |
| Cliente | Construpac · Mérida, Yucatán |
| Clasificación | Confidencial · uso interno |
| Elaboró | **Ing. Ikbal Matus Estrada** |

**Cómo leer esta edición.** Esta es la actualización del documento «DigiPac 1.0.0 Beta · Fase 1» (rev. 2, 12/11/2026). Se conservan su estructura, tono y contenido vigente. Las marcas indican qué cambió:

| Marca | Significado |
|---|---|
| **[NUEVO · 1.0.1]** | Sección, tabla o módulo que no existía en la edición anterior. |
| **[ACTUALIZADO · 1.0.1]** | Sección existente con datos modificados para reflejar el código vigente. |
| Sin marca | Contenido que sigue igual que en la edición anterior. |

*Elaboró: Ing. Ikbal Matus Estrada · DigiPac · Documentación integral · 1.0.1 Beta · Fase 1*

---

## Tabla de contenido

- **—** · Acerca de DigiPac **[ACTUALIZADO · 1.0.1]**
- **—** · Nuestros módulos **[ACTUALIZADO · 1.0.1]**
- **—** · Estado de la Fase 1 (F.O.D.A.) **[ACTUALIZADO · 1.0.1]**
- **—** · Equipo y roles **[ACTUALIZADO · 1.0.1]**
- **—** · Historia e hitos **[ACTUALIZADO · 1.0.1]**
- **—** · Flujo del pedido
- **1.1** · Primeros pasos **[ACTUALIZADO · 1.0.1]**
- **1.2** · Matriz de acceso por rol **[ACTUALIZADO · 1.0.1]**
- **1.3** · Manual · Administrador **[ACTUALIZADO · 1.0.1]**
- **1.4** · Manual · Dirección **[ACTUALIZADO · 1.0.1]**
- **1.5** · Manual · IT **[ACTUALIZADO · 1.0.1]**
- **1.6** · Manual · Ventas **[ACTUALIZADO · 1.0.1]**
- **1.7** · Manual · Inventario **[ACTUALIZADO · 1.0.1]**
- **1.8** · Manual · Compras **[ACTUALIZADO · 1.0.1]**
- **1.9** · Manual · Almacén
- **1.10** · Manual · Logística **[ACTUALIZADO · 1.0.1]**
- **1.11** · Manual · Supervisor
- **1.12** · Manual · Chofer
- **1.13** · Manual · Contabilidad **[NUEVO · 1.0.1]**
- **1.14** · Estatus del pedido
- **1.15** · Mensajes y preguntas frecuentes **[ACTUALIZADO · 1.0.1]**
- **1.16** · Entorno de demostración **[NUEVO · 1.0.1]**
- **2.1** · Arquitectura del sistema **[ACTUALIZADO · 1.0.1]**
- **2.2** · Seguridad y control de acceso **[ACTUALIZADO · 1.0.1]**
- **2.3** · Lógica de negocio · Ventas, cotizaciones y cobranza **[ACTUALIZADO · 1.0.1]**
- **2.4** · Lógica de negocio · Flujo de pedidos
- **2.5** · Lógica de negocio · Inventario, compras y almacenes **[ACTUALIZADO · 1.0.1]**
- **2.6** · Lógica de negocio · Logística, rutas y flota **[ACTUALIZADO · 1.0.1]**
- **2.7** · Lógica de negocio · IT, auditoría, correo y reportes **[ACTUALIZADO · 1.0.1]**
- **2.8** · Contabilidad y facturación CFDI 4.0 **[NUEVO · 1.0.1]**
- **2.9** · Área comercial · Clientes, crédito e insumos **[NUEVO · 1.0.1]**
- **2.10** · Sucursales, contexto de trabajo y pin en el mapa **[NUEVO · 1.0.1]**
- **2.11** · Casos de uso **[ACTUALIZADO · 1.0.1]**
- **2.12** · Modelo de datos **[ACTUALIZADO · 1.0.1]**
- **2.13** · Diccionario de datos **[ACTUALIZADO · 1.0.1]**
- **2.14** · API REST · Contratos de endpoints **[ACTUALIZADO · 1.0.1]**
- **2.15** · Pruebas realizadas y resultados **[ACTUALIZADO · 1.0.1]**
- **2.16** · Despliegue y configuración **[ACTUALIZADO · 1.0.1]**
- **2.17** · Pendientes y lista de verificación para producción **[ACTUALIZADO · 1.0.1]**
- **2.18** · Hoja de ruta **[ACTUALIZADO · 1.0.1]**
- **A** · Anexo A · Catálogo de pruebas de backend **[ACTUALIZADO · 1.0.1]**
- **B** · Anexo B · Catálogo de pruebas de frontend **[ACTUALIZADO · 1.0.1]**

---

## Control del documento **[ACTUALIZADO · 1.0.1]**

| Campo | Valor |
|---|---|
| Título | Documentación integral de DigiPac |
| Sistema | DigiPac (antes LOGAPI-CON) |
| Versión del software | **1.0.1 Beta** |
| Fase | Fase 1 · pre-producción |
| Fecha de emisión | 20 de noviembre de 2026 |
| Organización | Construpac |
| Elaboró | **Ing. Ikbal Matus Estrada** |
| Clasificación | Confidencial · uso interno |
| Repositorio | Digipac/ (API .NET 10, frontend Angular 21, pruebas xUnit, Vitest y E2E; Docker Compose) |
| Fuente de verdad | Código vigente y Digipac/Documentation (NotasDeVersion, Contabilidad, Comercial, Logistica, MatrizDeRoles, Despliegue, ValidacionYPruebas, Pendientes, GuionDemo, DatosMuestra) |

### Historial de revisiones

| Revisión | Fecha | Cambios |
|---|---|---|
| 0.9 | 08/11/2026 | Arquitectura, flujos y casos de uso CU-01 a CU-12. |
| 1.0 | 11/11/2026 | Consolidado corporativo, renombre a Digipac y validación técnica. |
| 1.0.0 Beta | 12/11/2026 | Documento integral: manual por rol, modelo de datos, API, pruebas y reportes en diapositivas. |
| 1.0.0 Beta · rev. 2 | 12/11/2026 | Gobernanza de roles de 4 niveles, Dirección (Direction), arranque autónomo y 445 pruebas en verde. |
| **1.0.1 Beta** | **20/11/2026** | **Contabilidad y facturación CFDI 4.0, área comercial (clientes, crédito, cotizaciones), sucursales con pin, ruteo por zona, rol Contabilidad, entornos :4200 y :4280, Monitor fiscal con detalle por fila, 383/383 + 206/206 pruebas.** |

> **Aviso de confidencialidad.** Este documento describe la operación interna y la arquitectura de DigiPac. Su contenido es propiedad de Construpac y no debe compartirse fuera de la organización sin autorización de Dirección. Incluye contraseñas de demostración que existen solo en la base `DIGIPAC_PRUEBA`.

### Aprobaciones

| Elaboró | Revisó | Autorizó |
|---|---|---|
| **Ing. Ikbal Matus Estrada** | Área de IT · Construpac | Dirección · Construpac |
| Desarrollo de DigiPac |  |  |
| Firma: ____________________ | Firma: ____________________ | Firma: ____________________ |
| Fecha: ___ / ___ / ______ | Fecha: ___ / ___ / ______ | Fecha: ___ / ___ / ______ |

---

## Resumen de cambios de esta edición **[NUEVO · 1.0.1]**

| Área | Qué cambió | Dónde se documenta |
|---|---|---|
| Versión | DigiPac pasa a **1.0.1 Beta** (19/11/2026). Etiqueta discreta `v1.0.1 Beta` junto a «DigiPac · CONSTRUPAC», encima de «Panel Principal». | 1.1, 2.1, 2.16 |
| Entornos | Producción local en `http://localhost:4200` (`LOGAPI_CON`) y demostración/pruebas en `http://localhost:4280` y `http://127.0.0.1:4280` (`DIGIPAC_PRUEBA`). Scripts `prueba_stack.ps1`, `seed_demo.py`, `reset_demo.ps1 -To lista` y `GuionDemo.md`. | 1.16, 2.16 |
| Contabilidad y facturación | Módulo nuevo (17/11): CFDI 4.0 vía PAC (Sandbox), evaluación de crédito, CxC con REP, corte de caja, pólizas, reporte fiscal, devoluciones con nota de crédito E, conciliación bancaria, timbrado idempotente. | 1.13, 2.8 |
| Monitor fiscal SAT | El detalle de cada CFDI se despliega **dentro de su propia fila**, justo debajo del comprobante: importes, intentos y error de timbrado, PAC, corrección del receptor y cancelación. Botón «Detalle»/«Ocultar»; abrir otro cierra el anterior. | 1.13, 2.8.3 |
| Área comercial | Clientes con frecuencia, buró en tiempo real y autorización de buró; líneas de crédito con autorización de Administración o Dirección; cotizaciones que se convierten en venta facturada; Historial de ventas como pestaña de Ventas. | 2.3, 2.9 |
| Sucursales | Módulo `/branches` con aislamiento por sucursal (`X-Branch-Context`) y mapa con pin. **1.0.1:** el pin reemplaza dirección, ciudad o municipio, estado, CP y coordenadas; campo Estado visible; resumen de lo detectado por Google; domicilio antes que *plus code*; aviso `REQUEST_DENIED` sin Geocoding API. | 2.10 |
| Logística | Una carga por zona de ruteo, coordenadas inválidas corregidas con Google, óptimo exacto hasta 8 paradas, pines S/R, alternativa sin vías rápidas. | 2.6 |
| Roles | Nuevo rol **Contabilidad** (`Accounting`, alcance global). Matriz de 18 módulos × 11 roles. Excepciones al modo consulta: sucursales, líneas de crédito y datos muestra. | 1.2, 2.2 |
| Inventario | Inventario edita el catálogo (`MaterialCatalogWrite`), baja masiva segura, auditoría de inventario e insumos de oficina. | 2.5 |
| Correo | Diagnóstico y prueba de SMTP para IT; `SMTP_*` en `.env` aplicado recreando solo `digipac-backend`; `PUBLIC_URL` en `:4200`. | 2.7, 2.16 |
| Despliegue | Docker Compose con imágenes `digipac-api:1.0.1` y `digipac-front:1.0.1`; respaldo `COPY_ONLY` de `LOGAPI_CON` antes de migraciones; Google Cloud con Maps JavaScript, Geocoding, Places (New) y Directions. | 2.16 |
| Pruebas | **383/383** backend, **206/206** frontend (38 archivos), compilación de producción sin errores, **33/33** pasos E2E contra SQL Server. | 2.15 |
| Pendientes | Nuevos bloques C (contabilidad), K (comercial), M (mapas y correo), E (demo); F-11 (Geocoding API y dominios) y F-12 (colonia y país). | 2.17 |
| Casos de uso | Se adopta la numeración del código: CU-31 a CU-46 (contabilidad, comercial, sucursales, mapas y correo). Se agregan CU-47 y CU-48. Los CU-31 y CU-32 de la edición anterior pasan a **CU-49** y **CU-50**. | 2.11 |
| Numeración del manual | Se agrega el manual del rol Contabilidad (1.13). «Estatus del pedido» pasa a 1.14 y «Mensajes y preguntas frecuentes» a 1.15. Se agrega 1.16, «Entorno de demostración». | Parte I |

---

## Acerca de DigiPac **[ACTUALIZADO · 1.0.1]**

DigiPac es la plataforma interna con la que Construpac automatiza su flujo de trabajo de punta a punta: desde que Ventas cotiza o registra un pedido hasta que el chofer entrega el material, Supervisión cierra la orden y Contabilidad timbra, cobra y concilia.

Antes, cada departamento trabajaba con su propia hoja, llamada o mensaje. DigiPac reemplaza esos traspasos informales por un **flujo único por departamento**: cada pedido siempre tiene un responsable, una tarea clara y un historial de quién hizo qué y cuándo.

La Fase 1 cubre ventas y cobranza, **cotizaciones**, **clientes con buró y líneas de crédito**, **facturación CFDI 4.0**, **cuentas por cobrar**, corte de caja y pólizas, inventario con kárdex y costo promedio, compras, traspasos, **sucursales con aislamiento**, ruteo optimizado por zona, cargas, seguimiento GPS, mesa de ayuda de IT, auditoría y reportes ejecutivos.

> **Propósito.** Que ningún pedido se pierda entre departamentos, que cada entrega y cada factura tengan evidencia, y que Dirección vea el negocio con datos confiables y auditables.

| Problema que resuelve | Cómo lo resuelve |
|---|---|
| Pedidos sin responsable claro ni trazabilidad. | Bandejas por departamento y avisos en tiempo real. |
| Existencias reservadas a mano y ventas sin material. | Reserva, traspaso o compra automática por partida; existencias por almacén en la venta. |
| Rutas armadas sin considerar capacidad, urgencia ni zona. | Optimizador por zona de ruteo con Google Maps. |
| Facturas sin timbrar y cobranza sin control. | CFDI 4.0 al vender, reintento automático, CxC con semáforo y REP. |
| Crédito otorgado sin análisis. | Buró con autorización del cliente, capacidad de pago y autorización de Dirección. |
| Errores del sistema que nadie reportaba. | Tickets automáticos de IT ante errores inesperados. |

**Cifras de la versión 1.0.1 Beta** **[ACTUALIZADO · 1.0.1]**

| Indicador | 1.0.0 Beta rev. 2 | 1.0.1 Beta |
|---|---|---|
| Módulos en el panel | 16 | **18** |
| Roles con permisos propios | 10 | **11** |
| Políticas de autorización | 17 | **34** |
| Endpoints de API REST | 118 | **186** |
| Tablas en SQL Server | 29 | **47** |
| Migraciones aplicadas | 25 | **28** |
| Pruebas automatizadas en verde | 445 | **589** (383 + 206) |
| Pasos E2E contra SQL Server | — | **33** |

## Nuestros módulos **[ACTUALIZADO · 1.0.1]**

El panel principal agrupa los módulos en cuatro secciones, en el orden del flujo de negocio. Cada usuario solo ve las tarjetas de su rol, numeradas 01…N de forma consecutiva. «Historial de ventas» dejó de ser tarjeta: ahora es una pestaña de Ventas (`/sales-history` redirige a `/sales?tab=history`).

### 01 · Comercial

| Módulo | Ruta | Qué hace |
|---|---|---|
| **Ventas** | `/sales` | Venta, Cotizaciones e Historial en pestañas; contado con 5 instrumentos, crédito con buró y CFDI. |
| **Órdenes** | `/orders` | Bandeja de tareas por departamento y detalle con mapa de la ruta. |
| **Listas de precios** | `/price-lists` | Listas por cliente, cliente frecuente, sucursal y temporada, con escalas y simulador. |
| **Dashboard de ventas** | `/sales-dashboard` | Top de materiales, mapa de calor día × hora y comparativo por sucursal. |
| **Clientes** **[NUEVO · 1.0.1]** | `/customers` | Catálogo, frecuencia, buró en tiempo real, autorización de buró y líneas de crédito. |
| **Contabilidad y facturación** **[NUEVO · 1.0.1]** | `/accounting` | Monitor fiscal SAT, CxC, corte de caja, pólizas, devoluciones, conciliación y reporte fiscal. |

### 02 · Operación logística

| Módulo | Ruta | Qué hace |
|---|---|---|
| **Vehículos** | `/vehicles` | Unidades, capacidad, estado y dispositivo GPS. |
| **Cargas** | `/loads` | Cargas manuales y retorno de unidades. |
| **Rutas** | `/routes` | Planeación por zona sobre calles reales, con pines S/R. |
| **Seguimiento** | `/tracking` | Flota en vivo con GPS. |
| **Tablero logístico** | `/logistics` | Estados por chips e incidencias. |

### 03 · Inventario y abasto

| Módulo | Ruta | Qué hace |
|---|---|---|
| **Inventario** | `/inventory` | Catálogo, existencias, kárdex, auditoría, baja masiva e insumos de oficina. |
| **Almacenes** | `/warehouses` | Almacenes y traspasos. |
| **Compras** | `/purchases` | Solicitudes, órdenes y recepciones. |

### 04 · Administración y soporte

| Módulo | Ruta | Qué hace |
|---|---|---|
| **Sucursales** **[NUEVO · 1.0.1]** | `/branches` | Alta y configuración de sucursales con mapa y pin, serie fiscal y sucursal de trabajo. |
| **Usuarios y roles** | `/users` | Cuentas, roles y sucursal. |
| **Soporte técnico** | `/support` | Tickets para todo el personal. |
| **IT y mesa de ayuda** | `/it` | Mesa de ayuda, diagnóstico, correo de recuperación y datos muestra. |

## Estado de la Fase 1 · F.O.D.A. **[ACTUALIZADO · 1.0.1]**

Análisis honesto de DigiPac 1.0.1 Beta: lo que ya funciona y está probado, lo que falta antes de producción y los riesgos a vigilar.

**F · Fortalezas**

- Flujo único por departamento con historial y responsable en cada paso.
- Gobernanza de 4 niveles aplicada en seis capas, con aislamiento por sucursal.
- 589 pruebas automatizadas en verde (383 de backend y 206 de frontend) y 33 pasos E2E contra SQL Server.
- Facturación CFDI 4.0, CxC, corte de caja y pólizas integrados a la venta.

**D · Debilidades**

- El PAC, el buró y la pasarela siguen en modo Sandbox.
- Verificación visual pendiente de mapas y del guion de demostración en navegador.
- Dos caminos de importación de materiales.
- Colonia y país de la sucursal se guardan dentro del texto de la dirección.

**O · Oportunidades**

- Reemplazar por completo a MAS-Admin como sistema central de operación.
- Integraciones de Contaduría, cuentas por pagar y Finanzas (Fase 2).
- Indicador de conversión de cotizaciones en el reporte ejecutivo.
- App de chofer con GPS continuo.

**A · Amenazas**

- Secretos visibles en el historial del repositorio: rotarlos antes de producción.
- Geocoding API sin habilitar en la llave del navegador (REQUEST_DENIED).
- Contraseñas de la demo publicadas en la documentación: compartir el puerto 4280 solo en red interna.
- Configuración de producción (JWT, CORS, HTTPS, PAC real) por definir.

## Equipo y roles **[ACTUALIZADO · 1.0.1]**

Once roles en cuatro niveles. IT tiene el control total; Administración y Dirección operan en modo consulta; los roles operativos trabajan en su módulo y su sucursal. **Contabilidad** es el rol nuevo de esta edición.

| Rol | Identificador | Función |
|---|---|---|
| **Administrador** | `Administrator` | Visibilidad ejecutiva en modo consulta: ve todos los módulos operativos y comerciales, además de «Usuarios y roles» e «IT y mesa de ayuda», sin poder crear, editar ni eliminar registros. |
| **Dirección** | `Direction` | Visibilidad ejecutiva del negocio en modo consulta: todos los módulos operativos y comerciales, tableros y reportes ejecutivos, sin modificar registros. |
| **IT** | `IT` | Nivel de control total: único rol que lee, crea, edita, elimina y configura en los 16 módulos, administra todas las cuentas y atiende la mesa de ayuda. |
| **Ventas** | `Sales` | Registra las ventas, cobra, da seguimiento a los saldos y valida los pedidos antes de enviarlos a Inventario. |
| **Inventario** | `Inventory` | Cuida las existencias: valida que el material del pedido esté disponible, gestiona traspasos, almacenes y solicitudes de compra. |
| **Compras** | `Purchasing` | Convierte las necesidades de material en órdenes de compra, negocia con proveedores y controla su aprobación. |
| **Almacén** | `Warehouse` | Opera el piso del almacén: surte y confirma la carga física, recibe compras en patio y consulta existencias, sin ver importes ni costos. |
| **Logística** | `Logistics` | Planea y ejecuta la distribución: valida datos de entrega, arma rutas y cargas, prepara el material y reprograma lo que no se entregó. |
| **Supervisor** | `Supervisor` | Punto de control de calidad: autoriza la salida de cada carga y cierra los pedidos entregados. |
| **Chofer** | `Driver` | Ejecuta la ruta asignada y documenta cada entrega con evidencia fotográfica. |
| **Contabilidad** **[NUEVO · 1.0.1]** | `Accounting` | Rol operativo con alcance global de sucursales: factura y timbra los CFDI, administra cuentas por cobrar, corte de caja, pólizas, devoluciones, conciliación bancaria y el reporte fiscal. |

> **Administración de cuentas.** Solo IT da de alta usuarios, cambia roles (incluido Dirección), activa o desactiva cuentas y entrega enlaces de restablecimiento. Administración consulta «Usuarios y roles»; Dirección no tiene acceso a ese módulo.

## Historia e hitos **[ACTUALIZADO · 1.0.1]**

| # | Fecha | Hito | Qué incluyó |
|---|---|---|---|
| 1 | 15/10/2026 | **Esquema inicial** | Base de datos SQL Server, pedidos e historial de estatus. |
| 2 | 19-28/10/2026 | **Flota, acceso y entregas** | Vehículos, usuarios JWT, cargas, entregas parciales y evidencias. |
| 3 | 02-09/11/2026 | **Operación integral** | Flujo por departamento, precios, telemetría, IT, ventas multi-partida, auditoría y zonas. |
| 4 | 10-12/11/2026 | **DigiPac 1.0.0** | Renombre oficial, almacenes georreferenciados, gobernanza de 4 niveles y arranque autónomo. |
| 5 | 17-18/11/2026 | **Contabilidad y comercial** | CFDI 4.0, CxC, crédito, cotizaciones, clientes, sucursales, devoluciones y conciliación. |
| 6 | 19-20/11/2026 | **DigiPac 1.0.1 Beta** | Monitor fiscal con detalle por fila, pin de sucursales, ruteo por zona y entorno de demostración. |

**Migraciones de base de datos aplicadas (28).** Además de las 24 de la versión 1.0.0, se aplicaron:

25. `RenameOwnerRoleToDirection`
26. `AddAccountingCfdiAndReceivables` **[NUEVO · 1.0.1]**
27. `AddQuotesCustomerCreditAndOfficeSupplies` **[NUEVO · 1.0.1]**
28. `AddBranchesReturnsReconciliationAndBureauConsent` **[NUEVO · 1.0.1]**

> Al arrancar, la API aplica sola las migraciones pendientes y siembra de forma idempotente el usuario IT inicial (`Data/DatabaseInitializer.cs`, usuario `it@digipac.com`). En la 1.0.1 pasaron de 25 a 28 en `LOGAPI_CON`, todas aditivas, con respaldo previo `LOGAPI_CON_pre_1.0.1_20261119.bak`.

## Flujo del pedido

Seis pasos para que una venta llegue al cliente con trazabilidad completa.

| Paso | Departamento | Qué hace |
|---|---|---|
| 1 | Ventas | Cotiza o registra la venta, cobra y valida el pedido (se timbra el CFDI). |
| 2 | Inventario | Confirma la existencia del material. |
| 3 | Logística y Almacén | Valida datos, rutea por zona y prepara la carga. |
| 4 | Supervisión | Verifica la carga y autoriza la salida. |
| 5 | Chofer | Entrega con evidencia fotográfica. |
| 6 | Cierre | Supervisión revisa y finaliza el pedido. |

- **Un responsable siempre:** cada estatus pertenece a un solo departamento.
- **Historial obligatorio:** devolver, cancelar y entregar parcial exigen motivo.
- **Avisos en tiempo real:** el siguiente departamento recibe un aviso en la campanita (SignalR).
- **Excepciones:** entrega parcial y pedido devuelto regresan a Logística; cancelar libera las reservas, cancela la CxC y los CFDI que nunca llegaron al SAT, y revierte las pólizas (un CFDI ya timbrado queda marcado «Pedido cancelado» para cancelarlo con motivo 03). IT puede actuar en cualquier etapa.

---

# Parte I · Manual de usuario

Primeros pasos, matriz de acceso, una guía paso a paso para cada uno de los once roles y el entorno de demostración.

## 1.1 Primeros pasos **[ACTUALIZADO · 1.0.1]**

### Iniciar sesión

1. Abre DigiPac en el navegador y escribe tu usuario y tu contraseña.
2. Verás el panel principal con los módulos de tu rol, agrupados en Comercial, Operación logística, Inventario y abasto, y Administración y soporte. Las tarjetas se numeran 01, 02, 03… en el orden del flujo.
3. La sesión dura 30 minutos. Si IT desactiva tu cuenta o cambia tu rol, la sesión se cierra sola en menos de 30 segundos y vuelves al inicio.
4. Después de 10 intentos fallidos en un minuto el sistema pide esperar (protección contra robo de cuentas).

### Recuperar tu contraseña

1. En la pantalla de inicio elige «¿Olvidaste tu contraseña?» y escribe tu usuario o tu correo.
2. Si tu cuenta tiene correo, recibirás un enlace de un solo uso. Si no, IT recibe un ticket, verifica tu identidad en persona y te entrega el enlace.
3. La nueva contraseña debe tener de 12 a 128 caracteres, letras y números, no contener tu usuario y ser distinta de la actual.

### Campanita de avisos

1. La campanita de la barra superior se actualiza en tiempo real cuando un pedido llega a tu departamento.
2. Al abrir un aviso entras directo a la interfaz de trabajo del pedido. Puedes marcar uno o todos como leídos.

### Soporte técnico

1. Cualquier usuario puede usar «Soporte» para reportar una falla: título (5 a 150 caracteres), descripción (10 a 4,000), prioridad, categoría y, si aplica, la sucursal.
2. El ticket aparece en «Mis tickets» con su folio TK-xxxxxx y avanza por las etapas de IT hasta resolverse.
3. Si el sistema tiene un error inesperado, verás un folio de rastreo y el aviso «IT ya recibió el ticket»: no hace falta levantarlo a mano.

### Reporte ejecutivo en PDF

1. En IT, Ventas, Logística, Inventario y Compras aparece el botón «Reporte PDF».
2. Elige el periodo (últimos 30 o 90 días, mes en curso, mes anterior o fechas propias) y pulsa «Generar PDF».
3. Se descarga una presentación con indicadores, gráficas, detalle y una constancia de auditoría con huella SHA-256.

### Versión y sucursal de trabajo **[NUEVO · 1.0.1]**

1. En el Panel Principal, junto a «DigiPac · CONSTRUPAC», aparece la etiqueta discreta **`v1.0.1 Beta`**. Indica la versión instalada; al pasar a la versión estable dejará de decir «Beta».
2. Si tu rol es de sucursal (Ventas, Inventario, Compras, Almacén, Logística, Supervisor o Chofer) solo ves y operas tu sucursal.
3. IT, Administración, Dirección y Contabilidad ven el consolidado o eligen una **sucursal de trabajo** en Sucursales; mientras esté elegida, el sistema los trata como usuarios de esa sucursal.

> **Clientes:** en la pantalla de inicio, «Consulta tu pedido» muestra estatus, partidas, total y saldo con celular y folio, sin cuenta (20 consultas por minuto). **Seguridad:** no compartas tu usuario y cierra sesión en equipos compartidos.

## 1.2 Matriz de acceso por rol **[ACTUALIZADO · 1.0.1]**

Qué módulos ve cada rol y con qué alcance. El servidor aplica las mismas reglas: aunque alguien escriba la dirección a mano, la API responde 403 si no tiene permiso.

| Nivel | Nombre | Roles | Qué puede hacer |
|---|---|---|---|
| 1 | Control total | IT | Único rol con lectura, escritura, edición, eliminación y configuración técnica en los 18 módulos, incluidos «Usuarios y roles» e «IT y mesa de ayuda». Única cuenta que administra usuarios y atiende la mesa de ayuda. |
| 2 | Visibilidad ejecutiva | Administrador | Ve todos los módulos operativos y comerciales y además consulta «Usuarios y roles» e «IT y mesa de ayuda». Solo lectura y reportes PDF, con dos excepciones: autorizar líneas de crédito y configurar sucursales. |
| 2 | Visibilidad ejecutiva | Dirección | Ve todos los módulos operativos y comerciales. Solo lectura y reportes PDF, con las mismas dos excepciones. No entra, ni por ruta ni por menú, a «IT y mesa de ayuda» ni a «Usuarios y roles». |
| 3 | Accesos operativos acotados | Ventas · Inventario · Compras · Almacén · Logística · Supervisor · Chofer · Contabilidad | Cada rol trabaja solo en su módulo y con los datos que necesita. Los roles de sucursal ven solo su sucursal; Contabilidad tiene alcance global. |

**Leyenda:** **C** control total · **O** opera su función · **L** solo lectura · **R** solo recepción física · **—** sin acceso.

| Módulo | Administrador | Dirección | IT | Ventas | Inventario | Compras | Almacén | Logística | Supervisor | Chofer | Contabilidad **[NUEVO · 1.0.1]** |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Ventas (`/sales`) | L | L | C | O | — | — | — | — | — | — | — |
| Órdenes (`/orders`) | L | L | C | O | O | — | O¹ | O | O | O² | — |
| Listas de precios (`/price-lists`) | L | L | C | L | — | — | — | — | — | — | — |
| Dashboard de ventas (`/sales-dashboard`) | L | L | C | L | — | — | — | — | — | — | — |
| Clientes (`/customers`) **[NUEVO · 1.0.1]** | L⁵ | L⁵ | C | O | — | L | — | L | — | — | O |
| Contabilidad y facturación (`/accounting`) **[NUEVO · 1.0.1]** | L | L | C | — | — | — | — | — | — | — | O |
| Vehículos (`/vehicles`) | L | L | C | — | — | — | — | O | — | — | — |
| Cargas (`/loads`) | L | L | C | — | — | — | L¹ | O | O | — | — |
| Rutas (`/routes`) | L | L | C | — | — | — | — | O | O | — | — |
| Seguimiento (`/tracking`) | L | L | C | — | — | — | — | L | L | L² | — |
| Tablero logístico (`/logistics`) | L | L | C | — | L | — | L | L | L | — | — |
| Inventario (`/inventory`) | L | L | C | L³ | O⁶ | L | L | — | — | — | — |
| Almacenes (`/warehouses`) | L | L | C | — | O | — | — | O | — | — | — |
| Compras (`/purchases`) | L | L | C | — | O | O | R⁴ | — | — | — | — |
| Sucursales (`/branches`) **[NUEVO · 1.0.1]** | O⁷ | O⁷ | C | — | — | — | — | — | — | — | — |
| Usuarios y roles (`/users`) | L | — | C | — | — | — | — | — | — | — | — |
| Soporte técnico (`/support`) | O | O | C | O | O | O | O | O | O | O | O |
| IT y mesa de ayuda (`/it`) | L | — | C | — | — | — | — | — | — | — | — |

- ¹ Almacén consulta las listas de surtido y carga y solo avanza «Preparar carga» y «Confirmar carga en unidad»; no ve importes ni asigna cargas.
- ² El chofer ve solo las órdenes de su carga activa, sin importes.
- ³ Ventas consulta disponibilidad por sucursal sin costo promedio, valor de inventario ni kárdex.
- ⁴ Almacén ve solo las compras aprobadas o recibidas, sin costos ni precios unitarios; su única acción es recibir.
- ⁵ Administración y Dirección consultan Clientes y además autorizan o rechazan las líneas de crédito pendientes (política CreditLineApproval, IT excluido).
- ⁶ Inventario edita el catálogo de materiales (MaterialCatalogWrite), audita y maneja insumos; los ajustes de existencias siguen siendo solo de IT.
- ⁷ Administración y Dirección crean y editan sucursales (excepción documentada al modo consulta).

> **Modo consulta.** Administración y Dirección ven los módulos y descargan reportes PDF, pero cualquier alta, edición o borrado responde 403 `auth.read_only_role`. Pueden marcar sus avisos como leídos, levantar sus propios tickets, consultar disponibilidad o cotización de zona y, **como excepciones documentadas, configurar sucursales y autorizar líneas de crédito**.

### Políticas de autorización del servidor (34) **[ACTUALIZADO · 1.0.1]**

*Supervisión = IT, Administrador y Dirección (estos dos últimos solo en lectura).*

| Política | Roles |
|---|---|
| `ItSupport` | IT, Administrador (consulta) |
| `ItSupportManage` | IT |
| `CanPlanRoutes` | IT, Supervisor, Logística |
| `CanManageUsers` | IT, Administrador (consulta) |
| `CanCreateUsers` | IT |
| `CanChangeUserRoles` | IT |
| `CanChangeUserStatus` | IT |
| `CanResetPasswords` | IT |
| `SalesModule` | Supervisión*, Ventas |
| `SalesHistory` | Supervisión*, Ventas |
| `InventoryRead` | Supervisión*, Inventario, Compras, Almacén, Ventas |
| `InventoryWrite` | IT |
| `MaterialCatalogRead` | Supervisión*, Inventario, Compras, Almacén, Ventas |
| `LogisticsBoard` | Supervisión*, Logística, Supervisor, Inventario, Almacén |
| `WorkflowBulkActions` | IT |
| `PurchasingModule` | Supervisión*, Compras, Inventario, Almacén |
| `PriceListRead` | Supervisión*, Ventas |
| `PriceListWrite` | IT |
| `AccountingModule` | Supervisión*, Contabilidad |
| `AccountingWrite` | IT, Contabilidad |
| `CreditEvaluation` | Supervisión*, Ventas, Contabilidad |
| `ReceivablesWrite` | IT, Contabilidad, Ventas |
| `FiscalDocuments` | Supervisión*, Ventas, Contabilidad |
| `MaterialCatalogWrite` | IT, Inventario |
| `InventoryAudit` | Supervisión*, Inventario |
| `OfficeSuppliesRead` | Supervisión*, Inventario, Compras, Almacén |
| `OfficeSuppliesWrite` | IT, Inventario, Compras |
| `CustomersRead` | Supervisión*, Ventas, Contabilidad, Logística, Compras |
| `CustomersWrite` | IT, Ventas, Contabilidad |
| `CreditLineApproval` | Administrador, Dirección (sin IT) |
| `BranchManagement` | IT, Administrador, Dirección |
| `SalesReturns` | IT, Ventas, Contabilidad |

## 1.3 Manual · Administrador **[ACTUALIZADO · 1.0.1]**

> Visibilidad ejecutiva en modo consulta: ve todos los módulos operativos y comerciales, además de «Usuarios y roles» e «IT y mesa de ayuda», sin poder crear, editar ni eliminar registros.

**Lo que puedes hacer:** Todos los módulos (solo lectura) · Usuarios y roles: consulta · IT y mesa de ayuda: consulta · Reportes PDF de todas las áreas · Soporte técnico: sus propios tickets · Sucursales: alta y edición · Clientes: autorizar líneas de crédito

### Tus tareas paso a paso

1. **Consultar la operación**. Abre cualquier módulo: verás el aviso «Modo consulta» y los botones de alta, edición y borrado ocultos.
2. **Auditar cuentas**. Usuarios y roles › listado de cuentas con rol, estado y sucursal. Las altas, cambios de rol y activaciones las realiza IT.
3. **Revisar la mesa de ayuda**. IT y mesa de ayuda › tablero de tickets y diagnóstico en modo lectura; la asignación y el avance son de IT.
4. **Descargar un reporte ejecutivo**. «Reporte PDF» en IT, Ventas, Logística, Inventario o Compras › periodo › Generar PDF.
5. **Pedir un cambio**. Soporte técnico › levanta tu propio ticket para que IT aplique cualquier alta o ajuste.
6. **Autorizar una línea de crédito** **[NUEVO · 1.0.1]**. Clientes › «Líneas de crédito pendientes de validación» › revisa monto y plazo › Autorizar o Rechazar con motivo. Nadie autoriza su propia solicitud.
7. **Configurar una sucursal** **[NUEVO · 1.0.1]**. Sucursales › Nueva o editar › clave, nombre, dirección con mapa y pin, serie fiscal y almacén principal.

**Reglas importantes**

- Cualquier intento de guardar responde 403 auth.read_only_role, en la pantalla y en la API.
- Solo puede marcar sus avisos como leídos, levantar sus propios tickets y consultar disponibilidad o cotización de zona.

## 1.4 Manual · Dirección **[ACTUALIZADO · 1.0.1]**

> Visibilidad ejecutiva del negocio en modo consulta: todos los módulos operativos y comerciales, tableros y reportes ejecutivos, sin modificar registros.

**Lo que puedes hacer:** Módulos operativos y comerciales (solo lectura) · Dashboard de ventas · Reportes ejecutivos PDF · Soporte técnico: sus propios tickets · Sucursales: alta y edición · Clientes: autorizar líneas de crédito · Sucursal de trabajo

### Tus tareas paso a paso

1. **Revisar el desempeño**. Dashboard de ventas › rango y sucursal › materiales más vendidos, mapa de calor día × hora y comparativo por sucursal.
2. **Descargar un reporte ejecutivo**. «Reporte PDF» en Ventas, Logística, Inventario o Compras › periodo › Generar PDF. Compara contra el periodo anterior de igual duración.
3. **Supervisar la operación**. Órdenes, Tablero logístico y Seguimiento para ver pedidos pendientes, en ruta, entregados e incidencias en vivo, sin actuar sobre ellos.
4. **Pedir un cambio**. Soporte técnico › levanta un ticket para que IT aplique altas, cambios de rol o ajustes.
5. **Autorizar una línea de crédito** **[NUEVO · 1.0.1]**. Clientes › «Líneas de crédito pendientes de validación» › Autorizar o Rechazar con motivo (control de cuatro ojos).
6. **Ubicar una sucursal con el pin** **[NUEVO · 1.0.1]**. Sucursales › editar › haz clic en el mapa o arrastra el pin: se reemplazan dirección, ciudad o municipio, estado, CP y coordenadas, y debajo del mapa aparece lo detectado por Google.
7. **Trabajar como una sucursal** **[NUEVO · 1.0.1]**. Sucursales › elige la sucursal de trabajo: la vista se limita a esa sucursal (X-Branch-Context); sin elegirla ves el consolidado.

**Reglas importantes**

- No tiene acceso, ni por menú ni por URL, a «Usuarios y roles» (/users) ni a «IT y mesa de ayuda» (/it).
- Cualquier intento de guardar responde 403 auth.read_only_role.

## 1.5 Manual · IT **[ACTUALIZADO · 1.0.1]**

> Nivel de control total: único rol que lee, crea, edita, elimina y configura en los 16 módulos, administra todas las cuentas y atiende la mesa de ayuda.

**Lo que puedes hacer:** Control total de los 16 módulos · Usuarios y roles: todas las acciones · IT y mesa de ayuda · Acciones en masa en Órdenes · Altas y ajustes directos de inventario · Listas de precios · Diagnóstico de correo y datos muestra · Sucursales

### Tus tareas paso a paso

1. **Atender un ticket**. IT › tablero › arrastra el ticket entre columnas o usa «Avanzar»; asigna un responsable de IT; al resolver captura la nota de solución.
2. **Investigar un error**. IT › Diagnóstico › busca por folio de rastreo (correlationId), ruta o usuario; revisa la traza y el ticket automático asociado.
3. **Administrar cuentas**. Usuarios › alta, cambio de rol (incluido Dirección), correo, sucursal, activación y enlace de restablecimiento.
4. **Mover varias órdenes a la vez**. Órdenes › seleccionar filas › barra de acciones en masa › destino común. Se aplica todo o nada en una sola transacción.
5. **Ajustar inventario y precios**. Inventario › altas, cargas masivas y ajustes directos; Listas de precios › escalas, vigencia y simulador.
6. **Revisar la salud**. Salud del sistema muestra el estado de base de datos, migraciones y servicios externos; siempre responde aunque un componente falle.
7. **Probar el correo de recuperación** **[NUEVO · 1.0.1]**. IT › Diagnóstico › Correo de recuperación de contraseña › revisa el modo y pulsa «Enviar correo de prueba».
8. **Cargar datos muestra** **[NUEVO · 1.0.1]**. IT › Diagnóstico › Datos muestra › «Cargar datos muestra» (solo en Development; idempotente).

**Reglas importantes**

- No puede quitar el rol ni desactivar la última cuenta IT activa (409 users.last_it) ni modificar su propio rol.
- Los errores 500 abren o agrupan solos un ticket System; con 10 repeticiones sube a prioridad Crítica.

## 1.6 Manual · Ventas **[ACTUALIZADO · 1.0.1]**

> Registra las ventas, cobra, da seguimiento a los saldos y valida los pedidos antes de enviarlos a Inventario.

**Lo que puedes hacer:** Ventas (captura y cobro) · Órdenes: tareas de Ventas · Listas de precios (lectura) · Inventario (lectura, sin costos) · Historial y Dashboard de ventas · Reporte PDF de ventas · Cotizaciones · Clientes (catálogo, buró y solicitud de línea) · Devoluciones

### Tus tareas paso a paso

1. **Registrar una venta**. Ventas › almacén de venta activo › cliente (o contacto con celular de 10 dígitos) › partidas. Para cada partida revisa la disponibilidad y elige surtido: Reservar, Traspaso o Compra.
2. **Cobrar**. Efectivo (indica lo recibido; se calcula el cambio), Tarjeta (autorización de 4 o más caracteres) o Crédito (anticipo opcional menor al total). Al guardar obtienes el folio VENTA-000123.
3. **Cotizar el cargo por zona**. Si la dirección está fuera de Mérida, la captura muestra la zona y el cargo extra (base + costo por km fuera del anillo) antes de cobrar.
4. **Registrar un abono**. «Cobrar saldo pendiente» › buscar la venta › monto, instrumento (efectivo, tarjeta o transferencia) y referencia. Al cubrir el saldo pasa a Pagado.
5. **Validar el pedido**. Órdenes › tu bandeja › «Validar y enviar a Inventario» después de confirmar cliente, dirección, sector, peso y fecha. También puedes cancelar con motivo (libera reservas).
6. **Consultar tabuladores y stock**. Listas de precios › consulta listas y cotiza un material para sucursal, cliente y cantidad. Inventario › disponibilidad por sucursal.
7. **Cotizar y convertir en venta** **[NUEVO · 1.0.1]**. Ventas › Cotizaciones › cliente y partidas › Guardar (COT-000001, vigencia de 1 a 90 días) › cuando el cliente acepta, «Convertir en venta»: se respetan partidas y precios y se timbra el CFDI.
8. **Vender a crédito** **[NUEVO · 1.0.1]**. Cliente candidato a crédito › evaluación de buró (con autorización vigente) › Aprobado, Limitado o Rechazado › anticipo si hace falta › factura PPD y CxC a 30 días.
9. **Consultar existencias del almacén** **[NUEVO · 1.0.1]**. Ventas › «Disponible en este almacén» en cada partida y filtro «Solo con existencia en este almacén».

**Reglas importantes**

- Si una partida o el pago fallan, no se guarda nada de la venta.
- Abono mayor al saldo: rechazado (422). Venta liquidada o cancelada: no admite abonos (409).
- No ve costos (tampoco en el catálogo de materiales) ni el kárdex (403 inventory.kardex_forbidden).
- La tarjeta se captura con los últimos 4 dígitos: se guarda solo ************1234.

## 1.7 Manual · Inventario **[ACTUALIZADO · 1.0.1]**

> Cuida las existencias: valida que el material del pedido esté disponible, gestiona traspasos, almacenes y solicitudes de compra.

**Lo que puedes hacer:** Inventario (consulta, existencias, kárdex) · Órdenes: tareas de Inventario · Almacenes y sucursales · Compras: solicitar y recibir · Tablero logístico · Catálogo de materiales (edición) · Auditoría de inventario · Insumos de oficina

### Tus tareas paso a paso

1. **Validar existencia de un pedido**. Órdenes › «Existencia confirmada · enviar a Logística». Si falta material, «Devolver a Ventas» con motivo.
2. **Consultar el catálogo**. Inventario › Catálogo › 50 materiales por página (25 a 200) › clic en la fila para desplegar la ficha sin perder tu lugar.
3. **Revisar el kárdex**. Inventario › material › kárdex: cada entrada y salida con su costo promedio ponderado.
4. **Aprobar y recibir un traspaso**. Traspasos › Requested › Aprobar › al llegar, Recibir: la reserva se mueve al destino y se registran TransferOut y TransferIn.
5. **Registrar o editar un almacén**. Almacenes › Nuevo o editar › escribe la dirección y elige la sugerencia de Google para llenar ciudad, estado, CP y coordenadas.
6. **Depurar el catálogo** **[NUEVO · 1.0.1]**. Inventario › baja masiva › vista previa (dryRun) › escribe ELIMINAR para confirmar. Con existencia o apartado se bloquea; con historial se retira; sin historial se elimina.
7. **Auditar existencias** **[NUEVO · 1.0.1]**. Inventario › Auditoría › hallazgos (negativos, apartado mayor que la existencia, bajo mínimo, kárdex que no coincide) y exportación a Excel.

**Reglas importantes**

- Alta, edición, baja, cargas masivas y ajustes del catálogo son exclusivos de IT.
- Sacar más de lo disponible responde 422 inventory.insufficient_stock.

## 1.8 Manual · Compras **[ACTUALIZADO · 1.0.1]**

> Convierte las necesidades de material en órdenes de compra, negocia con proveedores y controla su aprobación.

**Lo que puedes hacer:** Compras (solicitudes y órdenes) · Inventario (consulta) · Reporte PDF de compras · Insumos de oficina

### Tus tareas paso a paso

1. **Crear una solicitud**. Compras › Nueva solicitud (SOL-…) › materiales activos y comprables; el proveedor puede quedar pendiente.
2. **Convertir y aprobar**. Vincular proveedor › «Convertir a orden» (OC-…, pendiente de aprobación) › Aprobar.
3. **Cancelar**. Solo sin mercancía recibida y con motivo de 5 o más caracteres; si abastece una venta se resuelve desde ese pedido.
4. **Analizar proveedores**. Reporte PDF de Compras: rendimiento de proveedores, fluctuación de costos y órdenes por autorizar.
5. **Registrar insumos de oficina** **[NUEVO · 1.0.1]**. Inventario › Insumos › entradas, salidas a un área (obligatoria) y ajustes por conteo; alerta «Bajo mínimo».

**Reglas importantes**

- La recepción física la registran Almacén e Inventario.
- Aprobar sin proveedor responde 422; recibir sin aprobar responde 409.

## 1.9 Manual · Almacén

> Opera el piso del almacén: surte y confirma la carga física, recibe compras en patio y consulta existencias, sin ver importes ni costos.

**Lo que puedes hacer:** Órdenes: «Preparar carga» y «Confirmar carga en unidad» · Cargas (consulta) · Compras: recepción física · Inventario (consulta) · Tablero logístico

### Tus tareas paso a paso

1. **Preparar la carga**. Órdenes › tarea «Preparar carga» › abre la orden (sin importes) › «Listo para cargar».
2. **Confirmar la carga en unidad**. Órdenes › «Material cargado · enviar a Supervisión» cuando el material ya está arriba de la unidad.
3. **Consultar cargas**. Cargas › lista de carga y ruta de cada unidad, en modo consulta.
4. **Recibir una compra**. Compras › solo órdenes aprobadas o en recepción › Recibir por línea, nunca más de lo pendiente.

**Reglas importantes**

- No saca pedidos de ruta, no asigna cargas y no levanta solicitudes de compra.
- No ve márgenes, importes, costos de proveedor ni precios unitarios: el servidor los envía en 0.

## 1.10 Manual · Logística **[ACTUALIZADO · 1.0.1]**

> Planea y ejecuta la distribución: valida datos de entrega, arma rutas y cargas, prepara el material y reprograma lo que no se entregó.

**Lo que puedes hacer:** Órdenes: tareas de Logística · Rutas y Cargas · Vehículos · Seguimiento GPS · Tablero logístico · Almacenes

### Tus tareas paso a paso

1. **Liberar a ruteo**. Órdenes › revisa dirección, coordenadas, peso y ventana › «Liberar a ruteo».
2. **Planear rutas automáticas**. Rutas › fecha, almacén de salida y almacén de retorno (obligatorio) › Generar. Revisa en el mapa las rutas por color con flechas de sentido.
3. **Asignar una carga manual**. Cargas › unidad, chofer, pedidos y sucursal o almacén de retorno de la unidad.
4. **Preparar y confirmar la carga**. «Listo para cargar» cuando el material está en andén y «Material cargado · enviar a Supervisión» cuando ya está arriba.
5. **Reprogramar**. Pedidos con entrega parcial o devueltos: «Enviar remanente a ruteo» o «Reprogramar entrega».
6. **Registrar el retorno de la unidad**. Cargas › «Registrar retorno» al llegar al almacén: la unidad se libera para otra ruta.
7. **Planear por zona** **[NUEVO · 1.0.1]**. Rutas › fecha y zona (Norte, Oriente, Sur, Poniente o Centro) › marca los pedidos › Planificar. Una carga nunca mezcla zonas; las coordenadas inválidas se corrigen con Google y la parada sale «Ubicación corregida».

**Reglas importantes**

- Si los pedidos o unidades cambian mientras se calcula la ruta, se responde 409 y no se guarda nada: vuelve a planear.
- La unidad permanece bloqueada hasta registrar su retorno.

## 1.11 Manual · Supervisor

> Punto de control de calidad: autoriza la salida de cada carga y cierra los pedidos entregados.

**Lo que puedes hacer:** Órdenes: tareas de Supervisión · Rutas y Cargas · Seguimiento · Tablero logístico

### Tus tareas paso a paso

1. **Validar una carga**. Órdenes › pedido Cargado › verifica cantidades, estiba y documentos › «Autorizar salida» o «Rechazar carga» con motivo.
2. **Cerrar un pedido**. Pedido Entregado › revisa evidencias fotográficas › «Cerrar pedido» (Finalizado).
3. **Vigilar incidencias**. Tablero logístico › chip «Incidencias / retrasos»: devueltos, parciales y pedidos con fecha vencida.

**Reglas importantes**

- Rechazar exige motivo y regresa el pedido a «Listo para cargar».

## 1.12 Manual · Chofer

> Ejecuta la ruta asignada y documenta cada entrega con evidencia fotográfica.

**Lo que puedes hacer:** Órdenes: solo su carga activa · Seguimiento: mapa de su ruta

### Tus tareas paso a paso

1. **Iniciar la ruta**. Órdenes › pedido autorizado › «Iniciar ruta». Sigue el orden de paradas del mapa.
2. **Entrega completa**. «Entrega completa» › toma al menos una fotografía de evidencia › confirmar.
3. **Entrega parcial**. «Entrega parcial» › peso entregado, nueva fecha y motivo. Logística reprograma el remanente.
4. **No se pudo entregar**. «No se pudo entregar» › motivo. El pedido regresa con la unidad.

**Reglas importantes**

- Solo ve las órdenes vinculadas a su propia carga activa asignada; una orden de otra carga o sin chofer responde 404.
- No ve importes financieros; la posición GPS solo se acepta de la unidad que tiene asignada.

## 1.13 Manual · Contabilidad **[NUEVO · 1.0.1]**

> Rol operativo con alcance global de sucursales: factura y timbra los CFDI, administra cuentas por cobrar, corte de caja, pólizas, devoluciones, conciliación bancaria y el reporte fiscal.

**Lo que puedes hacer:** Contabilidad y facturación (opera) · Clientes (perfil fiscal, buró y crédito) · Evaluación de crédito · Abonos y REP · Soporte técnico

### Tus tareas paso a paso

1. **Revisar el Monitor fiscal SAT**. Contabilidad › Monitor fiscal SAT › filtra por estatus (Timbrada, Error, Cancelada, Pendiente). En cada comprobante pulsa «Detalle»: el detalle se abre dentro de su propia fila, justo debajo, con importes, intentos de timbrado, PAC, el error, la corrección del receptor y la cancelación. «Ocultar» lo cierra y abrir otro cierra el anterior.
2. **Corregir y timbrar**. En un CFDI con Error corrige RFC, nombre, régimen, CP o uso de CFDI (opcionalmente también en el perfil del cliente) y pulsa «Timbrar ahora».
3. **Cancelar un CFDI**. Detalle › Cancelar › motivo SAT 01 a 04 (el 01 exige el UUID que lo sustituye). Con motivo 03 se generan pólizas de reversa y la CxC queda cancelada.
4. **Registrar un abono**. Cuentas por cobrar › cuenta › abono con instrumento y referencia. Se emite y timbra el REP 2.0 relacionado con la factura PPD.
5. **Cerrar el corte de caja**. Corte de caja › sucursal y día › efectivo contado y notas › Cerrar: se congelan los totales por instrumento y la diferencia.
6. **Devolver mercancía**. Devoluciones y notas de crédito › venta timbrada › cantidades y forma de reembolso › se emite la nota de crédito tipo E, el reembolso y el reingreso al inventario.
7. **Conciliar y cerrar el mes**. Conciliación bancaria › importar el CSV del estado de cuenta › conciliación automática › conciliar lotes a mano › cerrar el periodo.
8. **Descargar el reporte fiscal**. Reporte fiscal › periodo y sucursal › PDF o Excel con las 6 secciones obligatorias.

**Reglas importantes**

- Los cambios de crédito en el perfil fiscal quedan «Pendiente de validación» hasta que Administración o Dirección los autorizan.
- En modo Sandbox los UUID no tienen validez ante el SAT; el monitor, el PDF y el reporte lo señalan.

## 1.14 Estatus del pedido

Glosario de los 24 estatus que puede tener un pedido y quién tiene la tarea en cada uno. *(Antes 1.13.)*

```mermaid
stateDiagram-v2
  direction TB
  [*] --> Created: Alta (Ventas)
  state "VENTAS" as V {
    Created --> PendingInventoryValidation: Validar
  }
  state "INVENTARIO" as I {
    PendingInventoryValidation --> PendingLogisticsValidation: Existencia confirmada
  }
  state "LOGÍSTICA" as L {
    PendingLogisticsValidation --> PendingRouting: Liberar a ruteo
    PendingRouting --> Routed: Ruta automática o carga manual
    Routed --> ReadyToLoad: Listo para cargar
    ReadyToLoad --> Loaded: Material cargado
  }
  state "SUPERVISIÓN" as S {
    Loaded --> SupervisorValidated: Autorizar salida
  }
  state "CHOFER" as D {
    SupervisorValidated --> InTransit: Iniciar ruta
    InTransit --> Delivered: Entrega completa (foto)
    InTransit --> PartiallyDelivered: Entrega parcial
    InTransit --> Returned: No entregado
  }
  Delivered --> Finished: Supervisión cierra
  PartiallyDelivered --> PendingRouting: Reprogramar remanente
  Returned --> PendingRouting: Reprogramar
  PendingInventoryValidation --> Created: Devolver (motivo)
  Loaded --> ReadyToLoad: Rechazar carga
  Created --> Cancelled: Cancelar (libera reservas)
  Finished --> [*]
  Cancelled --> [*]
```

| Etiqueta en pantalla | Código | Responsable | Tipo |
|---|---|---|---|
| **Creado** | `Created` | Ventas | Flujo actual |
| **Validado** | `Validated` | Ventas | Flujo actual |
| **Pendiente de validación por inventario** | `PendingInventoryValidation` | Inventario | Flujo actual |
| **Validado por inventario** | `InventoryValidated` | Inventario | Flujo actual |
| **Pendiente de validación por logística** | `PendingLogisticsValidation` | Logística | Flujo actual |
| **Validado por logística** | `LogisticsValidated` | Logística | Flujo actual |
| **Pendiente de ruteo** | `PendingRouting` | Logística | Flujo actual |
| **Ruteado** | `Routed` | Logística | Flujo actual |
| **Listo para cargar** | `ReadyToLoad` | Logística | Flujo actual |
| **Cargado** | `Loaded` | Supervisión | Flujo actual |
| **Validado por supervisión** | `SupervisorValidated` | Chofer | Flujo actual |
| **En ruta** | `InTransit` | Chofer | Flujo actual |
| **Validado por el cliente** | `ClientValidated` | Chofer | Flujo actual |
| **Entregado** | `Delivered` | Supervisión | Flujo actual |
| **Entrega parcial** | `PartiallyDelivered` | Logística | Excepción |
| **Reagendado** | `Rescheduled` | Logística | Excepción |
| **Devuelto** | `Returned` | Logística | Excepción |
| **Finalizado** | `Finished` | — | Terminal |
| **Cancelado** | `Cancelled` | — | Terminal |
| **Especial** | `Special` | — | Terminal |
| **Pendiente de validación** | `PendingValidation` | Logística | Heredado |
| **Planeado** | `Planned` | Logística | Heredado |
| **En preparación** | `InPreparation` | Logística | Heredado |
| **Asignado** | `Assigned` | Logística | Heredado |

> Los estatus **heredados** provienen del flujo anterior; la interfaz ofrece una sola acción para integrarlos al flujo actual vía ruteo.

## 1.15 Mensajes y preguntas frecuentes **[ACTUALIZADO · 1.0.1]**

*(Antes 1.14.)*

| Código | Significado | Qué hacer |
|---|---|---|
| **400** | Solicitud inválida | Algún dato no cumple el formato (celular, cantidades, fechas). |
| **401** | Sin sesión | La sesión expiró o la cuenta cambió. Vuelve a iniciar sesión. |
| **403** | Sin permiso | Tu rol no tiene acceso a esa acción, o tu rol es de solo consulta (auth.read_only_role). |
| **404** | No existe | El registro fue eliminado o el enlace es incorrecto. |
| **409** | Conflicto | Otro usuario cambió el registro o el estado ya no permite la acción. Recarga y reintenta. |
| **422** | Regla de negocio | La acción contradice una regla (abono mayor al saldo, existencia insuficiente). |
| **429** | Demasiados intentos | Espera un minuto antes de reintentar. |
| **500** | Error inesperado | Se abre un ticket automático para IT con el folio de rastreo. |

> Cada error trae un **folio de rastreo** (correlationId). Compártelo con IT: con él se localiza la petición exacta en la bitácora.

### Preguntas frecuentes

**No veo un módulo que necesito**  
Los módulos dependen de tu rol. Pide a IT o a Dirección el cambio de rol; la sesión se renovará sola.

**Me aparece «Tu sesión expiró»**  
La sesión dura 30 minutos o se cerró porque tu cuenta cambió. Vuelve a iniciar sesión.

**Un pedido no aparece en mi bandeja**  
La bandeja solo muestra los pedidos en estatus de tu departamento. Revisa el Tablero logístico o pregunta en qué etapa va.

**No me deja guardar la venta**  
Revisa el mensaje junto al campo: celular de 10 dígitos, partidas sin repetir, existencia suficiente, efectivo mayor o igual al total.

**Aparece un folio de rastreo**  
Es el identificador del error. Si dice que IT ya recibió el ticket, no necesitas hacer nada más.

**La ruta se ve punteada en el mapa**  
Ese tramo no tiene camino por calles conocido; el sistema lo marca para no hacerlo pasar por la ruta real.

**El mapa de Sucursales no llena la dirección al mover el pin** **[NUEVO · 1.0.1]**  
La llave de Google del navegador no tiene habilitada Geocoding API (aviso REQUEST_DENIED). El pin fija las coordenadas; IT debe habilitarla (pendiente F-11).

**El mapa sale gris** **[NUEVO · 1.0.1]**  
El dominio desde el que abriste DigiPac no está autorizado en la llave de Google (RefererNotAllowedMapError). /tracking muestra cuál agregar.

**Un CFDI aparece en «Error»** **[NUEVO · 1.0.1]**  
El PAC no respondió o los datos fiscales del receptor no pasan. Contabilidad abre el «Detalle» en la fila, corrige y pulsa «Timbrar ahora».

**Mi solicitud de crédito sigue «Pendiente»** **[NUEVO · 1.0.1]**  
Las líneas editadas a mano las autoriza Administración o Dirección; quien la solicitó no puede autorizarla.

## 1.16 Entorno de demostración **[NUEVO · 1.0.1]**

Para presentar o ensayar la 1.0.1 sin tocar la operación real existe un entorno aislado: **http://localhost:4280** o **http://127.0.0.1:4280**, con la base `DIGIPAC_PRUEBA`. La producción local sigue en **http://localhost:4200** con `LOGAPI_CON`.

| Paso | Qué hacer |
|---|---|
| Antes de cada ensayo | En `Digipac\e2e\demo`, ejecutar `.\reset_demo.ps1 -To lista` (restaura el estado «demo lista» en unos 15 s). |
| Usuarios | `direccion`, `contabilidad`, `ventas`, `logistica`, `almacen` y `chofer` `.demo@digipac.local`, contraseña `Demo#Digipac2026`. Existen solo en `DIGIPAC_PRUEBA`. |
| Guion | `Digipac/Documentation/GuionDemo.md`: 18 pasos de la venta al cierre (etiqueta `v1.0.1 Beta`, pin con campo Estado, detalle por fila del Monitor fiscal SAT). |
| Timbrado | En la demo el timbrado automático está apagado: los CFDI A-18 y A-19 siguen en Error hasta pulsar «Timbrar ahora». |
| Presentar desde otra computadora | IT publica la demo en `0.0.0.0:4280`, abre el firewall (perfil privado) y autoriza `http://<IP>:4280/*` en la llave de Google (ver 2.16.4). |
| Al terminar | `.\reset_demo.ps1 -To lista` para dejarla lista, o `.\reset_demo.ps1 -To pre` para quitar todo lo sembrado. |

**Recorrido recomendado (resumen del guion)**

| # | Módulo (usuario) | Qué debe verse |
|---|---|---|
| 1 | Tablero (direccion.demo) | Etiqueta `v1.0.1 Beta`. |
| 2 | Sucursales (direccion.demo) | Mover el pin de SUC-PTE autocompleta dirección, ciudad, estado y CP, con el desglose debajo del mapa. |
| 3 | Inventario (almacen.demo) | MTZ y Norte con existencias, Caucel vacía. |
| 4 | Clientes (ventas.demo) | DEMO-FREC (buró 834), DEMO-RED (506) y DEMO-LIM al 86 %. |
| 5 | Líneas pendientes (direccion.demo) | Autorizar DEMO-PEND ($250,000 a 60 días). |
| 6 | Cotizaciones (ventas.demo) | Convertir COT-000001: VENTA-000018 con CFDI timbrado. |
| 7 | Ventas (ventas.demo) | Crédito de $15,000 a DEMO-LIM: «Limitada, hasta $10,922». |
| 8 | Pedidos por etapa | VENTA-000011 hasta «Pendiente de ruteo». |
| 9 | Rutas (logistica.demo) | Planificación del Poniente con VENTA-000014 y 000015. |
| 10 | Cargas | Carga #5 con YUC-DEMO-03 y chofer.demo. |
| 11 | Tracking | Cargas #3 y #4 en tránsito en la Zona Norte. |
| 12 | Monitor fiscal (contabilidad.demo) | Detalle de A-18 dentro de la fila con el error `PAC_UNAVAILABLE`. |
| 13 | Monitor fiscal | «Timbrar ahora» en A-18 y A-19: errores de 2 a 0. |
| 14 | Monitor fiscal | A-12 cancelado (motivo 02) y P-3 como REP. |
| 15 | Cuentas por cobrar | Abono de $5,000 a DEMO-FREC con REP nuevo. |
| 16 | Devoluciones | VENTA-000003: nota de crédito E y reembolso en el corte. |
| 17 | Corte de caja | Arqueo y cierre de la Matriz. |
| 18 | Reporte fiscal | Exportar PDF y Excel. |

> Si la demo es otro día distinto del 21/11/2026, la carga #5 queda con fecha pasada o futura: crea la carga en vivo en el paso 9.

---

# Parte II · Guía para desarrolladores

Arquitectura, seguridad, lógica de negocio, contabilidad, casos de uso, modelo de datos, API, pruebas y despliegue.

## 2.1 Arquitectura del sistema **[ACTUALIZADO · 1.0.1]**

Aplicación web de dos capas: SPA en Angular que consume una API REST en .NET 10 sobre SQL Server, con avisos en tiempo real por SignalR. En la 1.0.1 se publica con **Docker Compose**: Nginx sirve la SPA y reenvía `/api` y `/hubs` al backend en el mismo origen, así que no hace falta CORS adicional al abrir la app por IP o por `127.0.0.1`.

```mermaid
flowchart TB
  subgraph FE["Frontend · Angular 21 (zoneless + signals)"]
    UI["Pantallas por módulo<br/>features/*"] --> SVC["Servicios HTTP<br/>core/services"]
    SVC --> INT["authInterceptor · errorInterceptor<br/>readOnlyInterceptor"]
    RT["RealtimeHub<br/>(WebSocket)"] --> NS["NotificationsService<br/>campanita"]
    MAP["Google Maps<br/>rutas y seguimiento"]
    PDF["pdfmake<br/>reportes PDF"]
  end
  subgraph BE["Backend · ASP.NET Core .NET 10"]
    CTRL["Controllers<br/>31 controladores"] --> SRV["Servicios de dominio"]
    SRV --> WF["Workflow<br/>OrderTransitionService"]
    SRV --> DB[("SQL Server<br/>EF Core 10")]
    WF --> DB
    GEH["GlobalExceptionHandler<br/>ProblemDetails"] --> INC["SystemIncidentService<br/>ticket automático"]
    HUB["NotificationsHub<br/>/hubs/notifications"]
    AUD["AuditInterceptor"] --> DB
  end
  INT -- "HTTPS /api + JWT<br/>X-Correlation-Id" --> ROF["ReadOnlyRoleFilter<br/>modo consulta"]
  ROF --> CTRL
  SRV --> RDV["RoleDataVisibility<br/>recorte de importes y costos"]
  HUB -- "SignalR" --> RT
  CTRL -. "error 500" .-> GEH
  SRV -- "Routes / Matrix / Geocoding" --> GM["Google Maps Platform"]
```

### Capas y responsabilidades **[ACTUALIZADO · 1.0.1]**

| Capa | Responsabilidad | Ubicación |
|---|---|---|
| Controladores | Autorización por rol o política, validación de DTO y traducción HTTP. | `Digipac/Controllers` (44 controladores en 34 archivos) |
| Servicios de dominio | Reglas de negocio, transacciones, folios y cálculos. | `Digipac/Services`, `Services/Reports`, `Services/Imports` |
| Contabilidad **[NUEVO · 1.0.1]** | CFDI 4.0, PAC, crédito, CxC, caja, pólizas, reportes, devoluciones y conciliación. | `Services/Accounting` |
| Workflow | Catálogo de etapas y única puerta de cambio de estatus. | `Digipac/Workflow` |
| Persistencia | EF Core 10, índices, auditoría, auto-migración y siembra idempotente al arrancar. | `Data/AppDbContext.cs`, `Data/DatabaseInitializer.cs`, `Migrations/` |
| Errores | ProblemDetails uniforme, bitácora con TraceId y ticket automático en 500. | `Digipac/Errors` |
| Tiempo real | Hub de SignalR con conexiones por usuario y departamento. | `Digipac/Notifications` |
| Seguridad | Roles en 4 niveles, 34 políticas, filtro de solo lectura, recorte de datos, alcance y contexto de sucursal, IP real detrás del proxy. | `Digipac/Security` |
| Frontend | Angular 21 standalone, signals, interceptores, guards y Tailwind 4. | `Digipac-Front/src/app` |
| Contenedores **[NUEVO · 1.0.1]** | SQL Server 2022, backend y frontend Nginx en la red `digipac-net`. | `docker-compose.yml`, `Dockerfile`s |

### Stack tecnológico y versiones

| Componente | Tecnología | Versión |
|---|---|---|
| Backend | ASP.NET Core Web API | .NET 10 |
| ORM | Entity Framework Core SqlServer | 10.0.12 |
| Base de datos | Microsoft SQL Server | 2022 (contenedor) / LocalDB en desarrollo |
| Pruebas backend | xUnit + EF InMemory | 2.9.3 |
| Frontend | Angular (standalone, signals) | 21.2 |
| Estilos | Tailwind CSS (prefijo tw:) | 4.3.3 |
| Gráficas / PDF | Chart.js / pdfmake | 4.4.7 / 0.2.23 |
| Pruebas frontend | Vitest + jsdom | 4.x |
| Documentos fiscales **[NUEVO · 1.0.1]** | Generadores propios PDF 1.4 y OOXML (sin licencias de terceros) | — |
| Contenedores **[NUEVO · 1.0.1]** | Docker Compose · Nginx | imágenes `digipac-api:1.0.1` y `digipac-front:1.0.1` |
| Mapas | Google Maps Platform (Maps JavaScript, Routes, Directions, Geocoding, Places New) | — |
| Tipografía | Roboto Flex | — |

### Estructura del repositorio

```text
Digipac/
+- Digipac.slnx
+- Digipac/                 # API .NET 10: Controllers, Services (Accounting, Reports, Imports), Workflow, Security,
|                           # Data, Migrations, Database/*.sql, Errors, Notifications, Documentation
+- Digipac.Tests/           # xUnit: 24 clases de prueba + TestSupport
+- Digipac-Front/           # Angular 21 + Tailwind 4 (Dockerfile con ARG APP_VERSION)
+- e2e/                     # run-accounting-e2e.ps1 + accounting.e2e.mjs (33 pasos) y demo/ (scripts de DIGIPAC_PRUEBA)
+- ef-docker.ps1            # dotnet ef dentro de un contenedor (evita el bloqueo de Smart App Control)
docker-compose.yml · .env.example (raíz)
```

> **Regla de oro:** ningún código cambia `DeliveryOrder.Status` directamente. Todo pasa por `OrderTransitionService.ApplyAsync`. **Regla contable:** `SalesAccountingService` es el único punto entre Ventas y Contabilidad: valida crédito y datos fiscales **antes** de cobrar, registra corte, factura, CxC, abonos y pólizas **dentro** de la transacción de la venta y timbra **después** del commit.

## 2.2 Seguridad y control de acceso **[ACTUALIZADO · 1.0.1]**

Defensa en profundidad: autenticación JWT revalidada, autorización por políticas, límites de frecuencia, auditoría, aislamiento por sucursal y errores sin fugas de información.

```mermaid
sequenceDiagram
    autonumber
    actor U as Usuario
    participant W as Angular
    participant A as API
    participant DB as SQL Server
    U->>W: Usuario y contraseña
    W->>A: POST /api/auth/login (máx. 10 intentos/min por IP)
    A->>DB: Buscar usuario
    alt Inexistente, inactivo o contraseña incorrecta
        Note over A: Hash ficticio: el tiempo de respuesta no revela si la cuenta existe
        A-->>W: 401 con mensaje genérico
    else Credenciales válidas
        A-->>W: JWT de 30 min (sub, unique_name, role, jti)
        W->>W: Sesión en sessionStorage y menú según el rol
    end
    loop Cada petición
        W->>A: Authorization: Bearer token
        A->>A: Firma, emisor, audiencia y vigencia
        A->>DB: Estado del usuario (caché 30 s)
        alt Cuenta desactivada o rol cambiado
            A-->>W: 401 y el interceptor cierra la sesión
        else Vigente
            A-->>W: Respuesta según el rol (403 si no tiene permiso)
        end
    end
```

### Autenticación

- JWT de 30 minutos con `sub`, `unique_name`, `role` y `jti`; tolerancia de reloj de 30 s.
- Revalidación del usuario en cada petición (caché de 30 s): cuenta desactivada o rol cambiado responde 401.
- Respuesta con tiempo constante y re-hash automático de contraseñas con formato anterior.
- Recuperación con token aleatorio de un solo uso (vigencia 30 min); solo se guarda su hash SHA-256. La búsqueda del correo no distingue mayúsculas.

### Gobernanza de roles en 4 niveles **[ACTUALIZADO · 1.0.1]**

```mermaid
flowchart TB
    subgraph N1["Nivel 1 · Control total"]
        IT["IT<br/>los 18 módulos"]
    end
    subgraph N2["Nivel 2 · Visibilidad ejecutiva (solo lectura + PDF)"]
        ADM["Administrador<br/>todos los módulos, incluidos Usuarios e IT (lectura)"]
        DIR["Dirección<br/>módulos operativos y comerciales, sin Usuarios ni IT"]
    end
    subgraph N3["Nivel 3 · Accesos operativos acotados"]
        VEN["Ventas<br/>+ Precios, Inventario y Clientes"]
        ALM["Almacén<br/>surtido, carga y recepción, sin importes"]
        CHO["Chofer<br/>solo su carga activa"]
        CON["Contabilidad<br/>alcance global · CFDI, CxC, caja, pólizas"]
        OTR["Inventario · Compras · Logística · Supervisor"]
    end
    IT -->|administra cuentas y configura| N2
    IT -->|administra cuentas y configura| N3
    N2 -.->|consulta, PDF, autoriza crédito y configura sucursales| N3
```

| Capa | Qué hace | Archivo |
|---|---|---|
| 1 · Filtro global de la API | Cualquier POST/PUT/PATCH/DELETE de Administración o Dirección responde 403 auth.read_only_role, salvo los endpoints marcados con [AllowReadOnlyRoles]. | Security/ReadOnlyRoleFilter.cs |
| 2 · Políticas y [Authorize] | Las políticas de escritura contienen solo IT; las listas de escritura de cada controlador ya no incluyen a Administración ni a Dirección. | Security/AppPolicies.cs |
| 3 · Reglas de servicio | El flujo no deja actuar a Administración ni a Dirección (CanAct); Almacén solo avanza (CanExecute); el chofer solo trabaja su carga; solo IT atiende la mesa de ayuda y administra cuentas. | Workflow/*, TicketService, RoleHierarchy |
| 4 · Recorte de datos | Importes en 0 para Almacén y Chofer; costos de compra en 0 para Almacén; costos de inventario en 0 y kárdex bloqueado para Ventas. | Security/RoleDataVisibility.cs |
| 5 · Interceptor del navegador | Si Administración o Dirección intentan una mutación, la petición no sale del navegador y se muestra el mismo 403. | core/interceptors/read-only.interceptor.ts |
| 6 · Interfaz | Guardas de ruta y menú, aviso «Modo consulta», botones de escritura ocultos y columnas de costo ocultas para Almacén y Ventas. | core/security/access.ts |
| 7 · Contexto de sucursal **[NUEVO · 1.0.1]** | Los roles globales eligen una sucursal de trabajo; el front envía `X-Branch-Context` y `UserScope` los trata como usuarios de esa sucursal. Un rol de sucursal que lo envíe es ignorado; uno inexistente responde 400. | `Security/UserScope.cs` |
| 8 · IP real detrás del proxy **[NUEVO · 1.0.1]** | `UseForwardedHeaders` solo confía en loopback y en `ForwardedHeaders:KnownNetworks` (subred `DIGIPAC_SUBNET`, 172.30.10.0/24) con `ForwardLimit = 1`: los límites por IP vuelven a ser por cliente. | `Security/ForwardedHeadersSetup.cs` |
| 9 · Datos de tarjeta **[NUEVO · 1.0.1]** | Solo se guardan los últimos 4 dígitos (`************1234`); `CardMasking.Scrub` enmascara cualquier PAN en referencias, notas y bitácora. | `SalesPayment.MaskedCardNumber` |

```mermaid
flowchart TD
    A["Petición a la API"] --> B{"¿Tiene sesión?"}
    B -- No --> B1["401 · o endpoint anónimo:<br/>login, recuperación, portal"]
    B -- Sí --> C{"¿Método GET o HEAD?"}
    C -- Sí --> E
    C -- No --> D{"¿Rol Administrador<br/>o Dirección?"}
    D -- No --> E{"¿El rol cumple la política<br/>o el Authorize?"}
    D -- Sí --> D1{"¿Endpoint con<br/>AllowReadOnlyRoles?"}
    D1 -- No --> X["403 auth.read_only_role<br/>visibilidad ejecutiva: solo lectura"]
    D1 -- Sí --> E
    E -- No --> Y["403 auth.forbidden"]
    E -- Sí --> F["Reglas de servicio: CanAct, CanExecute,<br/>carga del chofer, soporte IT"]
    F -- Rechaza --> Z["403 workflow.* o ticket.forbidden"]
    F -- Acepta --> G["RoleDataVisibility recorta<br/>importes y costos"]
    G --> H["200 respuesta"]
```

### Excepciones permitidas a los roles de solo lectura **[ACTUALIZADO · 1.0.1]**

| Endpoint | Por qué no es una mutación operativa |
|---|---|
| `POST /api/notifications/{id}/read, /dismiss, /read-all` | Marca o descarta los avisos propios. |
| `POST /api/tickets` | Reportar un problema a IT (solicitud personal). |
| `POST /api/sales/availability` | Consulta de disponibilidad que viaja por POST. |
| `POST /api/zones/quote` | Cotización de zona que viaja por POST. |
| `POST /api/branches, PUT /api/branches/{id}` | Crear y configurar sucursales es función de IT, Administración y Dirección. |
| `POST /api/credit-lines/{id}/approve, /reject` | Autorizar o rechazar líneas de crédito es exclusivo de Administración y Dirección (IT excluido). |
| `POST /api/dev/demo-data` | Carga de datos muestra en Development (IT y Dirección). |
| `POST /api/auth/*, POST /api/diagnostics/errors` | Sesión y reporte automático de errores; son anónimos. |

Una prueba (`Only_the_documented_endpoints_are_open_to_read_only_roles`) falla si alguien agrega otra excepción sin documentarla.

### Límites de frecuencia

| Política | Límite | Endpoint |
|---|---|---|
| login | 10 intentos por minuto por IP | `POST /api/auth/login` |
| password-reset | Límite por IP en los tres pasos | `/api/auth/password-reset/*` |
| client-errors | Reportes de error del navegador | `POST /api/diagnostics/errors` |
| public-orders | 20 consultas por minuto por IP | `POST /api/public/orders/lookup` |
| email-test **[NUEVO · 1.0.1]** | 5 cada 15 minutos por IP | `POST /api/diagnostics/email/test` |

### Errores y trazabilidad

Todas las respuestas de error son **ProblemDetails** con `message`, `errorCode`, `traceId` y `correlationId`. Convención: 400 inválido · 401 sin sesión · 403 sin permiso o modo consulta · 404 no existe · 409 conflicto · 422 regla de negocio · 429 demasiados intentos · 500 inesperado (abre ticket). El `AuditInterceptor` registra cada cambio ocultando contraseñas y tokens.

```mermaid
flowchart TD
    A["Olvidé mi contraseña:<br/>usuario o correo"] --> B["POST /api/auth/password-reset/request<br/>con límite de frecuencia"]
    B --> C{"¿Cuenta existe<br/>y está activa?"}
    C -- No --> Z["Misma respuesta genérica<br/>no revela nada"]
    C -- Sí --> D{"¿SMTP configurado y<br/>la cuenta tiene correo?"}
    D -- No --> T["Ticket a IT: verificar<br/>identidad en persona"]
    D -- Sí --> F["Token aleatorio · se guarda<br/>solo su hash SHA-256"]
    F --> G{"¿Correo enviado?"}
    G -- No --> T
    G -- Sí --> Z
    T --> IT["IT genera el enlace<br/>desde Usuarios"]
    Z --> L["El usuario abre el enlace"]
    IT --> L
    L --> V{"¿Token vigente, sin usar<br/>y cuenta activa?"}
    V -- No --> X["Enlace inválido o vencido"]
    V -- Sí --> P{"Nueva contraseña: 12 a 128 caracteres,<br/>letras y números, sin el usuario<br/>y distinta de la actual"}
    P -- No --> P1["400 auth.reset_weak_password"]
    P -- Sí --> R["Guardar hash y consumir<br/>todos los tokens pendientes"]
```

## 2.3 Lógica de negocio · Ventas, cotizaciones y cobranza **[ACTUALIZADO · 1.0.1]**

`SalesOrderService`, `QuoteService`, `PriceListService`, `MeridaZoning`, `SalesReservationService` y `SalesAccountingService`. Ventas trabaja en pestañas: **Venta**, **Cotizaciones** e **Historial de ventas**.

```mermaid
flowchart TD
    A["Ventas elige almacén activo, cliente<br/>(celular de 10 dígitos) y partidas"] --> B["POST /api/sales/availability<br/>disponible local, en otros almacenes, ¿comprable?"]
    B --> C{"Validaciones generales"}
    C -- "sin partidas o material repetido" --> E1["400 sales.lines_required<br/>sales.duplicated_materials"]
    C -- "almacén o cliente inválido" --> E2["400 warehouse.invalid<br/>customer.invalid"]
    C -- OK --> P["Precio por partida: el capturado o la<br/>cotización de la lista de precios vigente"]
    P --> S{"Forma de surtido<br/>por partida"}
    S -- Reserve --> R["Reserva en el almacén de venta<br/>sin existencia: 400 insufficient_stock"]
    S -- Transfer --> T["Reserva en el almacén con más existencia<br/>+ traspaso TR-xxxxxx Requested"]
    S -- Purchase --> PU["Orden de compra REQ-xxxxxx<br/>PendingApproval (requiere proveedor)"]
    R --> PAY{"Forma de pago"}
    T --> PAY
    PU --> PAY
    PAY -- Efectivo --> PC["Recibido mayor o igual al total<br/>cambio calculado: Paid"]
    PAY -- Tarjeta --> PK["Autorización de 4 o más<br/>caracteres: Paid"]
    PAY -- Crédito --> PR["Anticipo opcional menor al total<br/>Pending o Partial"]
    PC --> OK["Una sola transacción: pedido Created, folio VENTA-000123,<br/>partidas con IVA, reservas, traspasos, compras, pagos,<br/>historial y auditoría"]
    PK --> OK
    PR --> OK
    OK --> N["Commit y aviso por SignalR<br/>a los departamentos"]
```

### Cambios de la venta en esta edición **[NUEVO · 1.0.1]**

| Tema | Regla vigente |
|---|---|
| Existencias por almacén | `GET /api/sales/stock?warehouseId=` devuelve existencia, apartado y disponible; la pantalla muestra «Disponible en este almacén» y bloquea reservar más de lo disponible (la API lo vuelve a validar). |
| Sin existencia en ningún almacén | La venta se bloquea (`409 sales.insufficient_stock` / `sales.insufficient_transfer_stock`); la compra directa queda solo para materiales comprables con proveedor. |
| Contado | Cinco instrumentos: efectivo (01), SPEI (03), tarjeta de crédito (04), monedero (05) y tarjeta de débito (28). Tarjeta en terminal física (autorización de 4 o más caracteres) o en línea por pasarela (autoriza antes de guardar, captura tras el commit y anula si la venta falla). |
| Crédito | Solo clientes candidatos, con evaluación de buró vigente (24 h) y no usada; el monto financiado no puede exceder lo aprobado (`422 credit.exceeds_approval`). |
| Factura | CFDI 4.0 PUE al contado o PPD a crédito al RFC del cliente; sin cliente, a público en general (`XAXX010101000`, régimen 616, uso S01). |
| Dirección y zona | La dirección sugiere direcciones de Google Places; sus coordenadas clasifican la zona y el sector. La API reclasifica al guardar y cobra el cargo «Fuera de Mérida». |
| Concurrencia | Dos cajas que venden el mismo material chocan en la `RowVersion` de existencias; la venta se reintenta hasta 8 veces revalidando el stock (nunca sobrevende). |

### Cotizaciones

```mermaid
flowchart LR
  A[Vendedor elige cliente del catálogo] --> B[Partidas con precio de lista<br/>cliente / frecuente / sucursal / temporada]
  B --> C[Guardar cotización<br/>COT-000001 · Draft · vigencia 1 a 90 días]
  C -->|Convertir en venta| D[Pestaña Venta con partidas y precios congelados]
  D --> E[Entrega + pago]
  E --> F[SalesOrderService.CreateAsync<br/>reserva, cobro, CxC]
  F --> G[CFDI 4.0 PUE/PPD al RFC del cliente]
  G --> H[Cotización Converted<br/>ligada a la venta y su factura]
```

| Regla | Implementación |
|---|---|
| Precios congelados | `QuoteService.ConvertAsync` envía a la venta el precio y descuento de cada partida, aunque la lista cambie después. |
| Una sola conversión | Se marca `Converted` con `RowVersion` antes de crear la venta; un segundo intento responde 409 `quote.already_converted`; si la venta falla vuelve a `Draft`. |
| Vigencia | De 1 a 90 días; vencida responde 422 `quote.expired`. |
| Sucursal | Solo dentro del almacén permitido al usuario. |
| Estado fiscal | La lista muestra el estatus del CFDI de la venta y descarga su PDF. |

### Cobro y abonos

```mermaid
stateDiagram-v2
    [*] --> Paid: Contado (efectivo o tarjeta)
    [*] --> Pending: Crédito sin anticipo
    [*] --> Partial: Crédito con anticipo
    Pending --> Partial: Abono menor al saldo
    Pending --> Paid: Abono igual al saldo
    Partial --> Partial: Abono menor al saldo
    Partial --> Paid: Abono igual al saldo
    Paid --> [*]
```

Cada abono posterior (desde CxC o «Cobrar saldo») genera su REP timbrado. Rechazos: pedido que no es venta (422), cancelada (409), liquidada (409) y abono mayor al saldo (422).

### Zonas de entrega y resolución de precios

| Zona | Descripción | Regla |
|---|---|---|
| CENTRO | Centro de Mérida | Radio de 2.5 km desde el centro |
| N, NE, E, SE, S, SO, O, NO | Ocho sectores dentro del anillo | Clasificación por rumbo |
| FUERA | Fuera de Mérida | Cargo = 150 + 12 por km fuera del anillo (se factura como concepto aparte, clave 78101802) |

```mermaid
flowchart TD
    Q["Cotizar: material, cantidad,<br/>sucursal, cliente y fecha"] --> V{"¿Cantidad mayor a 0?"}
    V -- No --> V1["400 price_list.invalid_quantity"]
    V -- Sí --> F["Filtrar listas: activas, vigentes,<br/>sucursal y cliente compatibles"]
    F --> R["Ordenar: especificidad (cliente 4,<br/>sucursal 2, temporada 1), prioridad,<br/>más reciente"]
    R --> T{"¿La lista tiene escala del material<br/>con MinQuantity alcanzado?"}
    T -- Sí --> P["Usar la escala más alta alcanzada"]
    T -- No --> N{"¿Quedan listas?"}
    N -- Sí --> T
    N -- No --> S["Usar Material.SuggestedPrice"]
    P --> O["Precio unitario, subtotal,<br/>% vs. sugerido y explicación"]
    S --> O
```

> Una lista con `FrequentCustomersOnly = true` solo aplica a clientes frecuentes y gana sobre las listas generales.

## 2.4 Lógica de negocio · Flujo de pedidos

`WorkflowDefinitions`, `WorkflowService`, `OrderTransitionService`, `LoadLifecycleService` y `NotificationService`.

```mermaid
flowchart TB
  subgraph FE["Angular"]
    BELL["Campanita"] --> NS["NotificationsService"]
    PANEL["/orders<br/>bandeja"] --> WS["WorkflowService"]
    WORK["/orders/:id<br/>interfaz de trabajo"] --> WS
  end
  NS <-->|"WebSocket /hubs/notifications"| HUB["NotificationsHub"]
  WS -->|"REST /api/workflow"| WC["WorkflowController"]
  WC --> WSV["WorkflowService"]
  WSV --> OTS["OrderTransitionService<br/>única puerta de cambio de estatus"]
  OTS --> LLS["LoadLifecycleService"]
  OTS --> NSV["NotificationService"]
  NSV -->|"después del commit"| HUB
  OTS --> DB[("SQL Server")]
```

- **Catálogo único:** cada estatus no terminal pertenece a un departamento con su tarea, instrucciones y acciones (Advance, Return, Cancel, Navigate, Deliver, Partial).
- **Supervisión:** IT actúa en cualquier etapa; Administración y Dirección ven sin actuar (`CanAct`); acciones en masa solo IT.
- **Almacén:** avanza solo «Preparar carga» y «Confirmar carga en unidad» (`CanExecute`), sin importes.
- **Chofer:** solo las órdenes de su carga activa; una ajena responde 404.
- **Motivo obligatorio** en devoluciones, cancelaciones, entrega parcial y no entrega; la entrega completa exige foto.
- **Retorno de unidad:** destino obligatorio al rutear; la unidad se libera al registrar su llegada.
- **Cancelación:** libera reservas, cancela la CxC y los CFDI no timbrados y revierte pólizas; un CFDI timbrado queda marcado «Pedido cancelado».

```mermaid
stateDiagram-v2
    direction LR
    PendingRouting --> Routed: Logística asigna carga
    Routed --> ReadyToLoad: Almacén o Logística · Listo para cargar
    ReadyToLoad --> Loaded: Almacén o Logística · Material cargado
    Loaded --> SupervisorValidated: Supervisor autoriza salida
    Routed --> PendingRouting: Solo Logística · Sacar de la ruta
    ReadyToLoad --> PendingRouting: Solo Logística · Sacar de la ruta
```

## 2.5 Lógica de negocio · Inventario, compras y almacenes **[ACTUALIZADO · 1.0.1]**

```mermaid
flowchart LR
    subgraph Entradas
        PR["Recepción de compra<br/>PurchaseReceipt"]
        TI["Traspaso recibido<br/>TransferIn"]
        AJ["Ajuste manual<br/>Increase / Decrease"]
    end
    subgraph Existencia["WarehouseStock por almacén"]
        OH["QuantityOnHand"]
        RS["QuantityReserved"]
        AV["Disponible = OnHand - Reserved"]
    end
    subgraph Salidas
        SD["Entrega del pedido<br/>SaleDispatch"]
        TO["Traspaso enviado<br/>TransferOut"]
    end
    PR --> OH
    TI --> OH
    AJ --> OH
    VR["Venta: reservar"] --> RS
    CX["Pedido cancelado: liberar"] -.-> RS
    OH --> SD
    OH --> TO
    OH --> AL{"¿Disponible en o bajo<br/>el punto de reposición?"}
    AL -- Sí --> ALR["Alerta de reposición<br/>en el tablero"]
```

Cada movimiento queda en `INVENTORYMOVEMENTS` con el costo promedio vigente; las devoluciones reingresan con `InventoryMovementType.Return`. Salir más de lo disponible responde 422 `inventory.insufficient_stock`.

### Catálogo, auditoría e insumos **[NUEVO · 1.0.1]**

| Función | Detalle |
|---|---|
| Catálogo editable por Inventario | Política `MaterialCatalogWrite` (IT + Inventario): alta, edición, obsoleto/reincorporar, carga y baja masiva. Las existencias siguen en `InventoryWrite` (solo IT). |
| Baja masiva segura | `POST /api/materials/bulk-delete` por seleccionados, grupo o todo. Siempre vista previa (`dryRun`); la baja exige escribir `ELIMINAR`. Con existencia o apartado: bloqueado; con historial: se retira; sin historial: se elimina. |
| Auditoría | `GET /api/inventory/audit` y `/export`: existencia, apartado, saldo del kárdex, entradas y salidas, último movimiento y hallazgos (negativo, apartado mayor que existencia, bajo mínimo, kárdex que no coincide, sin movimientos en 90 días). |
| Insumos de oficina | `INSUMOSOFICINA` y `MOVIMIENTOSINSUMOS`: entradas, salidas a un área (obligatoria) y ajustes por conteo; alerta «Bajo mínimo». |
| Reporte en móvil | El desplegable «Reporte PDF» se abre como hoja inferior fija en pantallas de 640 px o menos. |

### Compras y traspasos

```mermaid
stateDiagram-v2
  [*] --> Draft: Solicitud SOL-... (proveedor opcional)
  Draft --> PendingApproval: Convertir a orden OC-...
  PendingApproval --> Approved: Aprobar (proveedor activo)
  Approved --> PartiallyReceived: Recepción parcial
  Approved --> Received: Recepción total
  PartiallyReceived --> Received: Recibir el pendiente
  Draft --> Cancelled: Motivo de 5 o más caracteres
  PendingApproval --> Cancelled
  Approved --> Cancelled: Solo sin mercancía recibida
  Received --> [*]
  Cancelled --> [*]
```

```mermaid
flowchart LR
    S["Solicitud SOL-...<br/>Compras · Inventario · IT"] --> C["Orden OC-... pendiente<br/>Compras · IT"]
    C --> A["Aprobada<br/>Compras · IT"]
    A --> R["Recepción física<br/>Almacén · Inventario · IT"]
    R --> P["Parcialmente recibida"] --> R
    R --> F["Recibida"]
    classDef wh fill:#FDECEE,stroke:#E31B2B,color:#141414
    class A,R,P,F wh
```

```mermaid
stateDiagram-v2
    [*] --> Requested: Venta con surtido Transfer
    Requested --> Approved: Aprobar
    Approved --> Received: Recibir en destino
    InTransit --> Received: Recibir
    Requested --> Cancelled: Pedido cancelado
    Received --> [*]
    Cancelled --> [*]
```

### Importación masiva desde Excel

```mermaid
flowchart TD
    A["Descargar plantilla .xlsx"] --> A1["Hoja Datos + hoja Instrucciones<br/>encabezados con colores de marca"]
    A1 --> B["Capturar y subir .xlsx o .csv<br/>hasta 10 MB"]
    B --> C["SpreadsheetReader: primera hoja,<br/>encabezados normalizados y alias"]
    C --> D{"¿Columnas obligatorias<br/>presentes?"}
    D -- No --> D1["400 import.missing_columns"]
    D -- Sí --> E{"¿Hasta 5,000 filas<br/>con datos?"}
    E -- No --> E1["400 import.too_many_rows"]
    E -- Sí --> F["Validar cada fila: tipos, rangos,<br/>duplicados, material existente"]
    F --> G{"¿Modo Validar?"}
    G -- Sí --> H["Reporte por fila<br/>no se guarda nada"]
    G -- No --> I{"¿Algún error?"}
    I -- Sí --> H
    I -- No --> J["Guardar todo en una transacción:<br/>altas, cambios y sin cambios"]
```

### Alta y edición de almacenes

```mermaid
flowchart TD
    A["Nuevo almacén o editar fila"] --> B["Modal: clave, tipo, nombre, dirección,<br/>coordenadas y descripción"]
    B --> C{"Validación en pantalla"}
    C -- No --> C1["Error junto al campo"]
    C -- Sí --> D["POST o PUT /api/warehouses<br/>clave en MAYÚSCULAS"]
    D --> E{"¿Rol con permiso?"}
    E -- No --> E1["403"]
    E -- Sí --> F{"¿Clave duplicada?"}
    F -- Sí --> F1["409 warehouse.duplicate_code"]
    F -- No --> G{"¿Se desactiva con unidades<br/>por regresar?"}
    G -- Sí --> G1["422 warehouse.has_pending_returns"]
    G -- No --> H["Guardar y auditar usuario,<br/>hora y campos"]
```

## 2.6 Lógica de negocio · Logística, rutas y flota **[ACTUALIZADO · 1.0.1]**

`RoutePlanningService`, `RouteOptimizer`, `GoogleMapsService`, `GeoSanity`, `LoadLifecycleService`, `TelemetryService` y `LogisticsBoardService`.

```mermaid
flowchart TD
    A["Planear fecha: almacén de retorno<br/>obligatorio, salida opcional"] --> B{"¿Almacenes existen<br/>y están activos?"}
    B -- No --> B1["400"]
    B -- Sí --> C["Pedidos PendingRouting con fecha<br/>programada hasta el día de ruta"]
    C --> E["Excluir pedidos en cargas activas<br/>y sin peso pendiente"]
    E --> F["Ordenar: prioritarios, nivel, fecha,<br/>sector y antigüedad"]
    F --> G["Unidades activas y disponibles,<br/>de mayor a menor capacidad"]
    G --> K["Semilla = pedido más urgente que cabe<br/>llenar por urgencia y mismo sector<br/>máx. 24 paradas, sin exceder capacidad"]
    K --> M["Ordenar paradas y trazar la ruta<br/>con Google Routes (HIGH_QUALITY)"]
    M --> O["Transacción corta: revalidar<br/>RowVersion de pedidos y unidades"]
    O --> P{"¿Algo cambió desde<br/>la lectura?"}
    P -- Sí --> P1["409 route.plan_stale<br/>no se guarda nada"]
    P -- No --> Q["Cargas Planned, unidades bloqueadas,<br/>pedidos Routed, historial y avisos"]
```

> Las llamadas a Google se hacen fuera de la transacción para no retener bloqueos.

### Zonas de ruteo: una carga por zona **[NUEVO · 1.0.1]**

Cuadrantes de 90° medidos desde la Plaza Grande (más amplios que los 8 sectores de cobro), dentro o fuera del periférico. Una carga solo admite pedidos de la **misma zona** y a **12 km o menos** del primer pedido (`RoutePlanningService.SameCluster`); los de otra zona van a otra unidad o quedan sin asignar.

| Clave | Zona | Rumbo | Ejemplos |
|---|---|---|---|
| `CENTRO` | Centro | ≤ 2.5 km | Centro histórico |
| `N` | Norte | 315°–45° | Montebello, Montes de Amé, Altabrisa, Temozón Norte |
| `E` | Oriente | 45°–135° | Vergel, Kanasín |
| `S` | Sur | 135°–225° | Dzununcán, San José Tecoh |
| `O` | Poniente | 225°–315° | Caucel, Ciudad Industrial |

Sin coordenadas válidas, la zona sale del sector capturado en la venta (por ejemplo, «Noreste» → `N`).

```mermaid
flowchart TD
  A[Logística elige fecha, zona o pedidos] --> B[GET /api/Route/pending<br/>zona y diagnóstico de coordenadas]
  B --> C[POST /api/Route/plan<br/>orderIds / zone]
  C --> D{¿Coordenadas válidas?}
  D -- "no: 0,0 / fuera / punto por defecto" --> E[Geocoding de la dirección<br/>máx. 40 por planeación]
  D -- sí --> F
  E --> F[Agrupar por zona<br/>misma zona y a 12 km o menos]
  F --> G[Orden: matriz de Google o línea recta<br/>exacto hasta 8 paradas]
  G --> H[Routes API computeRoutes<br/>optimizeWaypointOrder<br/>HIGH_QUALITY]
  H --> I{¿Rodeo mayor a 1.6x?}
  I -- sí --> J[Alternativa sin vías rápidas<br/>gana la de menor gasto]
  I -- no --> K
  J --> K[Respeta prioridad por nivel]
  K --> L[Carga: salida, paradas y retorno<br/>coordenadas corregidas guardadas]
```

### Correcciones del ruteo (19/11/2026) **[NUEVO · 1.0.1]**

| Síntoma | Causa raíz | Corrección |
|---|---|---|
| Una ruta de la Zona Norte rodeaba Mérida por el periférico | La unidad se llenaba con cualquier pedido que cupiera. | Una carga = una zona de ruteo, a ≤ 12 km del primer pedido. |
| Pines faltantes, en el mar o encimados | `(0,0)`, puntos fuera de la península o el centro por defecto se usaban como reales. | `GeoSanity` (API) y `geo-sanity.ts` los descartan; al planear se vuelven a geocodificar (máx. 40 por planeación) y se guardan en el pedido como «Ubicación corregida». |
| Orden de visita mejorable | Vecino más cercano + 2-opt (óptimo local). | Hasta 8 paradas se prueban todos los órdenes respetando la prioridad (óptimo exacto); con Google, `optimizeWaypointOrder`. |
| Ruta «más rápida» por vías rápidas mucho más larga | Solo se pedía la alternativa dentro del periférico. | Si los km por calle superan 1.6× la línea recta, se pide la alternativa sin vías rápidas; gana la de menor gasto (`PickEfficient`: ≥ 8 % menos km con ≤ 15 % más de tiempo). |
| No se veía el almacén de salida | El mapa solo dibujaba paradas. | Pines **S** (salida) y **R** (retorno, si es otro almacén); `routeWaypoints`: salida → paradas → retorno. |

### Orden de paradas

```mermaid
flowchart TD
    A["Paradas de la carga"] --> B{"¿Una sola parada?"}
    B -- Sí --> B1["Método single-stop"]
    B -- No --> C{"¿Llave de Google<br/>en el servidor?"}
    C -- Sí --> D["computeRouteMatrix:<br/>tiempos reales de manejo"]
    D --> E{"¿Google respondió?"}
    E -- Sí --> OPT["RouteOptimizer<br/>google-route-matrix"]
    E -- No --> F
    C -- No --> F{"¿Todos los puntos<br/>tienen coordenadas?"}
    F -- Sí --> G["Distancias en línea recta<br/>haversine"] --> OPT
    F -- No --> H["Conservar orden<br/>prioridad + sector"]
    OPT --> I["1. Niveles: prioritario y niveles 1 a 9<br/>2. Vecino más cercano (mismo sector x0.9)<br/>3. Mejora 2-opt dentro del nivel"]
```

### Garantías del optimizador

- Un pedido más urgente nunca se visita después de uno menos urgente.
- Óptimo exacto hasta 8 paradas; de 9 a 24, heurístico (vecino más cercano + 2-opt) o el orden de Google.
- Máximo 24 paradas por carga (límite de la matriz de Google).
- El método aplicado (google-route-matrix, haversine, priority-sector u optimizeWaypointOrder) se guarda y se muestra en español.
- Cada carga tiene un color único y estable en rutas, seguimiento y mapa del pedido.
- Tramos sin camino por calles se dibujan punteados con aviso.
- Sin llave del servidor (`GoogleMaps:ApiKey`) el orden se calcula en línea recta y el navegador traza por calles con Directions API en tramos de 25 puntos.

### Mapas en el navegador **[ACTUALIZADO · 1.0.1]**

| Pantalla | Pines | Trazo |
|---|---|---|
| Logística → Planificación de rutas | Paradas numeradas (`spreadOverlappingPins` separa las de la misma dirección ~12 m), S y R | Polilínea `HIGH_QUALITY` del servidor o Directions en el navegador |
| Órdenes → detalle (`RouteMap`) | Igual, con «Este pedido» resaltado y GPS de la unidad en vivo | Igual; cierra el circuito en el punto de salida |
| Sucursales → alta/edición (`LocationPicker`) | Pin arrastrable; clic en el mapa lo mueve | — (ver 2.10) |

La lista «Pedidos pendientes de ruteo» filtra por zona y avisa en cada pedido cuyas coordenadas no sirven («⚠ coordenadas (0,0): se ubicará por dirección al planear»).

### Telemetría GPS

```mermaid
sequenceDiagram
    autonumber
    participant G as GPS / App del chofer
    participant A as API
    participant H as SignalR
    participant W as Seguimiento
    G->>A: POST /api/telemetry/positions
    alt Sin X-Telemetry-Key válida, chofer ajeno o fecha fuera de rango
        A-->>G: Lectura rechazada con motivo
    else Válida
        A->>A: Guardar VehiclePosition
        A->>H: vehiclePosition
        H-->>W: Mover la unidad (color de su ruta)
    end
    W->>W: Sin lectura reciente: unidad en gris
```

### Tablero logístico

| Chip | Color | Estatus incluidos |
|---|---|---|
| Pendientes de ruteo | Ámbar | `PendingLogisticsValidation, LogisticsValidated, PendingRouting, Rescheduled` |
| En ruta / en tránsito | Azul | `Routed, ReadyToLoad, Loaded, SupervisorValidated, InTransit, ClientValidated` |
| Entregados | Verde | `Delivered, Finished` (últimos 1, 7 o 30 días; máx. 90) |
| Incidencias / retrasos | Rojo | `Returned, PartiallyDelivered` y pendientes o en ruta con fecha vencida |

Chips de selección múltiple (O lógico) combinados con la búsqueda (Y lógico). Se recarga con cada aviso del flujo y cada 60 s; máximo 1,000 pedidos por consulta.

## 2.7 Lógica de negocio · IT, auditoría, correo y reportes **[ACTUALIZADO · 1.0.1]**

`TicketService`, `SystemIncidentService`, `AuditInterceptor`, `ErrorLogService`, `ExecutiveReportService`, `SmtpSettings` y `DemoScenarioSeeder`.

### Ciclo del ticket

```mermaid
stateDiagram-v2
  [*] --> New: Usuario en Soporte o error 500 automático
  New --> InProgress: IT lo toma
  New --> Resolved: Nota de solución
  New --> Closed: Duplicado o improcedente
  InProgress --> New
  InProgress --> Resolved: Nota de solución
  InProgress --> Closed: Motivo
  Resolved --> InProgress: Reapertura
  Resolved --> Closed
  Closed --> InProgress: Reapertura
```

Título de 5 a 150 y descripción de 10 a 4,000 caracteres; solo IT asigna y cambia estatus; Administración consulta el tablero; un usuario estándar ve únicamente sus tickets.

### Incidentes automáticos

```mermaid
flowchart TD
  X["Excepción no controlada<br/>en cualquier endpoint"] --> Y["GlobalExceptionHandler clasifica"]
  Y --> Z{"¿Es un 500 inesperado?"}
  Z -- "No: 4xx, 502, 503" --> R1["ProblemDetails sin ticket"]
  Z -- Sí --> H["Huella = tipo + método + ruta<br/>sin ids + primer marco propio"]
  H --> O{"¿Ticket System abierto<br/>con esa huella?"}
  O -- Sí --> O1["Suma repetición; con 10 o más<br/>la prioridad sube a Crítica"]
  O -- No --> N["Nuevo ticket TK-xxxxxx<br/>Software · Alta, con traceId y traza"]
  O1 --> RESP["Respuesta 500 con incidentTicket"]
  N --> RESP
  RESP --> FE["Aviso: folio de rastreo y<br/>IT ya recibió el ticket"]
```

### Trazabilidad de cambios

```mermaid
sequenceDiagram
    autonumber
    actor U as Usuario
    participant A as API
    participant I as AuditInterceptor
    participant DB as AUDITENTRIES
    U->>A: Crear, modificar o eliminar
    A->>I: SaveChanges
    I->>I: Entidad, llave y campos antes y después (contraseñas y tokens ocultos)
    A->>DB: Guardar el cambio
    I->>DB: AuditEntry: usuario, rol, hora UTC, acción, correlación e IP
    U->>A: GET /api/audit/trail?entityType&entityKey
    A-->>U: Creado por, última modificación y cambios recientes (solo nombres de campo)
```

Entidades habilitadas: Warehouse, Material, PriceList, Customer, Supplier, Vehicle, DeliveryOrder, Load y PurchaseOrder.

### Diagnóstico de correo (SMTP) **[NUEVO · 1.0.1]**

| Elemento | Detalle |
|---|---|
| Configuración | `SmtpSettings` lee `Email:Smtp:*`; en Docker, `SMTP_HOST`, `SMTP_PORT`, `SMTP_ENABLE_SSL`, `SMTP_USER`, `SMTP_PASSWORD` y `SMTP_FROM` del `.env` (compose los pasa como `Email__Smtp__*`). `DotEnvSmtp` llena solo lo que falte al usar `dotnet run`. |
| Valores vacíos | Se tratan como no configurados. Sin SMTP, en Development los correos quedan en `App_Data/mail-outbox`; en producción la solicitud se convierte en ticket para IT. |
| Diagnóstico | `GET /api/diagnostics/email` (IT): servidor, puerto, STARTTLS, usuario enmascarado y modo, **sin exponer la contraseña**. |
| Prueba | `POST /api/diagnostics/email/test` (IT, límite 5 cada 15 min): botón **IT → Diagnóstico → «Enviar correo de prueba»**. Dirección recibe 403. |
| Puerto | 587 con STARTTLS; el 465 implícito no lo soporta `SmtpClient`. |
| Enlace de recuperación | `PUBLIC_URL=http://localhost:4200` en el `.env` (antes `:8080`, un puerto que el frontend no publica). |

### Datos muestra **[NUEVO · 1.0.1]**

```mermaid
flowchart LR
  S[POST /api/dev/demo-data] --> V[SalesOrderService.CreateAsync]
  V --> C[CfdiService · PAC Sandbox]
  V --> X[CashRegisterService · corte abierto]
  V --> R[ReceivablesService · CxC PPD]
  R --> P[RegisterPaymentAsync · REP]
  S --> L[CustomerCreditService.RequestLineAsync<br/>AutoApplied / Pending]
  S --> B[BureauConsentService · autorización previa]
```

`POST /api/dev/demo-data` (IT y Dirección, excepción documentada al modo consulta) es **idempotente**: una segunda carga no crea nada y los folios no cambian. Solo existe con `DemoData:Enabled = true` (por omisión, solo en Development; el entorno de demostración lo activa). Crea clientes de cada tipo (`DEMO-FREC`, `DEMO-PEND`, `DEMO-RED`, `CLI-0003`), CFDI PUE con tarjeta `************1234`, venta PPD con saldo y dos pagos, línea pendiente de $250,000 y pedidos de la Zona Norte para rutear.

### Reportes ejecutivos (diapositivas PDF)

```mermaid
flowchart TD
    A["Reporte PDF en IT, Ventas,<br/>Logística, Inventario o Compras"] --> B["Periodo: 30 días, 90 días, mes en curso,<br/>mes anterior o personalizado"]
    B --> C["GET /api/reports/{area}"]
    C --> D{"¿El rol tiene la<br/>política del módulo?"}
    D -- No --> D1["403"]
    D -- Sí --> E["Periodo de hasta 1 año +<br/>periodo anterior de igual duración"]
    E --> F["Indicadores con variación %,<br/>tablas y notas de metodología"]
    F --> G["Navegador: huella SHA-256 del JSON,<br/>pdfmake y Roboto Flex de la app"]
    G --> H["Presentación 16:9: portada, indicadores,<br/>variación, gráficas, detalle, hallazgos<br/>y constancia de auditoría"]
```

| Área | Política | Indicadores |
|---|---|---|
| IT | `ItSupport` | Tareas registradas y activas, tasa de resolución, tiempo medio de atención, críticas abiertas. |
| Ventas | `SalesModule` | Ingresos, ventas, ticket promedio, cobrado, saldo; ventas por sucursal, cobros y cobranza por instrumento. |
| Logística e inventarios | `LogisticsBoard` | Valor de inventario, rotación, stock bajo, traspasos, efectividad y puntualidad de entrega. |
| Compras | `PurchasingModule` | Órdenes emitidas y recibidas, monto, cumplimiento de surtido, proveedores y fluctuación de costos. |

> Lo que el sistema no registra se muestra como **N/D** con la razón, nunca estimado (por ejemplo, la conversión de cotizaciones, Pendientes F-9). El PDF usa los archivos Roboto Flex servidos por la propia aplicación (`public/fonts/roboto-flex`).

## 2.8 Contabilidad y facturación CFDI 4.0 **[NUEVO · 1.0.1]**

Módulo del 17/11/2026, ampliado el 18 y 19/11. Pantalla `/accounting` (`features/accounting/`), servicios en `Services/Accounting`, políticas `AccountingModule`, `AccountingWrite`, `FiscalDocuments`, `ReceivablesWrite`, `CreditEvaluation`, `SalesReturns` y `BankReconciliation`.

### 2.8.1 Arquitectura

```mermaid
flowchart LR
  subgraph Front["Angular"]
    S["/sales · Venta (contado / crédito)"]
    A["/accounting · Contabilidad"]
  end
  subgraph Api["API .NET 10"]
    SO[SalesOrderService]
    SA[SalesAccountingService]
    CR[CreditEvaluationService]
    CF[CfdiService]
    RC[ReceivablesService]
    CC[CashRegisterService]
    PO[AccountingPostingService]
    RP[AccountingReportService]
    W[[CfdiStampingWorker]]
  end
  PAC[(IFacturacionPacService<br/>Sandbox · REST)]
  BUR[(ICreditBureauService<br/>Sandbox)]
  GW[(IPaymentGatewayService<br/>Sandbox)]
  DB[(SQL Server)]
  S --> SO --> SA
  SO --> GW
  SA --> CR --> BUR
  SA --> CF --> PAC
  SA --> RC & CC & PO
  A --> CF & RC & CC & RP
  W --> CF
  SA & CF & RC & CC & PO & RP --> DB
```

| Servicio | Responsabilidad |
|---|---|
| `SalesAccountingService` | Único punto entre Ventas y Contabilidad: valida crédito y receptor antes de cobrar, registra corte, factura, CxC, abonos y pólizas en la transacción de la venta y timbra después del commit. |
| `CfdiService` + `IFacturacionPacService` | Arma el XML CFDI 4.0, timbra con el PAC (Sandbox por omisión; `RestPacService` para un PAC real), cancela y genera el PDF. |
| `CfdiStampingWorker` | Cola de reintento de timbrado cada `Cfdi:RetryIntervalSeconds` (60 s); se apaga con `Cfdi:BackgroundStamping=false`. |
| `CreditEvaluationService` + `ICreditBureauService` | Evaluación con buró (Sandbox) y capacidad de pago. |
| `ReceivablesService` | CxC, abonos y REP 2.0; semáforo por antigüedad. |
| `CashRegisterService` | Corte de caja por sucursal, totales por método, arqueo y cierre. |
| `AccountingPostingService` | Pólizas PI-/PD-/egreso validadas cuadradas. |
| `AccountingReportService` | Reporte fiscal de 6 secciones en PDF y XLSX (generadores propios). |
| `SalesReturnService` | Devoluciones, nota de crédito CFDI E, reembolso, reingreso a inventario y póliza. |
| `BankReconciliationService` | Importación del estado de cuenta (CSV), conciliación y cierre del periodo. |
| `IPaymentGatewayService` | Pasarela de pago en línea (Sandbox): autoriza, captura tras el commit y anula si la venta falla. |

### 2.8.2 Venta de contado (PUE) y a crédito (PPD)

**Contado (PUE):**

```mermaid
sequenceDiagram
  actor V as Vendedor
  participant S as SalesOrderService
  participant G as Pasarela
  participant A as SalesAccountingService
  participant P as PAC
  V->>S: Contado + instrumento (efectivo, T. crédito, T. débito, SPEI, monedero)
  S->>A: PlanAsync: datos fiscales del receptor
  alt Tarjeta en línea (Gateway)
    S->>G: Authorize(token)
    G-->>S: autorización (o rechazo: 422 payment.declined)
  end
  S->>S: reserva inventario + pago (BEGIN TRAN)
  S->>A: RegisterSale: corte de caja, factura PUE (Pendiente), póliza de ingreso
  S->>S: COMMIT
  S->>G: Capture
  S->>A: StampAll
  A->>P: Timbrar XML CFDI 4.0
  P-->>A: UUID + TimbreFiscalDigital
  A-->>V: Venta + estatus fiscal (Timbrada / Error)
```

**Crédito (PPD) y cuentas por cobrar:**

```mermaid
sequenceDiagram
  actor V as Vendedor
  participant C as CreditEvaluationService
  participant B as Buró
  participant S as SalesOrderService
  participant A as SalesAccountingService
  V->>C: POST /accounting/credit/evaluations (cliente candidato, monto, ingreso)
  C->>B: Score del RFC (con autorización vigente)
  C-->>V: Aprobado / Limitado (máximo) / Rechazado + barra de score
  V->>S: Venta Credit + CreditEvaluationId + anticipo
  S->>A: PlanAsync: evaluación vigente, no usada y monto financiado dentro de lo aprobado
  S->>A: RegisterSale: factura PPD (forma 99), CxC a +30 días, abono del anticipo + REP, pólizas
  A-->>V: Ticket de venta parcial + UUID PPD + vencimiento
```

Cada abono genera un **REP 2.0** relacionado con el UUID de la factura. La CxC vence a 30 días (`Credit:DefaultCreditDays`) con semáforo de antigüedad. El ticket de venta parcial se imprime al vender.

### 2.8.3 Monitor fiscal SAT · detalle por fila **[ACTUALIZADO · 1.0.1]** (1.0.1)

Lista paginada de CFDI con conteo por estatus (Timbrado, Error, Pendiente, Cancelado, «Pedido cancelado»), UUID, descarga de XML y PDF, «Timbrar ahora», corrección del receptor y cancelación.

| Comportamiento 1.0.1 | Detalle |
|---|---|
| Ubicación del detalle | Se despliega **dentro de su propia fila**, justo debajo del comprobante (`.detail-row`), y ya no al final de la página. |
| Contenido | Importes (subtotal, descuento, IVA, IEPS, total), intentos de timbrado, PAC, último error de timbrado, corrección del receptor («Validar y timbrar») y cancelación con motivo. |
| Botón | Alterna entre **«Detalle»** y **«Ocultar»** con `aria-expanded` para lectores de pantalla. |
| Uno a la vez | Abrir otro comprobante **cierra el anterior**; la tabla conserva su orden y paginación. |
| Prueba | `accounting-page.spec.ts`: el detalle aparece en la fila siguiente al comprobante y «Ocultar» lo cierra. |
| Archivos | `features/accounting/accounting-page.{html,ts,scss}` |

```mermaid
sequenceDiagram
  actor C as Contabilidad
  participant M as Monitor fiscal SAT
  participant A as API /accounting/invoices
  C->>M: Pulsa «Detalle» en el CFDI A-18
  M->>M: Cierra el detalle abierto (si había otro)
  M->>A: GET /invoices/{id}
  A-->>M: importes, intentos, PAC, error, receptor, cancelación
  M-->>C: Fila de detalle justo debajo del comprobante (aria-expanded = true)
  C->>M: Corrige el receptor y pulsa «Timbrar ahora»
  M->>A: POST /invoices/{id}/stamp
  A-->>M: Timbrada + UUID
  C->>M: «Ocultar»
  M-->>C: La fila de detalle se cierra
```

### 2.8.4 Reglas fiscales del receptor y de importes

| Regla | Detalle |
|---|---|
| RFC | 12 caracteres (moral) o 13 (física) con fecha válida: `^[A-ZÑ&]{3,4}\d{6}[A-Z\d]{2}[A\d]$`. |
| Régimen fiscal | Catálogo `c_RegimenFiscal`; debe corresponder al tipo de persona (por ejemplo, 612 solo personas físicas). |
| Uso de CFDI | `c_UsoCFDI`; `CP01` solo en REP, `CN01` nunca en ventas, `D01–D10` solo personas físicas. |
| Código postal | 5 dígitos (`DomicilioFiscalReceptor`). |
| RFC genérico | `XAXX010101000` exige régimen 616, uso S01 y el CP del lugar de expedición. |
| Rechazo | Si el receptor no pasa, la venta se rechaza **antes de cobrar** (`422 cfdi.receiver_invalid`). |
| Importes por partida | importe = cantidad × precio; base = importe − descuento; IEPS = base × tasa; IVA = (base + IEPS) × tasa (LIVA art. 18). Un total que no cuadre se rechaza como en el SAT (`CFDI40108`). |
| Formas de pago | Efectivo 01, SPEI 03, tarjeta de crédito 04, monedero 05, tarjeta de débito 28; PPD siempre 99. Clave de producto `Material.SatCode` o `01010101`; unidad `H87`. |

### 2.8.5 Evaluación de crédito

```text
capacidad = ingreso mensual × Credit:MaxDebtToIncomeRatio − saldo abierto en CxC − deuda externa del buró
capacidad = min(capacidad, límite de crédito − saldo abierto)        (si el cliente tiene límite)
```

| Resultado | Condición |
|---|---|
| **Rechazado** | score < `Credit:MinimumScore` (600) o capacidad ≤ 0 |
| **Limitado** | monto > capacidad: se aprueba hasta la capacidad y la diferencia se cubre con anticipo |
| **Aprobado** | monto ≤ capacidad |

> **Ejemplo:** ingreso de $90,000 y compra de $100,000 → *Limitado* a $90,000; la venta a crédito por $100,000 responde `422 credit.exceeds_approval` («solicita un anticipo adicional de al menos $10,000.00»); con anticipo de $10,000 procede.

Bandas del score (barra 300–850, `role="meter"`): Excelente ≥ 750, Bueno ≥ 680, Regular ≥ 600, Deficiente < 600. Toda consulta al buró exige una **autorización vigente del cliente** (`AUTORIZACIONESBURO`: folio, canal, fecha y usuario; vigencia 1,095 días).

### 2.8.6 Cancelación de CFDI

| Motivo SAT | Efecto |
|---|---|
| 01 · Con errores con relación | Exige el UUID que sustituye; la operación sigue vigente. |
| 02 · Con errores sin relación | Se sustituye el comprobante; la operación sigue vigente. |
| 03 · No se llevó a cabo la operación | Pólizas de reversa y la CxC queda cancelada. |
| 04 · Operación nominativa en factura global | Para comprobantes globales. |

Una factura PPD con REP timbrados no se cancela hasta cancelar los REP.

### 2.8.7 Pólizas automáticas

| Cuenta | Nombre |
|---|---|
| 101.01 | Caja y efectivo |
| 102.01 | Bancos nacionales (tarjetas, SPEI y monederos) |
| 105.01 | Clientes nacionales |
| 208.01 / 209.01 | IVA trasladado cobrado / no cobrado |
| 210.01 / 211.01 | IEPS trasladado cobrado / no cobrado |
| 401.01 | Ventas y/o servicios gravados a la tasa general |
| 402.01 | Devoluciones sobre ventas |

| Evento | Póliza | Cargo | Abono |
|---|---|---|---|
| Venta de contado (PUE) | Ingreso `PI-` | Caja / Bancos (por instrumento) | Ventas, IVA cobrado, IEPS cobrado |
| Venta a crédito (PPD) | Diario `PD-` | Clientes | Ventas, IVA no cobrado, IEPS no cobrado |
| Anticipo o abono | Ingreso `PI-` | Caja / Bancos; IVA/IEPS no cobrado | Clientes; IVA/IEPS cobrado |
| Cancelación motivo 03 | Diario `PD-` | Reversa exacta de las pólizas del pedido |  |
| Devolución | Egreso | 402.01 e IVA/IEPS en proporción | Caja/Bancos por lo reembolsado y Clientes por lo aplicado a la CxC |

Toda póliza se valida cuadrada (cargos = abonos) antes de guardarse; `GET /api/accounting/entries` lo expone en `isBalanced`.

### 2.8.8 Timbrado idempotente

```mermaid
sequenceDiagram
  participant S as CfdiService
  participant DB as SQL Server
  participant PAC
  S->>DB: guarda IdempotencyKey (SHA-256) + intento ANTES de llamar al PAC
  alt es un reintento
    S->>PAC: ConsultarAsync(clave)
    PAC-->>S: timbrado previo (mismo UUID): se aplica sin timbrar otra vez
  end
  S->>PAC: TimbrarAsync(xml, clave)
  PAC-->>S: UUID (si la clave ya existía, el mismo UUID)
  S->>DB: Stamped + UUID + XML
```

La clave SHA-256 (64 hex) se guarda **antes** de llamar al PAC. Si el proceso cae después de que el PAC timbró y antes de guardar el UUID, el `CfdiStampingWorker` o el reintento manual consulta al PAC y recupera el mismo UUID. Tres reintentos simultáneos sobre una factura timbrada responden 409 y el UUID no cambia (E2E H3).

### 2.8.9 Devoluciones y notas de crédito (CFDI E)

```mermaid
sequenceDiagram
  autonumber
  actor V as Ventas / Contabilidad
  participant R as SalesReturnService
  participant DB as SQL Server (transacción)
  participant P as PAC
  V->>R: POST /sales/orders/{id}/returns (partidas, motivo, reembolso)
  R->>DB: DEVOLUCIONESVENTA + reembolso en el corte + CxC + inventario + póliza de egreso
  R->>DB: CFDI E (pendiente) relacionado al UUID original
  DB-->>R: commit
  R->>P: timbra la nota de crédito (clave de idempotencia)
  P-->>V: nota de crédito timbrada
```

| Paso | Regla |
|---|---|
| Requisitos | Factura de ingreso **timbrada**; cantidades ≤ vendido − ya devuelto. |
| Importe | Proporcional a la partida; la última devolución toma el remanente exacto. El cargo «Fuera de Mérida» no se devuelve. |
| Dinero | Primero reduce la CxC; solo lo cobrado de más se reembolsa (efectivo descontado del corte abierto, SPEI o reverso a tarjeta con referencia). |
| Inventario | Lo apartado se libera; lo que salió vuelve a existencia a costo promedio. |
| CFDI | Tipo **E**, serie `Company:CreditNoteSerie` (NC), PUE, `TipoRelacion="01"` con el UUID original, uso G02 (S01 para público en general). |
| Transacción | Todo ocurre en una transacción; la nota se timbra después del commit. |

### 2.8.10 Conciliación bancaria y cierre de periodo

- Se importa el CSV del estado de cuenta (fecha, descripción, referencia, importe); cada movimiento lleva una huella para no duplicarse.
- La conciliación automática empareja 1 a 1 por importe (±0.01), fecha (−1/+4 días) y referencia; los depósitos por lote se concilian a mano y la diferencia (comisión) exige nota.
- El **cierre del periodo** solo procede cuando el mes terminó y todos sus cobros con tarjeta o SPEI y sus depósitos están conciliados o excluidos con motivo; después la conciliación del mes ya no cambia.

### 2.8.11 Corte de caja y reporte fiscal

El corte del día se abre por sucursal fuera de la transacción del cobro (las ventas simultáneas comparten el mismo corte), suma por método de pago y se cierra con arqueo. El **reporte fiscal** tiene 6 secciones y se descarga en PDF o Excel.

### 2.8.12 Límites conocidos

- **Validez fiscal:** el PAC Sandbox no timbra ante el SAT (UUID simulados); producción requiere PAC contratado, CSD del emisor y su adaptador (Pendientes C-1, C-2).
- **Buró y pasarela:** en Sandbox (C-5, C-6).
- **Descuentos e IEPS:** la API los calcula y factura; falta capturarlos en la pantalla de Ventas (C-7).
- **Abonos en línea:** los abonos de CxC aceptan tarjeta con autorización de terminal; el cobro en línea solo existe en la venta.
- **Idempotencia con PAC real:** resuelta en DigiPac; falta que el adaptador del PAC contratado implemente `TimbrarAsync(xml, clave)` y `ConsultarAsync(clave)` (C-3).

## 2.9 Área comercial · Clientes, crédito e insumos **[NUEVO · 1.0.1]**

`CustomerDirectoryService`, `CustomerCreditService`, `BureauConsentService`, `QuoteService` y `OfficeSupplyService`. Pantalla `/customers`.

### Clientes y frecuencia

| Indicador | Regla |
|---|---|
| 🟢 Frecuente | 3 o más ventas no canceladas en 180 días (`FrequentSalesThreshold`). |
| 🔴 No frecuente / nuevo | Menos de 3 ventas en la ventana. |
| Reclasificación manual | Ventas, Contabilidad o IT pueden forzar frecuente o no frecuente **con motivo**; «Automática» vuelve a la regla. |
| Precios especiales | Una lista con `FrequentCustomersOnly = true` solo aplica a frecuentes. |
| Ficha | Se despliega **debajo de su fila** con botón «✕ Cerrar»; tabla con anchos fijos, orden estable y paginación. |

### Buró en tiempo real y línea de crédito

| Resultado | Cálculo |
|---|---|
| Tacómetro | Rojo < 600, amarillo hasta 680, verde arriba. Se usa en Clientes, Ventas y Contabilidad. |
| Acreedor | Score ≥ mínimo, RFC válido y sin atraso mayor a 30 días. |
| Monto sugerido | Con historial: 2 × compra mensual promedio de 12 meses, acotado a ingreso × razón máxima; sin historial: la mitad de esa capacidad. × factor del score (≥ 750 → 100 %, ≥ 680 → 75 %, menor → 50 %), redondeado a miles, menos el saldo abierto. |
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

- Los cambios de crédito capturados en el perfil fiscal de Contabilidad también quedan en `Pending`.
- Quien solicita no puede autorizar (`credit_line.self_approval`). **IT no autoriza** (política `CreditLineApproval`: solo Administración y Dirección).
- `approve`/`reject` son excepciones documentadas al modo consulta.
- Plazo 0 = sin crédito; monto 0 con plazo > 0 = candidato sin tope fijo (el buró fija el monto en cada evaluación).

### Clientes de prueba

| Clave | Tipo | Dónde |
|---|---|---|
| `DEMO-FREC` | Frecuente 🟢, buró 834 con autorización y línea activa | Datos muestra |
| `DEMO-PEND` | Solicitud editada pendiente de Dirección | Datos muestra |
| `DEMO-RED` | No frecuente 🔴, buró 506 | Datos muestra |
| `CLI-0003` | Público en general | Datos muestra |
| `DEMO-LIM` | Línea de $80,000 usada al 86 %; crédito de $15,000 sale «Limitada» hasta $10,922 | `DIGIPAC_PRUEBA` |
| `DEMO-CFDI` | CFDI A-18 en Error `PAC_UNAVAILABLE` para «Timbrar ahora» | `DIGIPAC_PRUEBA` |
| `DEMO-PTE` | Contado; COT-000001 vigente y CFDI A-12 cancelado | `DIGIPAC_PRUEBA` |

## 2.10 Sucursales, contexto de trabajo y pin en el mapa **[NUEVO · 1.0.1]**

`BranchService` y `GeoSanity`. Pantalla `/branches` (política `BranchManagement`: IT, Administración y Dirección; el alta y edición de Administración y Dirección es excepción documentada al modo consulta).

### Alta, edición y reglas

- Datos: clave, nombre, dirección, ciudad o municipio, **estado**, CP, coordenadas base para ruteo, serie fiscal propia, almacén principal (existente o creado al momento como «CLAVE-ALM») y activa/inactiva.
- Serie fiscal repetida → 409. No se puede desactivar con usuarios asignados, un corte abierto o unidades por regresar.
- La API y el formulario rechazan `(0,0)`, puntos fuera de la península y el centro por defecto del mapa (`400 branch.invalid_coordinates`), porque esas coordenadas son la salida y el regreso de las unidades.
- La consulta muestra usuarios, ventas del día y cortes abiertos por sucursal.

### Sucursal de trabajo (`X-Branch-Context`)

```mermaid
flowchart LR
  U[Usuario] -->|rol de sucursal| S1[Solo su sucursal]
  U -->|IT / Administración / Dirección / Contabilidad| G{¿Sucursal de trabajo?}
  G -->|no| T[Vista consolidada]
  G -->|sí: X-Branch-Context| S2[Operan como esa sucursal]
```

Los roles globales (IT, Administración, Dirección y Contabilidad) eligen una sucursal de trabajo; viaja en `X-Branch-Context` y aísla Ventas, Cotizaciones, Caja, Inventario, Logística y reportes locales. Un cajero solo ve su sucursal (`/branches/context`), no entra al módulo (403) ni vende en otra (403); un contexto inexistente responde 400.

### Pin en Google Maps · versión 1.0.1 **[ACTUALIZADO · 1.0.1]**

```mermaid
sequenceDiagram
  actor D as Dirección / IT
  participant M as Mapa (LocationPicker)
  participant G as Google Geocoder
  participant A as API /branches
  D->>M: clic o arrastra el pin
  M->>G: geocode({location})
  alt Geocoding API habilitada
    G-->>M: varios resultados del punto
    M->>M: mergeGeocoderResults: domicilio (no plus code) + CP, estado y país
    M->>M: applyPickedLocation: REEMPLAZA dirección, ciudad, estado, CP y lat/lng
    M-->>D: Formulario lleno + desglose debajo del mapa
  else REQUEST_DENIED
    G-->>M: REQUEST_DENIED
    M-->>D: «habilita Geocoding API en la llave del navegador», solo cambian las coordenadas
  end
  D->>A: Guardar sucursal
  A->>A: GeoSanity: (0,0), fuera de la península o centro por defecto: 400
  A-->>D: Sucursal con coordenadas exactas (8 decimales)
```

| Comportamiento | Detalle |
|---|---|
| Tres formas de ubicar | Buscador de Places, **clic** en el mapa o **arrastrar el pin**. |
| Reemplazo completo | Al hacer clic o arrastrar, la geocodificación inversa **reemplaza** dirección completa, ciudad o municipio, **estado**, CP y coordenadas (8 decimales) (`applyPickedLocation`), para no mezclar datos del punto anterior. Si Google no devuelve dirección, se conserva la capturada y solo cambian las coordenadas. |
| Campo Estado | Ahora **visible** en el formulario y llenado por el pin. |
| Resumen detectado | Debajo del mapa aparece el desglose de Google: calle y número, colonia, CP, ciudad, estado, país y coordenadas. Colonia y país quedan dentro del texto de «Dirección» (Pendientes F-12). |
| Domicilio antes que *plus code* | `mergeGeocoderResults` elige el resultado que es un domicilio (`street_address`, `premise`, `route`…), no un *plus code* ni el municipio completo, y completa CP, estado y país con los resultados más generales. |
| Aviso sin Geocoding API | Si la llave del navegador no tiene Geocoding API, el mapa muestra «`REQUEST_DENIED` → habilita Geocoding API en la llave del navegador» en lugar de un mensaje genérico (`isGeocoderDenied`). El pin fija coordenadas, pero no llena la dirección ni el Estado. |
| Archivos | `shared/location-picker/location-picker.ts`, `features/branches/branches-page.ts` |
| Pruebas | `maps-logistics.spec.ts` (combinación de resultados, reemplazo de la dirección, `REQUEST_DENIED`) y E2E I3 (la sucursal guarda exactamente `21.02543219, -89.60731234`). |

> **Estado al 19/11/2026:** en `localhost:4200` el mapa carga, pero la geocodificación responde `REQUEST_DENIED` porque falta habilitar Geocoding API en la llave (Pendientes F-11; pasos en 2.16.5).

## 2.11 Casos de uso **[ACTUALIZADO · 1.0.1]**

50 casos de uso funcionales con actor, flujo principal y caminos alternos. Se adopta la numeración de la documentación del código: CU-31 a CU-46 son contabilidad, comercial, sucursales, mapas y correo; CU-47 y CU-48 se agregan en esta edición; los CU-31 y CU-32 de la edición anterior pasan a **CU-49** y **CU-50**.

| CU | Caso | Actor | Flujo principal | Alternativas y errores |
|---|---|---|---|---|
| **CU-01** | Registrar venta multi-producto de contado | Ventas | Captura cliente, celular, dirección, sector y almacén; agrega partidas; efectivo con importe recibido; guarda. | Efectivo insuficiente (400), material duplicado (400), sin existencia (409). |
| **CU-02** | Vender a crédito y liquidar después | Ventas | Crédito con anticipo opcional; luego abonos en efectivo, tarjeta o transferencia hasta saldo 0. | Abono mayor al saldo (422), venta liquidada o cancelada (409). |
| **CU-03** | Cliente consulta su pedido sin cuenta | Cliente | En el inicio abre «Consulta tu pedido», escribe celular y folio y ve estatus, partidas y saldo. | Datos que no coinciden: mensaje genérico; más de 20 consultas/min: 429. |
| **CU-04** | Empleado reporta una falla a IT | Cualquier usuario | Soporte › título, descripción, prioridad, categoría › enviar › Mis tickets. | Título menor a 5 o descripción menor a 10 caracteres: 400. |
| **CU-05** | El sistema reporta un error inesperado | Sistema | Excepción no controlada › 500 con folio › ticket System nuevo o agrupado › aviso al usuario. | Errores 4xx no generan ticket; si falla el guardado del ticket, la respuesta 500 sale igual. |
| **CU-06** | IT atiende un ticket | IT | Tablero de IT › avanzar etapa › asignar responsable › nota de solución. | Transición no permitida o asignado fuera de IT: 422. |
| **CU-07** | Consultar y operar el catálogo | Inventario, Compras, Almacén, Ventas | Catálogo paginado › ficha en acordeón › editar, registrar existencia, baja o reincorporación. | Catálogo (alta, edición, baja masiva): IT e Inventario con `MaterialCatalogWrite`; existencias solo IT; otros roles: 403. |
| **CU-08** | Supervisar el estado logístico | Logística, Supervisión, Inventario, Almacén | Tablero logístico › chips de estado (selección múltiple) › búsqueda › abrir pedido. | Máximo 1,000 pedidos por consulta. |
| **CU-09** | Planear rutas del día | Logística | Rutas › fecha y almacenes › generar › revisar mapa › cargas creadas. | Sin pedidos: mensaje; datos cambiados durante el cálculo: 409. |
| **CU-10** | Seguir la flota en vivo | Logística / Supervisión | Seguimiento › filtros por texto, sector, unidad, prioridad y GPS › foco en pedido o unidad. | Unidad sin lectura reciente: se muestra en gris. |
| **CU-11** | Comprar y recibir material | Compras / Almacén | Solicitud › proveedor › orden › aprobar › recibir total o parcial. | Aprobar sin proveedor (422), recibir sin aprobar (409). |
| **CU-12** | Analizar ventas | Dirección, Administración, IT, Ventas | Dashboard de ventas › rango y sucursal › top de materiales, mapa de calor y comparativo. | Solo cuenta ventas con partidas (posteriores a la migración multi-partida). |
| **CU-13** | Iniciar sesión | Cualquier empleado | Usuario y contraseña › JWT de 30 min › panel con módulos del rol. | Credenciales inválidas: 401 genérico; más de 10 intentos/min: 429. |
| **CU-14** | Recuperar contraseña | Empleado / IT | Solicitar › enlace de un solo uso › nueva contraseña robusta. | Sin correo o SMTP: ticket a IT; enlace vencido o usado: inválido. |
| **CU-15** | Registrar o editar un almacén | IT, Inventario, Logística | Modal › validación › guardar › fila actualizada y resaltada. | Clave duplicada (409); desactivar con retornos pendientes (422). |
| **CU-16** | Consultar la trazabilidad de un registro | Rol del módulo | Abrir registro › tarjeta Trazabilidad: quién creó, quién modificó y qué campos. | Sin permiso: aviso en la tarjeta. |
| **CU-17** | Importar catálogo o precios desde Excel | IT | Descargar plantilla › capturar › Validar › Importar. | Columnas faltantes, filas inválidas o más de 5,000: reporte sin guardar. |
| **CU-18** | Ver una ruta sobre calles reales | Logística, supervisión, chofer | Mapa con la geometría HIGH_QUALITY de Google o trazada en el navegador. | Tramo sin camino: punteado y aviso. |
| **CU-19** | Registrar una venta con surtido mixto | Ventas | Partidas con reserva, traspaso o compra › cobro › folio VENTA-000123. | Sin existencia, sin origen o sin proveedor: 400 por partida; nada se guarda. |
| **CU-20** | Abonar a una venta a crédito | Ventas | Buscar venta › abono con instrumento y referencia › saldo y estado actualizados. | Abono mayor al saldo (422); liquidada o cancelada (409). |
| **CU-21** | Aprobar y recibir un traspaso | Inventario / Almacén | Requested › aprobar › recibir › kárdex TransferOut y TransferIn. | Estado distinto al esperado: rechazo con el estado actual. |
| **CU-22** | Registrar sucursal con autocompletado | Inventario, Logística | Escribir dirección › elegir sugerencia › campos y coordenadas llenos › guardar. | Sin Places: respaldo Geocoding; Google caído: captura manual. |
| **CU-23** | Generar un reporte ejecutivo PDF | Rol del módulo | Reporte PDF › periodo › la API calcula › presentación con huella SHA-256. | Sin permiso (403); rango invertido o mayor a un año (400); dato no capturado: N/D. |
| **CU-24** | Dirección revisa la operación sin poder modificarla | Dirección | Panel › tarjetas de los módulos operativos y comerciales (sin IT ni Usuarios) › Ventas, Órdenes, Inventario o Compras › consulta y reporte PDF. | Escribe /users o /it: vuelve al panel. Intenta guardar desde otro cliente: 403 auth.read_only_role. |
| **CU-25** | Administración audita usuarios y la mesa de ayuda | Administrador | Usuarios y roles e IT y mesa de ayuda › listado de cuentas, tablero de tickets y diagnóstico, sin botones de alta, rol, activación ni avance. | Cualquier mutación: 403. Puede levantar su propio ticket en Soporte técnico. |
| **CU-26** | IT administra cuentas y roles | IT | Usuarios y roles › alta, cambio de rol (incluido Dirección), correo, sucursal, activación y enlace de restablecimiento. | Quitar el rol o desactivar la última cuenta IT activa: 409 users.last_it; no modifica su propio rol. |
| **CU-27** | Almacén surte y confirma la carga | Almacén | Órdenes › «Preparar carga» y «Confirmar carga en unidad» › orden sin importes › Listo para cargar › Material cargado. En Cargas consulta lista y ruta. | «Sacar de la ruta»: 403 workflow.action_not_allowed_for_role; asignar una carga: 403. |
| **CU-28** | Almacén recibe una compra | Almacén | Compras › solo órdenes aprobadas o en recepción › Recibir por línea. | Sin importes ni costos; solicitudes u órdenes por autorizar: 404; tablero y reporte de compras: 403. |
| **CU-29** | Ventas consulta tabuladores y existencias | Ventas | Listas de precios › consulta y cotización por sucursal, cliente y cantidad. Inventario › disponibilidad por sucursal. | Sin alta, importación ni edición de listas; sin costo promedio, valor ni kárdex (403 inventory.kardex_forbidden). |
| **CU-30** | El chofer trabaja solo su carga | Chofer | Órdenes › solo las órdenes de su carga activa › inicia ruta, sube evidencia y registra la entrega. | Orden de otra carga o sin chofer: 404 (no revela que existe); importes en 0. |
| **CU-31** | Venta de contado con tarjeta, SPEI o monedero **[NUEVO · 1.0.1]** | Ventas | Contado con instrumento › cobro › corte de caja › CFDI PUE timbrado con la forma de pago SAT. | Pasarela rechazada: 422 payment.declined; terminal sin autorización: 400. |
| **CU-32** | Venta a crédito con evaluación de buró **[NUEVO · 1.0.1]** | Ventas | Cliente candidato › evaluación › Aprobado o Limitado › anticipo › CFDI PPD y CxC a 30 días con ticket parcial. | Ingreso $90,000 vs compra $100,000: Limitado y 422 credit.exceeds_approval sin anticipo; score bajo: Rechazado. |
| **CU-33** | Abono a cuenta por cobrar **[NUEVO · 1.0.1]** | Contabilidad / Ventas | Abono › parcialidad con saldo anterior e insoluto › REP 2.0 timbrado. | Abono mayor al saldo: 422. |
| **CU-34** | Reintento de timbrado con corrección fiscal **[NUEVO · 1.0.1]** | Contabilidad | CFDI en Error › Detalle en la fila › corregir RFC, régimen, uso o CP › Timbrar ahora. | Error tipo Pac: el worker reintenta solo; tipo Validation: espera la corrección. |
| **CU-35** | Corte de caja diario **[NUEVO · 1.0.1]** | Contabilidad | Totales por método y sucursal › arqueo › cierre con diferencia. | Cobros posteriores al cierre abren otro corte. |
| **CU-36** | Reporte contable y fiscal **[NUEVO · 1.0.1]** | Contabilidad / Dirección | Periodo y sucursal › 6 secciones › PDF y Excel. | Sin permiso: 403. |
| **CU-37** | Cotizar y convertir en venta facturada **[NUEVO · 1.0.1]** | Ventas | Cliente del catálogo › partidas con existencias › COT-000001 › convertir › CFDI timbrado. | Vencida: 422 quote.expired; segunda conversión: 409 quote.already_converted. |
| **CU-38** | Autorizar una línea de crédito editada a mano **[NUEVO · 1.0.1]** | Ventas / Contabilidad · Administración / Dirección | Buró en tiempo real › línea sugerida › edición con motivo › Pendiente › autorizar o rechazar. | Autorizar la propia solicitud: credit_line.self_approval; IT no autoriza. |
| **CU-39** | Depurar el catálogo e inventariar insumos **[NUEVO · 1.0.1]** | Inventario | Baja masiva con vista previa › auditoría con trazabilidad › insumos por área. | Con existencia o apartado: bloqueado; sin la palabra ELIMINAR: 400. |
| **CU-40** | Configurar una sucursal nueva **[NUEVO · 1.0.1]** | Dirección / IT | Sucursales › dirección con mapa, serie fiscal y almacén principal › IT asigna usuarios › la sucursal opera aislada. | Serie repetida: 409; desactivar con usuarios, corte abierto o unidades por regresar: bloqueado. |
| **CU-41** | Devolver mercancía de una venta cobrada **[NUEVO · 1.0.1]** | Ventas / Contabilidad | Venta timbrada › cantidades y reembolso › nota de crédito E › reembolso en el corte › reingreso al inventario › póliza. | Factura en error o cancelada: no admite nota; cantidades mayores a lo vendido: 422. |
| **CU-42** | Conciliar y cerrar el mes **[NUEVO · 1.0.1]** | Contabilidad | Importar CSV › conciliación automática › lotes a mano › excluir con motivo › cerrar periodo. | Mes en curso o pendientes sin conciliar: no se cierra. |
| **CU-43** | Recuperar la contraseña **[NUEVO · 1.0.1]** | Cualquier usuario | Usuario o correo › enlace por SMTP (o carpeta de recogida en desarrollo) › vigencia 30 min › un solo uso. | Sin correo registrado: ticket a IT. |
| **CU-44** | Rutear la Zona Norte sin rodeos **[NUEVO · 1.0.1]** | Logística | Fecha y zona Norte › pedidos › una carga de esa zona en el orden más corto con regreso al almacén. | Coordenadas inválidas: se vuelven a geocodificar y se guardan. |
| **CU-45** | Ubicar una sucursal sin conocer su dirección exacta **[NUEVO · 1.0.1]** | Dirección / IT | Clic o arrastre del pin › la geocodificación inversa reemplaza dirección, ciudad, estado, CP y coordenadas › guardar. | Sin Geocoding API: aviso REQUEST_DENIED y solo cambian las coordenadas; (0,0) o centro por defecto: 400. |
| **CU-46** | Activar el correo real y comprobarlo **[NUEVO · 1.0.1]** | IT | SMTP_* en el .env › recrear solo el backend › diagnóstico › «Enviar correo de prueba». | Configuración incompleta: error en la bitácora con el motivo. |
| **CU-47** | Revisar un CFDI desde su propia fila **[NUEVO · 1.0.1]** | Contabilidad | Monitor fiscal › «Detalle» › el detalle se abre debajo del comprobante con importes, error de timbrado, corrección del receptor y cancelación › «Ocultar». | Abrir otro comprobante cierra el anterior. |
| **CU-48** | Presentar la demo de la 1.0.1 **[NUEVO · 1.0.1]** | Dirección / IT | reset_demo.ps1 -To lista › http://localhost:4280 › guion de 18 pasos de GuionDemo.md. | Producción (:4200, LOGAPI_CON) no se toca; la demo no envía correos. |
| **CU-49** | Procesar un pedido por departamentos *(renumerado)* | Ventas › Inventario › Logística › Almacén › Supervisión › Chofer | Cada departamento toma la tarea en su bandeja y ejecuta la acción de su etapa. | Devolver o cancelar exige motivo; IT puede actuar en cualquier etapa. |
| **CU-50** | Registrar el retorno de una unidad *(renumerado)* | Logística | Carga finalizada › Registrar retorno en la sucursal o almacén indicado › unidad libre. | Carga con pedidos activos: no se puede registrar retorno. |

## 2.12 Modelo de datos **[ACTUALIZADO · 1.0.1]**

Tablas vigentes en SQL Server según el snapshot de Entity Framework (`AppDbContextModelSnapshot`) tras las **28 migraciones** de la 1.0.1.

| Tablas | Columnas | Llaves foráneas | Índices |
|---|---|---|---|
| 47 | 665 | 73 | 134 |

Convenciones: llaves primarias `Id` con identidad; nombres de tabla en mayúsculas (salvo `WarehouseTransfers` y `WarehouseTransferLines`); borrado **Restrict** por omisión, **Cascade** solo en partidas dependientes de su encabezado y **SetNull** en vínculos opcionales a almacén; `RowVersion` en existencias, CxC, cotizaciones y facturas para control de concurrencia.

### Migraciones agregadas en esta edición **[NUEVO · 1.0.1]**

| Migración | Qué agrega |
|---|---|
| `RenameOwnerRoleToDirection` | Renombra el rol `Owner` a `Direction` (12/11). |
| `20261117012008_AddAccountingCfdiAndReceivables` | CFDI, CxC, abonos, evaluaciones de crédito, cortes de caja y pólizas (7 tablas; columnas nulas o con valor por omisión). |
| `20261117192609_AddQuotesCustomerCreditAndOfficeSupplies` | Cotizaciones, líneas de crédito, frecuencia de clientes e insumos de oficina. |
| `20261119014513_AddBranchesReturnsReconciliationAndBureauConsent` | Sucursales, devoluciones, conciliación bancaria, cierre de periodo y autorización de buró. |

Ninguna migración borra datos. En `LOGAPI_CON` la API pasó de 25 a 28 migraciones al arrancar la 1.0.1, con respaldo previo (2.16.7).

### Comercial: pedidos, ventas, pagos, precios y cotizaciones

```mermaid
erDiagram
  DELIVERYORDER {
    int Id PK
    int CustomerId FK
    int SalesWarehouseId FK
  }
  CUSTOMERS {
    int Id PK
  }
  SALESORDERLINES {
    int Id PK
    int DeliveryOrderId FK
    int MaterialId FK
    int WarehouseId FK
  }
  SALESPAYMENTS {
    int Id PK
    int CashRegisterCutId FK
    int DeliveryOrderId FK
  }
  ORDERSTATUSHISTORIES {
    int Id PK
    int OrderId FK
  }
  PRICELISTS {
    int Id PK
    int CustomerId FK
    int WarehouseId FK
  }
  PRICELISTITEMS {
    int Id PK
    int MaterialId FK
    int PriceListId FK
  }
  MATERIALS {
    int Id PK
  }
  WAREHOUSES {
    int Id PK
    int MainWarehouseId FK
  }
  COTIZACIONES {
    int Id PK
    int ConvertedOrderId FK
    int CustomerId FK
    int WarehouseId FK
  }
  PARTIDASCOTIZACION {
    int Id PK
    int MaterialId FK
    int QuoteId FK
  }
  CUSTOMERS |o--o{ DELIVERYORDER : "CustomerId"
  WAREHOUSES |o--o{ DELIVERYORDER : "SalesWarehouseId"
  DELIVERYORDER ||--o{ SALESORDERLINES : "DeliveryOrderId"
  MATERIALS ||--o{ SALESORDERLINES : "MaterialId"
  WAREHOUSES ||--o{ SALESORDERLINES : "WarehouseId"
  DELIVERYORDER ||--o{ SALESPAYMENTS : "DeliveryOrderId"
  DELIVERYORDER ||--o{ ORDERSTATUSHISTORIES : "OrderId"
  CUSTOMERS |o--o{ PRICELISTS : "CustomerId"
  WAREHOUSES |o--o{ PRICELISTS : "WarehouseId"
  MATERIALS ||--o{ PRICELISTITEMS : "MaterialId"
  PRICELISTS ||--o{ PRICELISTITEMS : "PriceListId"
  WAREHOUSES |o--o{ WAREHOUSES : "MainWarehouseId"
  DELIVERYORDER |o--o{ COTIZACIONES : "ConvertedOrderId"
  CUSTOMERS ||--o{ COTIZACIONES : "CustomerId"
  WAREHOUSES ||--o{ COTIZACIONES : "WarehouseId"
  MATERIALS ||--o{ PARTIDASCOTIZACION : "MaterialId"
  COTIZACIONES ||--o{ PARTIDASCOTIZACION : "QuoteId"
```

### Contabilidad: CFDI, CxC, crédito, caja, pólizas, devoluciones y conciliación **[NUEVO · 1.0.1]**

```mermaid
erDiagram
  FACTURASCFDI {
    int Id PK
    int AccountReceivableId FK
    int CreditPaymentId FK
    int DeliveryOrderId FK
    int RelatedInvoiceId FK
    int WarehouseId FK
  }
  CUENTASPORCOBRAR {
    int Id PK
    int CreditEvaluationId FK
    int CustomerId FK
    int DeliveryOrderId FK
    int WarehouseId FK
  }
  ABONOSCREDITO {
    int Id PK
    int AccountReceivableId FK
    int SalesPaymentId FK
  }
  EVALUACIONCREDITICIA {
    int Id PK
    int CustomerId FK
  }
  SOLICITUDESLINEACREDITO {
    int Id PK
    int CustomerId FK
  }
  AUTORIZACIONESBURO {
    int Id PK
    int CustomerId FK
  }
  CORTECAJA {
    int Id PK
    int WarehouseId FK
  }
  POLIZASCONTABLES {
    int Id PK
    int DeliveryOrderId FK
    int WarehouseId FK
  }
  POLIZASCONTABLESDETALLE {
    int Id PK
    int AccountingEntryId FK
  }
  DEVOLUCIONESVENTA {
    int Id PK
    int CreditNoteInvoiceId FK
    int DeliveryOrderId FK
    int RefundPaymentId FK
  }
  PARTIDASDEVOLUCION {
    int Id PK
    int SalesOrderLineId FK
    int SalesReturnId FK
  }
  MOVIMIENTOSBANCARIOS {
    int Id PK
  }
  CONCILIACIONES {
    int Id PK
    int BankStatementLineId FK
    int SalesPaymentId FK
  }
  CIERRESPERIODO {
    int Id PK
  }
  CUSTOMERS {
    int Id PK
  }
  DELIVERYORDER {
    int Id PK
    int CustomerId FK
    int SalesWarehouseId FK
  }
  SALESPAYMENTS {
    int Id PK
    int CashRegisterCutId FK
    int DeliveryOrderId FK
  }
  CUENTASPORCOBRAR |o--o{ FACTURASCFDI : "AccountReceivableId"
  ABONOSCREDITO |o--o{ FACTURASCFDI : "CreditPaymentId"
  DELIVERYORDER |o--o{ FACTURASCFDI : "DeliveryOrderId"
  FACTURASCFDI |o--o{ FACTURASCFDI : "RelatedInvoiceId"
  EVALUACIONCREDITICIA |o--o{ CUENTASPORCOBRAR : "CreditEvaluationId"
  CUSTOMERS |o--o{ CUENTASPORCOBRAR : "CustomerId"
  DELIVERYORDER ||--o{ CUENTASPORCOBRAR : "DeliveryOrderId"
  CUENTASPORCOBRAR ||--o{ ABONOSCREDITO : "AccountReceivableId"
  SALESPAYMENTS |o--o{ ABONOSCREDITO : "SalesPaymentId"
  CUSTOMERS ||--o{ EVALUACIONCREDITICIA : "CustomerId"
  CUSTOMERS ||--o{ SOLICITUDESLINEACREDITO : "CustomerId"
  CUSTOMERS ||--o{ AUTORIZACIONESBURO : "CustomerId"
  DELIVERYORDER |o--o{ POLIZASCONTABLES : "DeliveryOrderId"
  POLIZASCONTABLES ||--o{ POLIZASCONTABLESDETALLE : "AccountingEntryId"
  FACTURASCFDI |o--o{ DEVOLUCIONESVENTA : "CreditNoteInvoiceId"
  DELIVERYORDER ||--o{ DEVOLUCIONESVENTA : "DeliveryOrderId"
  SALESPAYMENTS |o--o{ DEVOLUCIONESVENTA : "RefundPaymentId"
  DEVOLUCIONESVENTA ||--o{ PARTIDASDEVOLUCION : "SalesReturnId"
  MOVIMIENTOSBANCARIOS ||--o{ CONCILIACIONES : "BankStatementLineId"
  SALESPAYMENTS ||--o{ CONCILIACIONES : "SalesPaymentId"
  CUSTOMERS |o--o{ DELIVERYORDER : "CustomerId"
  CORTECAJA |o--o{ SALESPAYMENTS : "CashRegisterCutId"
  DELIVERYORDER ||--o{ SALESPAYMENTS : "DeliveryOrderId"
```

### Inventario, compras, traspasos e insumos

```mermaid
erDiagram
  MATERIALS {
    int Id PK
  }
  WAREHOUSES {
    int Id PK
    int MainWarehouseId FK
  }
  WAREHOUSESTOCKS {
    int Id PK
    int MaterialId FK
    int WarehouseId FK
  }
  INVENTORYMOVEMENTS {
    bigint Id PK
    int MaterialId FK
    int WarehouseId FK
  }
  PURCHASEORDERS {
    int Id PK
    int DeliveryOrderId FK
    int DestinationWarehouseId FK
    int SupplierId FK
  }
  PURCHASEORDERLINES {
    int Id PK
    int MaterialId FK
    int PurchaseOrderId FK
  }
  SUPPLIERS {
    int Id PK
  }
  WarehouseTransfers {
    int Id PK
    int DeliveryOrderId FK
  }
  WarehouseTransferLines {
    int Id PK
    int MaterialId FK
    int WarehouseTransferId FK
  }
  DELIVERYORDER {
    int Id PK
    int CustomerId FK
    int SalesWarehouseId FK
  }
  INSUMOSOFICINA {
    int Id PK
  }
  MOVIMIENTOSINSUMOS {
    int Id PK
    int OfficeSupplyId FK
  }
  WAREHOUSES |o--o{ WAREHOUSES : "MainWarehouseId"
  MATERIALS ||--o{ WAREHOUSESTOCKS : "MaterialId"
  WAREHOUSES ||--o{ WAREHOUSESTOCKS : "WarehouseId"
  MATERIALS ||--o{ INVENTORYMOVEMENTS : "MaterialId"
  WAREHOUSES ||--o{ INVENTORYMOVEMENTS : "WarehouseId"
  DELIVERYORDER |o--o{ PURCHASEORDERS : "DeliveryOrderId"
  WAREHOUSES ||--o{ PURCHASEORDERS : "DestinationWarehouseId"
  SUPPLIERS |o--o{ PURCHASEORDERS : "SupplierId"
  MATERIALS |o--o{ PURCHASEORDERLINES : "MaterialId"
  PURCHASEORDERS ||--o{ PURCHASEORDERLINES : "PurchaseOrderId"
  DELIVERYORDER |o--o{ WarehouseTransfers : "DeliveryOrderId"
  MATERIALS |o--o{ WarehouseTransferLines : "MaterialId"
  WarehouseTransfers ||--o{ WarehouseTransferLines : "WarehouseTransferId"
  WAREHOUSES |o--o{ DELIVERYORDER : "SalesWarehouseId"
  INSUMOSOFICINA ||--o{ MOVIMIENTOSINSUMOS : "OfficeSupplyId"
```

### Logística: cargas, flota y entregas

```mermaid
erDiagram
  LOADS {
    int Id PK
    int ActualReturnWarehouseId FK
    int OriginWarehouseId FK
    int ReturnWarehouseId FK
    int VehicleId FK
  }
  LOADORDERS {
    int Id PK
    int LoadId FK
    int OrderId FK
  }
  VEHICLES {
    int Id PK
    int WarehouseId FK
  }
  VEHICLEHISTORY {
    int Id PK
    int VehicleId FK
  }
  VEHICLEPOSITIONS {
    bigint Id PK
    int VehicleId FK
  }
  DELIVERYORDER {
    int Id PK
    int CustomerId FK
    int SalesWarehouseId FK
  }
  PARTIALDELIVERIES {
    int Id PK
    int OrderId FK
  }
  DELIVERYEVIDENCES {
    int Id PK
    int OrderId FK
  }
  WAREHOUSES {
    int Id PK
    int MainWarehouseId FK
  }
  WAREHOUSES |o--o{ LOADS : "ActualReturnWarehouseId"
  WAREHOUSES |o--o{ LOADS : "OriginWarehouseId"
  WAREHOUSES |o--o{ LOADS : "ReturnWarehouseId"
  VEHICLES ||--o{ LOADS : "VehicleId"
  LOADS ||--o{ LOADORDERS : "LoadId"
  DELIVERYORDER ||--o{ LOADORDERS : "OrderId"
  WAREHOUSES |o--o{ VEHICLES : "WarehouseId"
  VEHICLES ||--o{ VEHICLEHISTORY : "VehicleId"
  VEHICLES ||--o{ VEHICLEPOSITIONS : "VehicleId"
  WAREHOUSES |o--o{ DELIVERYORDER : "SalesWarehouseId"
  DELIVERYORDER ||--o{ PARTIALDELIVERIES : "OrderId"
  DELIVERYORDER ||--o{ DELIVERYEVIDENCES : "OrderId"
  WAREHOUSES |o--o{ WAREHOUSES : "MainWarehouseId"
```

### Seguridad, avisos, soporte y bitácoras

```mermaid
erDiagram
  AUTHUSERS {
    nvarchar Id PK
    int WarehouseId FK
  }
  PASSWORDRESETTOKENS {
    bigint Id PK
    nvarchar UserId FK
  }
  WORKFLOWNOTIFICATIONS {
    bigint Id PK
    nvarchar RecipientUserId FK
  }
  TICKETS {
    int Id PK
    nvarchar AssignedToUserId FK
    nvarchar ReportedByUserId FK
    int WarehouseId FK
  }
  WAREHOUSES {
    int Id PK
    int MainWarehouseId FK
  }
  AUDITENTRIES {
    bigint Id PK
  }
  ERRORLOGS {
    bigint Id PK
  }
  WAREHOUSES |o--o{ AUTHUSERS : "WarehouseId"
  AUTHUSERS ||--o{ PASSWORDRESETTOKENS : "UserId"
  AUTHUSERS ||--o{ WORKFLOWNOTIFICATIONS : "RecipientUserId"
  AUTHUSERS |o--o{ TICKETS : "AssignedToUserId"
  AUTHUSERS |o--o{ TICKETS : "ReportedByUserId"
  WAREHOUSES |o--o{ TICKETS : "WarehouseId"
  WAREHOUSES |o--o{ WAREHOUSES : "MainWarehouseId"
```

> Los almacenes origen y destino de `WarehouseTransfers` son referencias lógicas validadas por el servicio (sin llave foránea física).

## 2.13 Diccionario de datos **[ACTUALIZADO · 1.0.1]**

Columnas, tipos, nulabilidad, llaves e índices de las 47 tablas. Las marcadas **[NUEVO · 1.0.1]** se agregaron con los módulos de contabilidad, comercial y sucursales.

### ABONOSCREDITO **[NUEVO · 1.0.1]**

Entidad `CreditPayment`. Parcialidades de la CxC con saldo anterior e insoluto y su REP.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **AccountReceivableId** | `int` | No | FK › CUENTASPORCOBRAR |
| **SalesPaymentId** | `int` | Sí | FK › SALESPAYMENTS |
| **Amount** | `decimal(18,2)` | No |  |
| **Instrument** | `nvarchar(20)` | No |  |
| **NewBalance** | `decimal(18,2)` | No |  |
| **PaidAtUtc** | `datetime2` | No |  |
| **PartialityNumber** | `int` | No |  |
| **PaymentFormCode** | `nvarchar(2)` | No |  |
| **PreviousBalance** | `decimal(18,2)` | No |  |
| **ReceivedByUserId** | `nvarchar(100)` | No |  |
| **Reference** | `nvarchar(60)` | Sí |  |

*Índices:* (AccountReceivableId), (PaidAtUtc), único (SalesPaymentId) filtro `[SalesPaymentId] IS NOT NULL`

### AUDITENTRIES

Entidad `AuditEntry`. Bitácora de auditoría: cada alta, cambio o baja con usuario, rol, hora, campos y correlación.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `bigint` | No | PK |
| **Action** | `nvarchar(10)` | No |  |
| **AtUtc** | `datetime2` | No |  |
| **Changes** | `nvarchar(max)` | Sí |  |
| **CorrelationId** | `nvarchar(64)` | Sí |  |
| **EntityKey** | `nvarchar(100)` | No |  |
| **EntityType** | `nvarchar(100)` | No |  |
| **IpAddress** | `nvarchar(64)` | Sí |  |
| **Origin** | `nvarchar(300)` | Sí |  |
| **Role** | `nvarchar(50)` | Sí |  |
| **UserId** | `nvarchar(50)` | Sí |  |
| **Username** | `nvarchar(50)` | Sí |  |

*Índices:* (AtUtc), (UserId), (EntityType, EntityKey)

### AUTHUSERS

Entidad `AuthUser`. Cuentas de acceso: usuario, hash de contraseña, rol, estado, correo y sucursal de operación.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `nvarchar(50)` | Sí | PK |
| **WarehouseId** | `int` | Sí | FK › WAREHOUSES |
| **CreatedAt** | `datetime2` | No |  |
| **Email** | `nvarchar(200)` | Sí |  |
| **IsActive** | `bit` | No |  |
| **PasswordHash** | `nvarchar(500)` | No |  |
| **Role** | `nvarchar(50)` | No |  |
| **Username** | `nvarchar(50)` | No |  |

*Índices:* único (Email) filtro `[Email] IS NOT NULL`, único (Username), (WarehouseId)

### AUTORIZACIONESBURO **[NUEVO · 1.0.1]**

Entidad `BureauConsent`. Autorización explícita del cliente para consultar el buró: folio, canal, fecha, vigencia y usuario.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **CustomerId** | `int` | No | FK › CUSTOMERS |
| **CapturedByUserId** | `nvarchar(100)` | No |  |
| **Channel** | `nvarchar(20)` | No |  |
| **ExpiresAtUtc** | `datetime2` | No |  |
| **GrantedAtUtc** | `datetime2` | No |  |
| **Reference** | `nvarchar(100)` | No |  |
| **RevokedAtUtc** | `datetime2` | Sí |  |

*Índices:* (CustomerId, GrantedAtUtc)

### CIERRESPERIODO **[NUEVO · 1.0.1]**

Entidad `AccountingPeriodClose`. Cierre de periodo de la conciliación bancaria.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **BankDifferences** | `decimal(18,2)` | No |  |
| **ClosedAtUtc** | `datetime2` | No |  |
| **ClosedByUserId** | `nvarchar(100)` | No |  |
| **Month** | `int` | No |  |
| **Notes** | `nvarchar(500)` | Sí |  |
| **ReconciledAmount** | `decimal(18,2)` | No |  |
| **ReconciledPayments** | `int` | No |  |
| **Year** | `int` | No |  |

*Índices:* único (Year, Month)

### CONCILIACIONES **[NUEVO · 1.0.1]**

Entidad `BankMatch`. Relación entre un movimiento bancario y los cobros que concilia.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **BankStatementLineId** | `int` | No | FK › MOVIMIENTOSBANCARIOS |
| **SalesPaymentId** | `int` | No | FK › SALESPAYMENTS |
| **Amount** | `decimal(18,2)` | No |  |

*Índices:* (BankStatementLineId), único (SalesPaymentId)

### CORTECAJA **[NUEVO · 1.0.1]**

Entidad `CashRegisterCut`. Corte de caja por sucursal, día y secuencia, con totales por instrumento, efectivo contado y diferencia.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **WarehouseId** | `int` | No | FK › WAREHOUSES |
| **BusinessDate** | `datetime2` | No |  |
| **CashDifference** | `decimal(18,2)` | Sí |  |
| **CashTotal** | `decimal(18,2)` | No |  |
| **ClosedAtUtc** | `datetime2` | Sí |  |
| **ClosedByUserId** | `nvarchar(100)` | Sí |  |
| **CountedCash** | `decimal(18,2)` | Sí |  |
| **CreditCardTotal** | `decimal(18,2)` | No |  |
| **DebitCardTotal** | `decimal(18,2)` | No |  |
| **GrandTotal** | `decimal(18,2)` | No |  |
| **Notes** | `nvarchar(500)` | Sí |  |
| **OpenedAtUtc** | `datetime2` | No |  |
| **PaymentsCount** | `int` | No |  |
| **RowVersion** | `rowversion` | No | RowVersion |
| **Sequence** | `int` | No |  |
| **Status** | `nvarchar(20)` | No |  |
| **TransferTotal** | `decimal(18,2)` | No |  |
| **WalletTotal** | `decimal(18,2)` | No |  |

*Índices:* único (WarehouseId, BusinessDate, Sequence)

### COTIZACIONES **[NUEVO · 1.0.1]**

Entidad `Quote`. Cotización COT-xxxxxx con cliente, sucursal, vigencia, estatus y venta resultante.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **ConvertedOrderId** | `int` | Sí | FK › DELIVERYORDER |
| **CustomerId** | `int` | No | FK › CUSTOMERS |
| **WarehouseId** | `int` | No | FK › WAREHOUSES |
| **ConvertedAtUtc** | `datetime2` | Sí |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **CreatedByUserId** | `nvarchar(100)` | No |  |
| **CustomerName** | `nvarchar(250)` | No |  |
| **CustomerPhone** | `nvarchar(20)` | Sí |  |
| **DiscountAmount** | `decimal(18,2)` | No |  |
| **Notes** | `nvarchar(1000)` | Sí |  |
| **RowVersion** | `rowversion` | No | RowVersion |
| **Status** | `nvarchar(20)` | No |  |
| **Subtotal** | `decimal(18,2)` | No |  |
| **TaxAmount** | `decimal(18,2)` | No |  |
| **Total** | `decimal(18,2)` | No |  |
| **ValidUntil** | `datetime2` | No |  |

*Índices:* (ConvertedOrderId), (CustomerId), (WarehouseId), (Status, ValidUntil)

### CUENTASPORCOBRAR **[NUEVO · 1.0.1]**

Entidad `AccountReceivable`. Cuenta por cobrar de una venta a crédito: cliente, importe, saldo, días de crédito, vencimiento y estatus.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **CreditEvaluationId** | `int` | Sí | FK › EVALUACIONCREDITICIA |
| **CustomerId** | `int` | Sí | FK › CUSTOMERS |
| **DeliveryOrderId** | `int` | No | FK › DELIVERYORDER |
| **WarehouseId** | `int` | Sí | FK › WAREHOUSES |
| **Balance** | `decimal(18,2)` | No |  |
| **CreditDays** | `int` | No |  |
| **CustomerName** | `nvarchar(300)` | No |  |
| **CustomerRfc** | `nvarchar(13)` | Sí |  |
| **DueDate** | `datetime2` | No |  |
| **IssuedAtUtc** | `datetime2` | No |  |
| **OriginalAmount** | `decimal(18,2)` | No |  |
| **PaidAtUtc** | `datetime2` | Sí |  |
| **RowVersion** | `rowversion` | No | RowVersion |
| **Status** | `nvarchar(20)` | No |  |

*Índices:* (CreditEvaluationId), (CustomerId), único (DeliveryOrderId), (WarehouseId), (Status, DueDate)

### CUSTOMERS

Entidad `Customer`. Catálogo de clientes con datos de contacto, dirección y crédito.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **CfdiUse** | `nvarchar(4)` | Sí |  |
| **ContactName** | `nvarchar(200)` | No |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **CreditDays** | `int` | No |  |
| **CreditLimit** | `decimal(18,2)` | Sí |  |
| **CustomerCode** | `nvarchar(50)` | No |  |
| **DeclaredMonthlyIncome** | `decimal(18,2)` | Sí |  |
| **DefaultDeliveryAddress** | `nvarchar(500)` | No |  |
| **DefaultLatitude** | `decimal(9,6)` | Sí |  |
| **DefaultLongitude** | `decimal(9,6)` | Sí |  |
| **DefaultSector** | `nvarchar(100)` | Sí |  |
| **Email** | `nvarchar(200)` | No |  |
| **FiscalPostalCode** | `nvarchar(5)` | Sí |  |
| **FiscalRegime** | `nvarchar(3)` | Sí |  |
| **FrequencyOverride** | `bit` | Sí |  |
| **FrequencyOverrideReason** | `nvarchar(300)` | Sí |  |
| **IsActive** | `bit` | No |  |
| **IsCreditCandidate** | `bit` | No |  |
| **LastBureauAtUtc** | `datetime2` | Sí |  |
| **LastBureauScore** | `int` | Sí |  |
| **LegalName** | `nvarchar(250)` | No |  |
| **Phone** | `nvarchar(50)` | No |  |
| **TaxId** | `nvarchar(50)` | Sí |  |
| **UpdatedAtUtc** | `datetime2` | No |  |

*Índices:* único (CustomerCode), (LegalName)

### DELIVERYEVIDENCES

Entidad `DeliveryEvidence`. Fotografías de evidencia de entrega ligadas al pedido.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **OrderId** | `int` | No | FK › DELIVERYORDER |
| **Comments** | `nvarchar(1000)` | Sí |  |
| **ContentType** | `nvarchar(100)` | No |  |
| **EvidenceType** | `nvarchar(50)` | No |  |
| **FileSize** | `bigint` | No |  |
| **OriginalFileName** | `nvarchar(255)` | No |  |
| **StoredFileName** | `nvarchar(255)` | No |  |
| **UploadedAtUtc** | `datetime2` | No |  |
| **UploadedByUserId** | `nvarchar(100)` | No |  |

*Índices:* (OrderId)

### DELIVERYORDER

Entidad `DeliveryOrder`. Pedido de venta y entrega: cliente, dirección, peso, estatus del flujo, pago y responsable de la tarea.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **CustomerId** | `int` | Sí | FK › CUSTOMERS |
| **SalesWarehouseId** | `int` | Sí | FK › WAREHOUSES |
| **AmountPaid** | `decimal(18,2)` | No |  |
| **AssignedAtUtc** | `datetime2` | Sí |  |
| **AssignedToUserId** | `nvarchar(50)` | Sí |  |
| **CreatedAt** | `datetime2` | No |  |
| **Customer** | `nvarchar(200)` | No |  |
| **CustomerPhone** | `nvarchar(20)` | Sí |  |
| **DeliveryAddress** | `nvarchar(500)` | No |  |
| **DeliveryLatitude** | `decimal(9,6)` | Sí |  |
| **DeliveryLongitude** | `decimal(9,6)` | Sí |  |
| **DeliverySurcharge** | `decimal(12,2)` | No |  |
| **DeliveryZone** | `nvarchar(10)` | Sí |  |
| **DiscountAmount** | `decimal(18,2)` | No |  |
| **ExternalFolio** | `nvarchar(100)` | Sí |  |
| **IepsAmount** | `decimal(18,2)` | No |  |
| **IsPriority** | `bit` | No |  |
| **PaymentMethod** | `nvarchar(20)` | Sí |  |
| **PaymentStatus** | `nvarchar(20)` | Sí |  |
| **PriorityLevel** | `int` | No |  |
| **PriorityReason** | `nvarchar(500)` | Sí |  |
| **RefundedAmount** | `decimal(18,2)` | No |  |
| **ReturnedAmount** | `decimal(18,2)` | No |  |
| **RowVersion** | `rowversion` | No | RowVersion |
| **ScheduledDate** | `datetime2` | Sí |  |
| **Sector** | `nvarchar(100)` | No |  |
| **StageEnteredAtUtc** | `datetime2` | Sí |  |
| **Status** | `nvarchar(50)` | No |  |
| **Subtotal** | `decimal(18,2)` | No |  |
| **TaxAmount** | `decimal(18,2)` | No |  |
| **Total** | `decimal(18,2)` | No |  |
| **Weight** | `decimal(12,2)` | No |  |

*Índices:* (CustomerId), (CustomerPhone), único (ExternalFolio) filtro `[ExternalFolio] IS NOT NULL`, (SalesWarehouseId), (ScheduledDate), (Status), (Status, StageEnteredAtUtc), (Sector, PriorityLevel, ScheduledDate)

### DEVOLUCIONESVENTA **[NUEVO · 1.0.1]**

Entidad `SalesReturn`. Devolución de venta con reembolso y nota de crédito tipo E.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **CreditNoteInvoiceId** | `int` | Sí | FK › FACTURASCFDI |
| **DeliveryOrderId** | `int` | No | FK › DELIVERYORDER |
| **RefundPaymentId** | `int` | Sí | FK › SALESPAYMENTS |
| **AppliedToReceivable** | `decimal(18,2)` | No |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **CreatedByUserId** | `nvarchar(100)` | No |  |
| **CustomerId** | `int` | Sí |  |
| **IepsAmount** | `decimal(18,2)` | No |  |
| **Kind** | `nvarchar(20)` | No |  |
| **Reason** | `nvarchar(500)` | No |  |
| **RefundAmount** | `decimal(18,2)` | No |  |
| **RefundMethod** | `nvarchar(30)` | No |  |
| **RefundReference** | `nvarchar(60)` | Sí |  |
| **RowVersion** | `rowversion` | No | RowVersion |
| **Subtotal** | `decimal(18,2)` | No |  |
| **TaxAmount** | `decimal(18,2)` | No |  |
| **Total** | `decimal(18,2)` | No |  |
| **WarehouseId** | `int` | No |  |

*Índices:* (CreatedAtUtc), (CreditNoteInvoiceId), (DeliveryOrderId), (RefundPaymentId)

### ERRORLOGS

Entidad `ErrorLogEntry`. Bitácora técnica de errores de API y navegador con traceId y versión.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `bigint` | No | PK |
| **AppVersion** | `nvarchar(40)` | No |  |
| **CorrelationId** | `nvarchar(64)` | Sí |  |
| **ExceptionType** | `nvarchar(200)` | Sí |  |
| **Fingerprint** | `nvarchar(40)` | No |  |
| **LastOccurredAtUtc** | `datetime2` | No |  |
| **Location** | `nvarchar(300)` | No |  |
| **Message** | `nvarchar(2000)` | No |  |
| **OccurredAtUtc** | `datetime2` | No |  |
| **OccurrenceCount** | `int` | No |  |
| **Source** | `nvarchar(20)` | No |  |
| **StackTrace** | `nvarchar(max)` | Sí |  |
| **StatusCode** | `int` | Sí |  |
| **Url** | `nvarchar(500)` | Sí |  |
| **UserAgent** | `nvarchar(300)` | Sí |  |
| **UserId** | `nvarchar(50)` | Sí |  |
| **Username** | `nvarchar(50)` | Sí |  |

*Índices:* (Fingerprint, LastOccurredAtUtc), (Source, LastOccurredAtUtc)

### EVALUACIONCREDITICIA **[NUEVO · 1.0.1]**

Entidad `CreditEvaluation`. Evaluación de crédito: score, ingreso, deuda, capacidad, máximo aprobado, decisión, vigencia y pedido que la usó.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **CustomerId** | `int` | No | FK › CUSTOMERS |
| **BureauProvider** | `nvarchar(60)` | No |  |
| **BureauReference** | `nvarchar(60)` | No |  |
| **ConsumedByOrderId** | `int` | Sí |  |
| **CurrentOpenBalance** | `decimal(18,2)` | No |  |
| **Decision** | `nvarchar(20)` | No |  |
| **DeclaredMonthlyIncome** | `decimal(18,2)` | No |  |
| **EvaluatedAtUtc** | `datetime2` | No |  |
| **EvaluatedByUserId** | `nvarchar(100)` | No |  |
| **ExpiresAtUtc** | `datetime2` | No |  |
| **ExternalDebt** | `decimal(18,2)` | No |  |
| **MaxApprovedAmount** | `decimal(18,2)` | No |  |
| **MinimumScore** | `int` | No |  |
| **PaymentCapacity** | `decimal(18,2)` | No |  |
| **Reasons** | `nvarchar(1000)` | No |  |
| **RequestedAmount** | `decimal(18,2)` | No |  |
| **Score** | `int` | No |  |

*Índices:* (CustomerId, EvaluatedAtUtc)

### FACTURASCFDI **[NUEVO · 1.0.1]**

Entidad `CfdiInvoice`. CFDI 4.0 de ingreso (PUE/PPD), complemento de pago (REP) y nota de crédito (E): emisor, receptor, importes, estatus, UUID, XML, intentos, error, clave de idempotencia y cancelación.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **AccountReceivableId** | `int` | Sí | FK › CUENTASPORCOBRAR |
| **CreditPaymentId** | `int` | Sí | FK › ABONOSCREDITO |
| **DeliveryOrderId** | `int` | Sí | FK › DELIVERYORDER |
| **RelatedInvoiceId** | `int` | Sí | FK › FACTURASCFDI |
| **WarehouseId** | `int` | Sí | FK › WAREHOUSES |
| **CancellationReason** | `nvarchar(2)` | Sí |  |
| **CancelledAtUtc** | `datetime2` | Sí |  |
| **CancelledByUserId** | `nvarchar(100)` | Sí |  |
| **CfdiUse** | `nvarchar(4)` | No |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **CreatedByUserId** | `nvarchar(100)` | No |  |
| **Currency** | `nvarchar(3)` | No |  |
| **Discount** | `decimal(18,2)` | No |  |
| **ErrorKind** | `nvarchar(20)` | No |  |
| **ExpeditionPostalCode** | `nvarchar(5)` | No |  |
| **IdempotencyKey** | `nvarchar(64)` | Sí |  |
| **IepsAmount** | `decimal(18,2)` | No |  |
| **IssuerFiscalRegime** | `nvarchar(3)` | No |  |
| **IssuerName** | `nvarchar(300)` | No |  |
| **IssuerRfc** | `nvarchar(13)` | No |  |
| **IvaAmount** | `decimal(18,2)` | No |  |
| **LastAttemptAtUtc** | `datetime2` | Sí |  |
| **LastError** | `nvarchar(2000)` | Sí |  |
| **PacProvider** | `nvarchar(60)` | Sí |  |
| **PaymentFormCode** | `nvarchar(2)` | Sí |  |
| **PaymentMethodCode** | `nvarchar(3)` | Sí |  |
| **ReceiverFiscalRegime** | `nvarchar(3)` | No |  |
| **ReceiverName** | `nvarchar(300)` | No |  |
| **ReceiverPostalCode** | `nvarchar(5)` | No |  |
| **ReceiverRfc** | `nvarchar(13)` | No |  |
| **RowVersion** | `rowversion` | No | RowVersion |
| **SalesReturnId** | `int` | Sí |  |
| **SatCertificateNumber** | `nvarchar(20)` | Sí |  |
| **Serie** | `nvarchar(25)` | No |  |
| **StampAttempts** | `int` | No |  |
| **StampedAtUtc** | `datetime2` | Sí |  |
| **Status** | `nvarchar(20)` | No |  |
| **Subtotal** | `decimal(18,2)` | No |  |
| **Total** | `decimal(18,2)` | No |  |
| **Type** | `nvarchar(20)` | No |  |
| **Uuid** | `nvarchar(36)` | Sí |  |
| **Xml** | `nvarchar(max)` | Sí |  |

*Índices:* (AccountReceivableId), (CreatedAtUtc), (CreditPaymentId), (DeliveryOrderId), único (IdempotencyKey) filtro `[IdempotencyKey] IS NOT NULL`, (RelatedInvoiceId), (SalesReturnId), único (Uuid) filtro `[Uuid] IS NOT NULL`, (WarehouseId), (Status, Type)

### INSUMOSOFICINA **[NUEVO · 1.0.1]**

Entidad `OfficeSupply`. Catálogo de insumos de oficina con existencia y mínimo.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **Category** | `nvarchar(80)` | No |  |
| **Code** | `nvarchar(50)` | No |  |
| **IsActive** | `bit` | No |  |
| **Location** | `nvarchar(150)` | Sí |  |
| **MinimumQuantity** | `decimal(18,3)` | No |  |
| **Name** | `nvarchar(200)` | No |  |
| **Quantity** | `decimal(18,3)` | No |  |
| **RowVersion** | `rowversion` | No | RowVersion |
| **UnitOfMeasure** | `nvarchar(30)` | No |  |
| **UpdatedAtUtc** | `datetime2` | No |  |

*Índices:* único (Code)

### INVENTORYMOVEMENTS

Entidad `InventoryMovement`. Kárdex: entradas y salidas por almacén con costo promedio vigente.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `bigint` | No | PK |
| **MaterialId** | `int` | No | FK › MATERIALS |
| **WarehouseId** | `int` | No | FK › WAREHOUSES |
| **CreatedAtUtc** | `datetime2` | No |  |
| **MovementType** | `nvarchar(40)` | No |  |
| **NewBalance** | `decimal(18,3)` | No |  |
| **Notes** | `nvarchar(500)` | Sí |  |
| **PreviousBalance** | `decimal(18,3)` | No |  |
| **Quantity** | `decimal(18,3)` | No |  |
| **ReferenceId** | `nvarchar(100)` | Sí |  |
| **ReferenceType** | `nvarchar(50)` | Sí |  |
| **UnitCost** | `decimal(18,4)` | No |  |
| **UserId** | `nvarchar(100)` | No |  |

*Índices:* (MaterialId), (ReferenceType, ReferenceId), (WarehouseId, MaterialId, CreatedAtUtc)

### LOADORDERS

Entidad `LoadOrder`. Pedidos incluidos en una carga y su orden de visita.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **LoadId** | `int` | No | FK › LOADS |
| **OrderId** | `int` | No | FK › DELIVERYORDER |
| **AssignedWeight** | `decimal(12,2)` | No |  |
| **Sequence** | `int` | No |  |

*Índices:* (OrderId), único (LoadId, OrderId)

### LOADS

Entidad `Load`. Carga de una unidad: almacén de salida y retorno, chofer, estatus y polilínea planeada.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **ActualReturnWarehouseId** | `int` | Sí | FK › WAREHOUSES |
| **OriginWarehouseId** | `int` | Sí | FK › WAREHOUSES |
| **ReturnWarehouseId** | `int` | Sí | FK › WAREHOUSES |
| **VehicleId** | `int` | No | FK › VEHICLES |
| **CompletedAtUtc** | `datetime2` | Sí |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **CreatedByUserId** | `nvarchar(100)` | No |  |
| **DispatchedAtUtc** | `datetime2` | Sí |  |
| **DriverUserId** | `nvarchar(50)` | Sí |  |
| **PlannedPolyline** | `nvarchar(max)` | Sí |  |
| **ReturnLatitude** | `decimal(9,6)` | Sí |  |
| **ReturnLocation** | `nvarchar(max)` | Sí |  |
| **ReturnLongitude** | `decimal(9,6)` | Sí |  |
| **ReturnedAtUtc** | `datetime2` | Sí |  |
| **ReturnedByUserId** | `nvarchar(max)` | Sí |  |
| **RouteDate** | `datetime2` | No |  |
| **RouteMode** | `nvarchar(20)` | No |  |
| **Status** | `nvarchar(30)` | No |  |
| **TotalWeight** | `decimal(12,2)` | No |  |

*Índices:* (ActualReturnWarehouseId), (DriverUserId), (OriginWarehouseId), (ReturnWarehouseId), (Status), (VehicleId, RouteDate)

### MATERIALS

Entidad `Material`. Catálogo de materiales: clave, unidad, costos, precio sugerido, reposición y ciclo de vida.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **Barcode** | `nvarchar(100)` | Sí |  |
| **Brand** | `nvarchar(150)` | Sí |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **Currency** | `nvarchar(10)` | No |  |
| **Description** | `nvarchar(500)` | No |  |
| **Group** | `nvarchar(150)` | No |  |
| **IepsRate** | `decimal(7,4)` | No |  |
| **IsActive** | `bit` | No |  |
| **IsFinishedProduct** | `bit` | No |  |
| **IsInventoryTracked** | `bit` | No |  |
| **IsObsolete** | `bit` | No |  |
| **IsPurchasable** | `bit` | No |  |
| **IsSellable** | `bit` | No |  |
| **IsService** | `bit` | No |  |
| **MaximumStock** | `decimal(18,3)` | No |  |
| **MinimumStock** | `decimal(18,3)` | No |  |
| **ObsoleteReason** | `nvarchar(300)` | Sí |  |
| **ObsoletedAtUtc** | `datetime2` | Sí |  |
| **ObsoletedByUserId** | `nvarchar(50)` | Sí |  |
| **PartNumber** | `nvarchar(100)` | No |  |
| **ReorderPoint** | `decimal(18,3)` | No |  |
| **SatCode** | `nvarchar(50)` | Sí |  |
| **SourceKey** | `nvarchar(100)` | No |  |
| **SuggestedPrice** | `decimal(18,4)` | No |  |
| **TaxRate** | `decimal(7,4)` | No |  |
| **UnitCost** | `decimal(18,4)` | No |  |
| **UnitOfMeasure** | `nvarchar(50)` | No |  |
| **UpdatedAtUtc** | `datetime2` | No |  |
| **WeightKg** | `decimal(18,4)` | Sí |  |

*Índices:* (IsObsolete), (PartNumber), único (SourceKey), (Group, IsActive)

### MOVIMIENTOSBANCARIOS **[NUEVO · 1.0.1]**

Entidad `BankStatementLine`. Movimientos del estado de cuenta importado (CSV) con huella anti-duplicados.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **Amount** | `decimal(18,2)` | No |  |
| **BankAccount** | `nvarchar(40)` | No |  |
| **Description** | `nvarchar(300)` | No |  |
| **Difference** | `decimal(18,2)` | No |  |
| **Fingerprint** | `nvarchar(64)` | No |  |
| **ImportedAtUtc** | `datetime2` | No |  |
| **ImportedByUserId** | `nvarchar(100)` | No |  |
| **MatchedAtUtc** | `datetime2` | Sí |  |
| **MatchedByUserId** | `nvarchar(100)` | Sí |  |
| **Notes** | `nvarchar(500)` | Sí |  |
| **PostedDate** | `datetime2` | No |  |
| **Reference** | `nvarchar(100)` | Sí |  |
| **RowVersion** | `rowversion` | No | RowVersion |
| **Status** | `nvarchar(20)` | No |  |

*Índices:* único (Fingerprint), (PostedDate, Status)

### MOVIMIENTOSINSUMOS **[NUEVO · 1.0.1]**

Entidad `OfficeSupplyMovement`. Entradas, salidas a un área y ajustes de insumos.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **OfficeSupplyId** | `int` | No | FK › INSUMOSOFICINA |
| **Area** | `nvarchar(100)` | Sí |  |
| **Balance** | `decimal(18,3)` | No |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **Notes** | `nvarchar(300)` | Sí |  |
| **Quantity** | `decimal(18,3)` | No |  |
| **Type** | `nvarchar(20)` | No |  |
| **UserId** | `nvarchar(100)` | No |  |

*Índices:* (OfficeSupplyId, CreatedAtUtc)

### ORDERSTATUSHISTORIES

Entidad `OrderStatusHistory`. Historial de cada cambio de estatus del pedido con usuario, hora y motivo.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **OrderId** | `int` | No | FK › DELIVERYORDER |
| **ChangedAt** | `datetime2` | No |  |
| **ChangedByUserId** | `nvarchar(100)` | No |  |
| **NewStatus** | `nvarchar(50)` | No |  |
| **PreviousStatus** | `nvarchar(50)` | No |  |
| **Reason** | `nvarchar(500)` | No |  |
| **TicketReference** | `nvarchar(100)` | Sí |  |

*Índices:* (ChangedAt), (OrderId)

### PARTIALDELIVERIES

Entidad `PartialDelivery`. Entregas parciales: peso entregado, remanente y nueva fecha.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **OrderId** | `int` | No | FK › DELIVERYORDER |
| **Comments** | `nvarchar(1000)` | Sí |  |
| **DeliveredWeight** | `decimal(12,2)` | No |  |
| **OrderedWeight** | `decimal(12,2)` | No |  |
| **PendingWeight** | `decimal(12,2)` | No |  |
| **Reason** | `nvarchar(500)` | No |  |
| **RegisteredAtUtc** | `datetime2` | No |  |
| **RegisteredByUserId** | `nvarchar(100)` | No |  |
| **RescheduledDate** | `datetime2` | Sí |  |

*Índices:* (OrderId)

### PARTIDASCOTIZACION **[NUEVO · 1.0.1]**

Entidad `QuoteLine`. Partidas de la cotización con precio y descuento congelados.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **MaterialId** | `int` | No | FK › MATERIALS |
| **QuoteId** | `int` | No | FK › COTIZACIONES |
| **Description** | `nvarchar(500)` | No |  |
| **DiscountAmount** | `decimal(18,2)` | No |  |
| **LineNumber** | `int` | No |  |
| **Quantity** | `decimal(18,3)` | No |  |
| **SourceKey** | `nvarchar(100)` | No |  |
| **Subtotal** | `decimal(18,2)` | No |  |
| **TaxAmount** | `decimal(18,2)` | No |  |
| **TaxRate** | `decimal(7,4)` | No |  |
| **Total** | `decimal(18,2)` | No |  |
| **UnitOfMeasure** | `nvarchar(50)` | No |  |
| **UnitPrice** | `decimal(18,4)` | No |  |

*Índices:* (MaterialId), (QuoteId)

### PARTIDASDEVOLUCION **[NUEVO · 1.0.1]**

Entidad `SalesReturnLine`. Partidas devueltas con importe proporcional e impuestos.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **SalesOrderLineId** | `int` | No | FK › SALESORDERLINES |
| **SalesReturnId** | `int` | No | FK › DEVOLUCIONESVENTA |
| **Description** | `nvarchar(500)` | No |  |
| **IepsAmount** | `decimal(18,2)` | No |  |
| **IepsRate** | `decimal(5,2)` | No |  |
| **MaterialId** | `int` | No |  |
| **Quantity** | `decimal(18,3)` | No |  |
| **ReleasedQuantity** | `decimal(18,3)` | No |  |
| **RestockedQuantity** | `decimal(18,3)` | No |  |
| **SourceKey** | `nvarchar(100)` | No |  |
| **Subtotal** | `decimal(18,2)` | No |  |
| **TaxAmount** | `decimal(18,2)` | No |  |
| **TaxRate** | `decimal(5,2)` | No |  |
| **Total** | `decimal(18,2)` | No |  |
| **UnitOfMeasure** | `nvarchar(50)` | No |  |
| **UnitPrice** | `decimal(18,4)` | No |  |
| **WarehouseId** | `int` | No |  |

*Índices:* (SalesOrderLineId), (SalesReturnId)

### PASSWORDRESETTOKENS

Entidad `PasswordResetToken`. Tokens de restablecimiento (solo hash SHA-256) con vigencia y uso.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `bigint` | No | PK |
| **UserId** | `nvarchar(50)` | No | FK › AUTHUSERS |
| **CreatedAtUtc** | `datetime2` | No |  |
| **ExpiresAtUtc** | `datetime2` | No |  |
| **IssuedBy** | `nvarchar(50)` | No |  |
| **RequestedFromIp** | `nvarchar(64)` | Sí |  |
| **TokenHash** | `nchar(64)` | No |  |
| **UsedAtUtc** | `datetime2` | Sí |  |

*Índices:* único (TokenHash), (UserId, UsedAtUtc)

### POLIZASCONTABLES **[NUEVO · 1.0.1]**

Entidad `AccountingEntry`. Póliza contable de ingreso (PI-), diario (PD-) o egreso, por venta, cobro, devolución o cancelación.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **DeliveryOrderId** | `int` | Sí | FK › DELIVERYORDER |
| **WarehouseId** | `int` | Sí | FK › WAREHOUSES |
| **Concept** | `nvarchar(300)` | No |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **CreatedByUserId** | `nvarchar(100)` | No |  |
| **EntryDate** | `datetime2` | No |  |
| **SourceId** | `nvarchar(50)` | No |  |
| **SourceType** | `nvarchar(30)` | No |  |
| **Type** | `nvarchar(20)` | No |  |

*Índices:* (DeliveryOrderId), (EntryDate), (WarehouseId), (SourceType, SourceId)

### POLIZASCONTABLESDETALLE **[NUEVO · 1.0.1]**

Entidad `AccountingEntryLine`. Cargos y abonos de la póliza por cuenta del catálogo mínimo SAT.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **AccountingEntryId** | `int` | No | FK › POLIZASCONTABLES |
| **AccountCode** | `nvarchar(20)` | No |  |
| **AccountName** | `nvarchar(150)` | No |  |
| **Credit** | `decimal(18,2)` | No |  |
| **Debit** | `decimal(18,2)` | No |  |
| **Description** | `nvarchar(300)` | Sí |  |
| **LineNumber** | `int` | No |  |

*Índices:* (AccountCode), (AccountingEntryId)

### PRICELISTITEMS

Entidad `PriceListItem`. Escalas de precio por material y cantidad mínima.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **MaterialId** | `int` | No | FK › MATERIALS |
| **PriceListId** | `int` | No | FK › PRICELISTS |
| **MinQuantity** | `decimal(18,3)` | No |  |
| **UnitPrice** | `decimal(18,4)` | No |  |

*Índices:* (MaterialId), único (PriceListId, MaterialId, MinQuantity)

### PRICELISTS

Entidad `PriceList`. Encabezado de listas de precios: alcance por sucursal, cliente o temporada, prioridad y vigencia.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **CustomerId** | `int` | Sí | FK › CUSTOMERS |
| **WarehouseId** | `int` | Sí | FK › WAREHOUSES |
| **Code** | `nvarchar(50)` | No |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **CreatedByUserId** | `nvarchar(100)` | No |  |
| **Currency** | `nvarchar(10)` | No |  |
| **Description** | `nvarchar(500)` | Sí |  |
| **FrequentCustomersOnly** | `bit` | No |  |
| **IsActive** | `bit` | No |  |
| **Name** | `nvarchar(150)` | No |  |
| **Priority** | `int` | No |  |
| **RowVersion** | `rowversion` | No | RowVersion |
| **SeasonName** | `nvarchar(100)` | Sí |  |
| **UpdatedAtUtc** | `datetime2` | No |  |
| **ValidFrom** | `date` | Sí |  |
| **ValidTo** | `date` | Sí |  |

*Índices:* único (Code), (CustomerId), (WarehouseId), (IsActive, ValidFrom, ValidTo)

### PURCHASEORDERLINES

Entidad `PurchaseOrderLine`. Partidas de la orden de compra: cantidad pedida, recibida y costo.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **MaterialId** | `int` | Sí | FK › MATERIALS |
| **PurchaseOrderId** | `int` | No | FK › PURCHASEORDERS |
| **Description** | `nvarchar(500)` | No |  |
| **LineNumber** | `int` | No |  |
| **PartNumber** | `nvarchar(100)` | No |  |
| **Quantity** | `decimal(18,3)` | No |  |
| **ReceivedQuantity** | `decimal(18,3)` | No |  |
| **TotalCost** | `decimal(18,2)` | No |  |
| **UnitCost** | `decimal(18,2)` | No |  |

*Índices:* (MaterialId), (PurchaseOrderId)

### PURCHASEORDERS

Entidad `PurchaseOrder`. Solicitudes y órdenes de compra con proveedor, almacén destino y estatus.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **DeliveryOrderId** | `int` | Sí | FK › DELIVERYORDER |
| **DestinationWarehouseId** | `int` | No | FK › WAREHOUSES |
| **SupplierId** | `int` | Sí | FK › SUPPLIERS |
| **ApprovedAtUtc** | `datetime2` | Sí |  |
| **ApprovedByUserId** | `nvarchar(100)` | Sí |  |
| **CancellationReason** | `nvarchar(500)` | Sí |  |
| **CancelledAtUtc** | `datetime2` | Sí |  |
| **CancelledByUserId** | `nvarchar(100)` | Sí |  |
| **ConvertedAtUtc** | `datetime2` | Sí |  |
| **ConvertedByUserId** | `nvarchar(100)` | Sí |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **CreatedByUserId** | `nvarchar(100)` | No |  |
| **Folio** | `nvarchar(50)` | No |  |
| **Notes** | `nvarchar(1000)` | Sí |  |
| **RequestFolio** | `nvarchar(50)` | Sí |  |
| **Status** | `nvarchar(30)` | No |  |
| **TotalAmount** | `decimal(18,2)` | No |  |

*Índices:* (DeliveryOrderId), (DestinationWarehouseId), único (Folio), (Status), (SupplierId)

### SALESORDERLINES

Entidad `SalesOrderLine`. Partidas de la venta: material, cantidad, precio, impuestos y forma de surtido.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **DeliveryOrderId** | `int` | No | FK › DELIVERYORDER |
| **MaterialId** | `int` | No | FK › MATERIALS |
| **WarehouseId** | `int` | No | FK › WAREHOUSES |
| **Description** | `nvarchar(500)` | No |  |
| **DiscountAmount** | `decimal(18,2)` | No |  |
| **FulfillmentAction** | `nvarchar(20)` | No |  |
| **IepsAmount** | `decimal(18,2)` | No |  |
| **IepsRate** | `decimal(7,4)` | No |  |
| **LineNumber** | `int` | No |  |
| **Quantity** | `decimal(18,3)` | No |  |
| **SoldAtUtc** | `datetime2` | No |  |
| **SourceKey** | `nvarchar(100)` | No |  |
| **Subtotal** | `decimal(18,2)` | No |  |
| **TaxAmount** | `decimal(18,2)` | No |  |
| **TaxRate** | `decimal(7,4)` | No |  |
| **Total** | `decimal(18,2)` | No |  |
| **UnitOfMeasure** | `nvarchar(50)` | No |  |
| **UnitPrice** | `decimal(18,4)` | No |  |

*Índices:* (DeliveryOrderId), (SoldAtUtc), (MaterialId, SoldAtUtc), (WarehouseId, SoldAtUtc)

### SALESPAYMENTS

Entidad `SalesPayment`. Pagos y abonos de la venta por instrumento y referencia.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **CashRegisterCutId** | `int` | Sí | FK › CORTECAJA |
| **DeliveryOrderId** | `int` | No | FK › DELIVERYORDER |
| **Amount** | `decimal(18,2)` | No |  |
| **AmountTendered** | `decimal(18,2)` | Sí |  |
| **ChangeGiven** | `decimal(18,2)` | Sí |  |
| **Instrument** | `nvarchar(20)` | No |  |
| **IsRefund** | `bit` | No |  |
| **MaskedCardNumber** | `nvarchar(19)` | Sí |  |
| **Notes** | `nvarchar(500)` | Sí |  |
| **ReceivedAtUtc** | `datetime2` | No |  |
| **ReceivedByUserId** | `nvarchar(100)` | No |  |
| **Reference** | `nvarchar(60)` | Sí |  |

*Índices:* (CashRegisterCutId), (DeliveryOrderId), (ReceivedAtUtc)

### SOLICITUDESLINEACREDITO **[NUEVO · 1.0.1]**

Entidad `CreditLineRequest`. Solicitud de línea de crédito: sugerida, editada, autoaplicada o pendiente de autorización.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **CustomerId** | `int` | No | FK › CUSTOMERS |
| **Eligible** | `bit` | No |  |
| **Reason** | `nvarchar(500)` | Sí |  |
| **RequestedAtUtc** | `datetime2` | No |  |
| **RequestedByUserId** | `nvarchar(100)` | No |  |
| **RequestedDays** | `int` | No |  |
| **RequestedLimit** | `decimal(18,2)` | No |  |
| **ReviewNotes** | `nvarchar(500)` | Sí |  |
| **ReviewedAtUtc** | `datetime2` | Sí |  |
| **ReviewedByUserId** | `nvarchar(100)` | Sí |  |
| **Score** | `int` | No |  |
| **Status** | `nvarchar(20)` | No |  |
| **SuggestedDays** | `int` | No |  |
| **SuggestedLimit** | `decimal(18,2)` | No |  |

*Índices:* (CustomerId), (Status, RequestedAtUtc)

### SUPPLIERS

Entidad `Supplier`. Catálogo de proveedores.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **ContactName** | `nvarchar(max)` | No |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **Email** | `nvarchar(max)` | No |  |
| **IsActive** | `bit` | No |  |
| **LegalName** | `nvarchar(250)` | No |  |
| **Phone** | `nvarchar(max)` | No |  |
| **SupplierCode** | `nvarchar(50)` | No |  |
| **TaxId** | `nvarchar(50)` | No |  |

*Índices:* único (SupplierCode), único (TaxId)

### TICKETS

Entidad `Ticket`. Tickets de la mesa de ayuda (usuarios y sistema) con etapa, prioridad y responsable.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **AssignedToUserId** | `nvarchar(50)` | Sí | FK › AUTHUSERS |
| **ReportedByUserId** | `nvarchar(50)` | Sí | FK › AUTHUSERS |
| **WarehouseId** | `int` | Sí | FK › WAREHOUSES |
| **Category** | `nvarchar(50)` | No |  |
| **CorrelationId** | `nvarchar(64)` | Sí |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **Description** | `nvarchar(4000)` | No |  |
| **ErrorFingerprint** | `nvarchar(64)` | Sí |  |
| **ErrorPath** | `nvarchar(300)` | Sí |  |
| **ExceptionType** | `nvarchar(200)` | Sí |  |
| **LastOccurredAtUtc** | `datetime2` | Sí |  |
| **OccurrenceCount** | `int` | No |  |
| **Priority** | `int` | No |  |
| **ResolutionNotes** | `nvarchar(2000)` | Sí |  |
| **ResolvedAtUtc** | `datetime2` | Sí |  |
| **RowVersion** | `rowversion` | No | RowVersion |
| **Source** | `int` | No |  |
| **Status** | `int` | No |  |
| **TicketCode** | `nvarchar(20)` | No |  |
| **Title** | `nvarchar(150)` | No |  |
| **TraceId** | `nvarchar(128)` | Sí |  |
| **UpdatedAtUtc** | `datetime2` | No |  |

*Índices:* (AssignedToUserId), (CorrelationId), (ReportedByUserId), único (TicketCode), (WarehouseId), (ErrorFingerprint, Status), (Status, Priority)

### VEHICLEHISTORY

Entidad `VehicleHistory`. Historial de cambios de estado de cada unidad.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **VehicleId** | `int` | No | FK › VEHICLES |
| **ChangeByUser** | `nvarchar(100)` | No |  |
| **ChangedAt** | `datetime2` | No |  |
| **NewValue** | `nvarchar(500)` | Sí |  |
| **OldValue** | `nvarchar(500)` | Sí |  |
| **PropertyName** | `nvarchar(100)` | No |  |
| **Reason** | `nvarchar(500)` | Sí |  |

*Índices:* (ChangedAt), (VehicleId)

### VEHICLEPOSITIONS

Entidad `VehiclePosition`. Lecturas GPS: coordenadas, rumbo, velocidad y origen.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `bigint` | No | PK |
| **VehicleId** | `int` | No | FK › VEHICLES |
| **AccuracyMeters** | `decimal(8,2)` | Sí |  |
| **DeviceId** | `nvarchar(100)` | Sí |  |
| **HeadingDegrees** | `decimal(5,2)` | Sí |  |
| **Latitude** | `decimal(9,6)` | No |  |
| **LoadId** | `int` | Sí |  |
| **Longitude** | `decimal(9,6)` | No |  |
| **ReceivedAtUtc** | `datetime2` | No |  |
| **RecordedAtUtc** | `datetime2` | No |  |
| **Source** | `nvarchar(30)` | No |  |
| **SpeedKmh** | `decimal(6,2)` | Sí |  |

*Índices:* (LoadId), (VehicleId, RecordedAtUtc)

### VEHICLES

Entidad `Vehicle`. Unidades de reparto: placas, capacidad, estado, almacén base y dispositivo GPS.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **WarehouseId** | `int` | Sí | FK › WAREHOUSES |
| **AvailabilityReason** | `nvarchar(500)` | Sí |  |
| **Brand** | `nvarchar(150)` | No |  |
| **Capacity** | `decimal(12,2)` | No |  |
| **CurrentLoadId** | `int` | Sí |  |
| **GpsDeviceId** | `nvarchar(100)` | Sí |  |
| **IsActive** | `bit` | No |  |
| **IsAvailable** | `bit` | No |  |
| **LicensePlate** | `nvarchar(50)` | No |  |
| **Model** | `nvarchar(150)` | No |  |
| **Name** | `nvarchar(150)` | No |  |
| **RowVersion** | `rowversion` | No | RowVersion |
| **UnavailableSinceUtc** | `datetime2` | Sí |  |

*Índices:* único (GpsDeviceId) filtro `[GpsDeviceId] IS NOT NULL`, (IsAvailable), (WarehouseId), (IsActive, IsAvailable)

### WAREHOUSES

Entidad `Warehouse`. Almacenes y sucursales con tipo, dirección, ciudad, estado, CP y coordenadas.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **MainWarehouseId** | `int` | Sí | FK › WAREHOUSES |
| **Address** | `nvarchar(500)` | No |  |
| **City** | `nvarchar(100)` | Sí |  |
| **Code** | `nvarchar(50)` | No |  |
| **Description** | `nvarchar(500)` | Sí |  |
| **InvoiceSerie** | `nvarchar(25)` | Sí |  |
| **IsActive** | `bit` | No |  |
| **Latitude** | `decimal(11,8)` | Sí |  |
| **Longitude** | `decimal(11,8)` | Sí |  |
| **Name** | `nvarchar(150)` | No |  |
| **PostalCode** | `nvarchar(10)` | Sí |  |
| **State** | `nvarchar(100)` | Sí |  |
| **Type** | `nvarchar(20)` | No |  |

*Índices:* único (Code), (MainWarehouseId)

### WAREHOUSESTOCKS

Entidad `WarehouseStock`. Existencia por material y almacén: en mano y reservada.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **MaterialId** | `int` | No | FK › MATERIALS |
| **WarehouseId** | `int` | No | FK › WAREHOUSES |
| **AverageUnitCost** | `decimal(18,4)` | No |  |
| **QuantityOnHand** | `decimal(18,3)` | No |  |
| **QuantityReserved** | `decimal(18,3)` | No |  |
| **RowVersion** | `rowversion` | No | RowVersion |
| **UpdatedAtUtc** | `datetime2` | No |  |

*Índices:* (MaterialId), único (WarehouseId, MaterialId)

### WarehouseTransferLines

Entidad `WarehouseTransferLine`. Partidas del traspaso.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **MaterialId** | `int` | Sí | FK › MATERIALS |
| **WarehouseTransferId** | `int` | No | FK › WarehouseTransfers |
| **Description** | `nvarchar(max)` | No |  |
| **PartNumber** | `nvarchar(max)` | No |  |
| **Quantity** | `decimal(18,3)` | No |  |

*Índices:* (MaterialId), (WarehouseTransferId)

### WarehouseTransfers

Entidad `WarehouseTransfer`. Traspasos entre almacenes con su ciclo de aprobación y recepción.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `int` | No | PK |
| **DeliveryOrderId** | `int` | Sí | FK › DELIVERYORDER |
| **ApprovedAtUtc** | `datetime2` | Sí |  |
| **ApprovedByUserId** | `nvarchar(100)` | Sí |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **DestinationWarehouseId** | `int` | No |  |
| **Folio** | `nvarchar(max)` | No |  |
| **ReceivedAtUtc** | `datetime2` | Sí |  |
| **ReceivedByUserId** | `nvarchar(max)` | Sí |  |
| **RequestedByUserId** | `nvarchar(max)` | No |  |
| **SourceWarehouseId** | `int` | No |  |
| **Status** | `int` | No |  |

*Índices:* (DeliveryOrderId), (Status)

### WORKFLOWNOTIFICATIONS

Entidad `WorkflowNotification`. Avisos de la campanita por usuario: pedido, etapa, lectura y descarte.

| Columna | Tipo | Nulo | Llave / notas |
|---|---|---|---|
| **Id** | `bigint` | No | PK |
| **RecipientUserId** | `nvarchar(50)` | No | FK › AUTHUSERS |
| **CompletedAtUtc** | `datetime2` | Sí |  |
| **CreatedAtUtc** | `datetime2` | No |  |
| **Department** | `nvarchar(50)` | Sí |  |
| **EntityId** | `int` | No |  |
| **EntityType** | `nvarchar(50)` | No |  |
| **IsCompleted** | `bit` | No |  |
| **IsRead** | `bit` | No |  |
| **Link** | `nvarchar(300)` | Sí |  |
| **Message** | `nvarchar(1000)` | No |  |
| **Module** | `nvarchar(50)` | No |  |
| **ReadAtUtc** | `datetime2` | Sí |  |
| **Title** | `nvarchar(200)` | No |  |

*Índices:* (EntityType, EntityId, IsCompleted), (RecipientUserId, IsRead, CreatedAtUtc)

## 2.14 API REST · Contratos de endpoints **[ACTUALIZADO · 1.0.1]**

186 endpoints en 44 controladores. Base `/api`, JSON, autenticación Bearer JWT. Las mutaciones de Administración y Dirección se rechazan con 403 `auth.read_only_role` aunque el acceso las liste, salvo las marcadas «modo consulta». Los controladores marcados **[NUEVO · 1.0.1]** pertenecen a los módulos de esta edición.

| GET | POST | PUT | PATCH | DELETE |
|---|---|---|---|---|
| 93 | 76 | 15 | 2 | 0 |

### Almacenes

`WarehousesController` · 5 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/warehouses` | Catálogo de almacenes para selectores. | Cualquier sesión |
| `GET` | `/api/warehouses/admin` | Listado administrativo con inactivos y uso actual. | IT, Administrador, Dirección, Inventario, Logística |
| `GET` | `/api/warehouses/{id:int}` | Ficha completa del almacén. | IT, Administrador, Dirección, Inventario, Logística |
| `POST` | `/api/warehouses` | Alta de almacén o sucursal. | IT, Inventario, Logística |
| `PUT` | `/api/warehouses/{id:int}` | Edición de almacén o sucursal. | IT, Inventario, Logística |

### Autenticación

`AuthController` · 5 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `POST` | `/api/auth/login` | Inicia sesión y devuelve un JWT de 30 minutos (límite de intentos por IP). | Público |
| `GET` | `/api/auth/me` | Datos del usuario actual y sucursal con la que opera. | Cualquier sesión |
| `POST` | `/api/auth/password-reset/request` | Solicita un enlace de nueva contraseña; responde siempre 202 con el mismo mensaje. | Público |
| `POST` | `/api/auth/password-reset/validate` | Confirma que el enlace sigue vigente. | Público |
| `POST` | `/api/auth/password-reset/confirm` | Fija la nueva contraseña y consume el token. | Público |

### Autorización de buró **[NUEVO · 1.0.1]**

`BureauConsentController` · 2 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/customer-directory/{customerId:int}/bureau-consent` | Autorización de buró vigente del cliente. | Política CreditEvaluation |
| `POST` | `/api/customer-directory/{customerId:int}/bureau-consent` | Registra la autorización explícita del cliente. | Política CreditEvaluation |

### Cargas

`LoadsController` · 5 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/loads` | Cargas con su unidad, chofer, pedidos y estatus. | IT, Administrador, Dirección, Logística, Supervisor, Almacén |
| `GET` | `/api/loads/drivers` | Choferes activos para asignar a una carga. | IT, Administrador, Dirección, Logística, Supervisor, Almacén |
| `GET` | `/api/loads/{id:int}/route` | Ruta de la carga: salida, paradas en orden y retorno. | IT, Administrador, Dirección, Logística, Supervisor, Almacén, Chofer |
| `POST` | `/api/loads/assign` | Asigna manualmente pedidos a una carga con almacén de retorno. | IT, Logística, Supervisor |
| `POST` | `/api/loads/{id:int}/return` | Registra la llegada de la unidad al almacén de retorno y la libera. | IT, Logística, Supervisor |

### Clientes

`CustomersController` · 1 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/customers` | Catálogo de clientes (consulta). | Administrador, Dirección, IT, Ventas, Logística, Compras |

### Compras

`PurchasesController` · 9 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/purchases` | Órdenes de compra recientes, filtrables por estatus. | IT, Administrador, Dirección, Compras, Inventario, Almacén |
| `GET` | `/api/purchases/{id:int}` | Detalle de una orden de compra. | IT, Administrador, Dirección, Compras, Inventario, Almacén |
| `POST` | `/api/purchases/{id:int}/approve` | Aprueba una orden pendiente. | IT, Compras |
| `POST` | `/api/purchases/{id:int}/receive` | Recibe material total o por líneas en el almacén destino. | IT, Almacén, Inventario |
| `POST` | `/api/purchases/requests` | Nueva solicitud de compra (SOL-…). | IT, Compras, Inventario |
| `PUT` | `/api/purchases/{id:int}/supplier` | Vincula o cambia el proveedor. | IT, Compras |
| `POST` | `/api/purchases/{id:int}/convert` | Convierte la solicitud en orden de compra (OC-…). | IT, Compras |
| `POST` | `/api/purchases/{id:int}/cancel` | Cancela una solicitud u orden sin mercancía recibida. | IT, Compras |
| `GET` | `/api/purchases/dashboard` | Tablero de compras. | IT, Administrador, Dirección, Compras, Inventario |

### Conciliación bancaria **[NUEVO · 1.0.1]**

`BankReconciliationController` · 7 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/accounting/bank/reconciliation` | Estado de la conciliación bancaria del periodo. | Política AccountingModule |
| `POST` | `/api/accounting/bank/statements` | Importa el CSV del estado de cuenta sin duplicar movimientos. | Política AccountingWrite |
| `POST` | `/api/accounting/bank/auto-match` | Conciliación automática por importe, fecha y referencia. | Política AccountingWrite |
| `POST` | `/api/accounting/bank/lines/{id:int}/match` | Concilia a mano un movimiento con uno o varios cobros. | Política AccountingWrite |
| `POST` | `/api/accounting/bank/lines/{id:int}/unmatch` | Deshace una conciliación. | Política AccountingWrite |
| `POST` | `/api/accounting/bank/lines/{id:int}/ignore` | Excluye un movimiento ajeno con motivo. | Política AccountingWrite |
| `POST` | `/api/accounting/bank/periods/close` | Cierra el periodo cuando todo está conciliado o excluido. | Política AccountingWrite |

### Consulta pública

`PublicOrdersController` · 1 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `POST` | `/api/public/orders/lookup` | Consulta pública del pedido por celular y folio (20/min por IP). | Público |

### Contabilidad y facturación **[NUEVO · 1.0.1]**

`AccountingController` · 22 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/accounting/catalogs` | Emisor, PAC (Sandbox o no), regímenes, usos de CFDI y motivos de cancelación. | Política FiscalDocuments |
| `GET` | `/api/accounting/invoices` | Monitor fiscal SAT paginado con conteo por estatus. | Política AccountingModule |
| `GET` | `/api/accounting/invoices/{id:int}` | Detalle del CFDI (base del detalle desplegable por fila). | Política FiscalDocuments |
| `GET` | `/api/accounting/invoices/{id:int}/xml` | XML timbrado o preliminar sin timbre. | Política FiscalDocuments |
| `GET` | `/api/accounting/invoices/{id:int}/pdf` | Representación impresa del CFDI. | Política FiscalDocuments |
| `POST` | `/api/accounting/invoices/{id:int}/stamp` | Timbrado inmediato con corrección opcional del receptor. | Política AccountingWrite |
| `POST` | `/api/accounting/invoices/{id:int}/cancel` | Cancelación con motivo SAT 01 a 04. | Política AccountingWrite |
| `GET` | `/api/accounting/receivables` | Cartera con semáforo, antigüedad y resumen. | Política FiscalDocuments |
| `GET` | `/api/accounting/receivables/{id:int}` | Cuenta por cobrar con parcialidades y REP. | Política FiscalDocuments |
| `POST` | `/api/accounting/receivables/{id:int}/payments` | Abono: entra al corte, genera póliza y (por omisión) el REP. | Política ReceivablesWrite |
| `POST` | `/api/accounting/receivables/payments/{creditPaymentId:int}/complement` | Emite el REP de un abono registrado sin él. | Política ReceivablesWrite |
| `POST` | `/api/accounting/credit/evaluations` | Evaluación de crédito con buró y capacidad de pago. | Política CreditEvaluation |
| `GET` | `/api/accounting/customers` | Clientes con perfil fiscal, saldo abierto, vencido y problemas fiscales. | Política FiscalDocuments |
| `GET` | `/api/accounting/customers/{id:int}` | Perfil fiscal y de crédito del cliente. | Política FiscalDocuments |
| `POST` | `/api/accounting/customers` | Alta del perfil fiscal del cliente. | Política AccountingWrite |
| `PUT` | `/api/accounting/customers/{id:int}` | Edición del perfil fiscal; los cambios de crédito quedan pendientes de validación. | Política AccountingWrite |
| `GET` | `/api/accounting/cash-cuts` | Cortes por sucursal y día con totales por instrumento. | Política AccountingModule |
| `POST` | `/api/accounting/cash-cuts/{id:int}/close` | Cierre del corte con arqueo y diferencia. | Política AccountingWrite |
| `GET` | `/api/accounting/entries` | Pólizas con detalle y cuadre. | Política AccountingModule |
| `GET` | `/api/accounting/reports/fiscal` | Reporte contable y fiscal (JSON). | Política AccountingModule |
| `GET` | `/api/accounting/reports/fiscal/export` | Descarga del reporte en PDF o Excel. | Política AccountingModule |
| `GET` | `/api/accounting/sales/{orderId:int}/ticket` | Ticket de venta (parcial en crédito) en PDF. | Política FiscalDocuments |

### Cotizaciones **[NUEVO · 1.0.1]**

`QuotesController` · 5 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/sales/quotes` | Cotizaciones con su estatus y el del CFDI de la venta. | Política SalesModule |
| `GET` | `/api/sales/quotes/{id:int}` | Detalle de la cotización. | Política SalesModule |
| `POST` | `/api/sales/quotes` | Nueva cotización COT-xxxxxx. | Política SalesModule |
| `POST` | `/api/sales/quotes/{id:int}/convert` | Convierte en venta con precios congelados; la venta timbra su CFDI. | Política SalesModule |
| `POST` | `/api/sales/quotes/{id:int}/cancel` | Cancela la cotización. | Política SalesModule |

### Datos muestra **[NUEVO · 1.0.1]**

`DemoDataController` · 1 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `POST` | `/api/dev/demo-data` | Datos muestra de Mérida (solo Development; IT y Dirección). · *modo consulta* | IT, Dirección |

### Devoluciones **[NUEVO · 1.0.1]**

`SalesReturnsController` · 3 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/sales/orders/{orderId:int}/returnable` | Partidas que aún se pueden devolver. | Política SalesReturns |
| `POST` | `/api/sales/orders/{orderId:int}/returns` | Devolución con nota de crédito E y reembolso. | Política SalesReturns |
| `GET` | `/api/sales/returns` | Devoluciones registradas. | Política SalesReturns |

### Diagnóstico

`DiagnosticsController` · 4 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `POST` | `/api/diagnostics/errors` | El navegador reporta un error (anónimo, con límite de frecuencia). | Público |
| `GET` | `/api/diagnostics/errors` | Bitácora de errores con filtros. | Política ItSupport |
| `GET` | `/api/diagnostics/audit` | Bitácora de auditoría por usuario, entidad, acción y periodo. | Política ItSupport |
| `GET` | `/api/diagnostics/audit/entity-types` | Entidades presentes en la bitácora (para filtros). | Política ItSupport |

### Diagnóstico de correo **[NUEVO · 1.0.1]**

`EmailDiagnosticsController` · 2 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/diagnostics/email` | Diagnóstico del correo de recuperación (solo IT). | IT |
| `POST` | `/api/diagnostics/email/test` | Envía un correo de prueba (limitado por IP). | IT |

### Directorio de clientes **[NUEVO · 1.0.1]**

`CustomerDirectoryController` · 6 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/customer-directory` | Catálogo de clientes con frecuencia y crédito. | Política CustomersRead |
| `GET` | `/api/customer-directory/{id:int}` | Ficha del cliente. | Política CustomersRead |
| `PUT` | `/api/customer-directory/{id:int}` | Edición del cliente. | Política CustomersWrite |
| `POST` | `/api/customer-directory/{id:int}/classification` | Reclasificación manual frecuente / no frecuente con motivo. | Política CustomersWrite |
| `POST` | `/api/customer-directory/{id:int}/bureau-report` | Buró en tiempo real con línea y plazo sugeridos. | Política CustomersWrite |
| `POST` | `/api/customer-directory/{id:int}/credit-line` | Solicita la línea: sin cambios se aplica; editada queda pendiente. | Política CustomersWrite |

### Entregas parciales

`PartialDeliveriesController` · 2 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/orders/{orderId:int}/partial-deliveries` | Entregas parciales del pedido. | Chofer, Supervisor, Logística, Administrador, Dirección, IT |
| `POST` | `/api/orders/{orderId:int}/partial-deliveries` | Registra una entrega parcial. | Chofer, Supervisor, Logística, Administrador, Dirección, IT |

### Evidencias de entrega

`DeliveryEvidenceController` · 3 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/orders/{orderId:int}/evidence` | Lista las evidencias fotográficas del pedido. | Chofer, Supervisor, Logística, Administrador, Dirección, IT, Ventas |
| `POST` | `/api/orders/{orderId:int}/evidence` | Sube una evidencia fotográfica de entrega. | Chofer, Supervisor, Logística, Administrador, Dirección, IT, Ventas |
| `GET` | `/api/orders/{orderId:int}/evidence/{evidenceId:int}/file` | Descarga el archivo de una evidencia. | Chofer, Supervisor, Logística, Administrador, Dirección, IT, Ventas |

### Existencias para Ventas **[NUEVO · 1.0.1]**

`SalesStockController` · 1 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/sales/stock` | Existencia, apartado y disponible del almacén seleccionado. | Política SalesModule |

### Flujo de trabajo

`WorkflowController` · 8 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/workflow/inbox` | Bandeja de tareas del departamento. | Cualquier sesión |
| `GET` | `/api/workflow/stages` | Catálogo de etapas, responsables y acciones. | Cualquier sesión |
| `GET` | `/api/workflow/orders/{id:int}` | Interfaz de trabajo del pedido: etapa, acciones e historial. | Cualquier sesión |
| `POST` | `/api/workflow/orders/{id:int}/claim` | Toma la tarea del pedido. | Cualquier sesión |
| `POST` | `/api/workflow/orders/{id:int}/release` | Libera la tarea tomada. | Cualquier sesión |
| `POST` | `/api/workflow/orders/bulk/options` | Destinos comunes para acciones en masa. | Política WorkflowBulkActions |
| `POST` | `/api/workflow/orders/bulk/transition` | Mueve varias órdenes al mismo estatus (todo o nada). | Política WorkflowBulkActions |
| `POST` | `/api/workflow/orders/{id:int}/actions/{actionCode}` | Ejecuta la acción de la etapa (avanzar, devolver, cancelar, entregar). | Cualquier sesión |

### Herramientas de inventario **[NUEVO · 1.0.1]**

`InventoryToolsController` · 3 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `POST` | `/api/materials/bulk-delete` | Baja masiva con vista previa y confirmación ELIMINAR. | Política MaterialCatalogWrite |
| `GET` | `/api/inventory/audit` | Auditoría de inventario con hallazgos. | Política InventoryAudit |
| `GET` | `/api/inventory/audit/export` | Exportación de la auditoría a Excel. | Política InventoryAudit |

### Importaciones

`ImportsController` · 3 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `POST` | `/api/imports/materials` | Importa el catálogo de materiales desde Excel o CSV (modo validar o importar). | Política MaterialCatalogWrite |
| `POST` | `/api/imports/price-lists` | Importa listas de precios desde Excel o CSV. | Política PriceListWrite |
| `GET` | `/api/imports/{kind}/template` | Descarga la plantilla de importación (.xlsx por omisión). | Cualquier sesión |

### Importación directa de materiales

`MaterialImportController` · 1 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `POST` | `/api/materials/import` | Importación directa de materiales (camino anterior, sin modo validar). | Política InventoryWrite |

### Insumos de oficina **[NUEVO · 1.0.1]**

`OfficeSuppliesController` · 5 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/office-supplies` | Insumos de oficina. | Política OfficeSuppliesRead |
| `POST` | `/api/office-supplies` | Alta de insumo. | Política OfficeSuppliesWrite |
| `PUT` | `/api/office-supplies/{id:int}` | Edición de insumo. | Política OfficeSuppliesWrite |
| `POST` | `/api/office-supplies/{id:int}/movements` | Entrada, salida a un área o ajuste. | Política OfficeSuppliesWrite |
| `GET` | `/api/office-supplies/{id:int}/movements` | Movimientos del insumo. | Política OfficeSuppliesRead |

### Integración MAS-Admin (heredada)

`MasAdminIntegrationController` · 1 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `POST` | `/api/integrations/mas-admin/orders` | Recepción de pedidos desde MAS-Admin (transitorio: DigiPac reemplazará a MAS-Admin). | IT, Logística, Ventas |

> **Decisión vigente:** DigiPac sustituye a MAS-Admin, por lo que no se definirá un contrato de integración con él. El endpoint se conserva solo como heredado; los pedidos que entran por ahí no pasan por la reserva de Ventas (Pendientes F-4).

### Inventario

`InventoryController` · 4 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/inventory/stocks` | Existencias por material y almacén. | Política InventoryRead |
| `GET` | `/api/inventory/dashboard` | Tablero de inventario: valor, alertas de reposición y movimientos. | Política InventoryRead |
| `GET` | `/api/inventory/kardex/{materialId:int}` | Kárdex del material con costo promedio. | Política InventoryRead |
| `POST` | `/api/inventory/adjustments` | Ajuste manual de existencia (aumento o disminución). | Política InventoryWrite |

### Listas de precios

`PriceListsController` · 5 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/price-lists` | Listas de precios (lectura para Ventas y modo consulta; escritura solo IT). | Política PriceListRead |
| `GET` | `/api/price-lists/{id:int}` | Detalle de una lista con sus escalas. | Política PriceListRead |
| `GET` | `/api/price-lists/quote` | Cotiza el precio aplicable por material, sucursal, cliente, fecha y cantidad. | Política PriceListRead |
| `POST` | `/api/price-lists` | Alta de lista de precios. | Política PriceListWrite |
| `PUT` | `/api/price-lists/{id:int}` | Edición completa de una lista (encabezado y partidas). | Política PriceListWrite |

### Líneas de crédito **[NUEVO · 1.0.1]**

`CreditLinesController` · 3 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/credit-lines` | Solicitudes de línea de crédito. | Política CustomersRead |
| `POST` | `/api/credit-lines/{id:int}/approve` | Autoriza la línea (Administración o Dirección). · *modo consulta* | Política CreditLineApproval |
| `POST` | `/api/credit-lines/{id:int}/reject` | Rechaza la línea con motivo. · *modo consulta* | Política CreditLineApproval |

### Materiales

`MaterialsController` · 5 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/materials` | Catálogo de materiales con filtros y paginación. | Política MaterialCatalogRead |
| `POST` | `/api/materials` | Alta de material. | Política MaterialCatalogWrite |
| `PUT` | `/api/materials/{id:int}` | Edición de material (concurrencia optimista). | Política MaterialCatalogWrite |
| `POST` | `/api/materials/{id:int}/obsolete` | Baja lógica: deja de venderse y comprarse; conserva existencias y kárdex. | Política MaterialCatalogWrite |
| `POST` | `/api/materials/{id:int}/reactivate` | Reincorpora un material obsoleto. | Política MaterialCatalogWrite |

### Mesa de ayuda

`TicketsController` · 8 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/tickets` | Tickets visibles para el usuario con conteos del tablero. | Cualquier sesión |
| `GET` | `/api/tickets/{id:int}` | Detalle de un ticket. | Cualquier sesión |
| `GET` | `/api/tickets/catalogs` | Catálogos de prioridad, estatus y categoría. | Cualquier sesión |
| `GET` | `/api/tickets/assignees` | Personal de IT y Administración asignable. | Política ItSupport |
| `POST` | `/api/tickets` | Crea un ticket de soporte. · *modo consulta* | Cualquier sesión |
| `PUT` | `/api/tickets/{id:int}/assignment` | Asigna el responsable del ticket. | Política ItSupportManage |
| `POST` | `/api/tickets/{id:int}/advance` | Avanza el ticket a la siguiente etapa. | Política ItSupportManage |
| `PUT` | `/api/tickets/{id:int}/status` | Cambio de estatus compatible (solo la etapa siguiente). | Política ItSupportManage |

### Notificaciones

`NotificationsController` · 4 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/notifications` | Avisos del usuario para la campanita. · *modo consulta* | Cualquier sesión |
| `POST` | `/api/notifications/{id:long}/read` | Marca un aviso como leído. · *modo consulta* | Cualquier sesión |
| `POST` | `/api/notifications/dismiss` | Descarta los avisos de una entidad ya abierta. · *modo consulta* | Cualquier sesión |
| `POST` | `/api/notifications/read-all` | Marca todos los avisos como leídos. · *modo consulta* | Cualquier sesión |

### Pedidos

`OrdersController` · 9 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/orders` | Listado de pedidos según rol y sucursal. | Administrador, Dirección, IT, Logística, Supervisor, Ventas, Inventario, Compras, Almacén |
| `GET` | `/api/orders/pending` | Pedidos pendientes por atender. | Administrador, Dirección, IT, Logística, Supervisor, Inventario, Compras, Almacén |
| `GET` | `/api/orders/logistics-board` | Tablero logístico: pendientes, en ruta, entregados e incidencias. | Política LogisticsBoard |
| `GET` | `/api/orders/history` | Historial de ventas finalizadas. | Política SalesHistory |
| `GET` | `/api/orders/{id:int}` | Detalle del pedido (recortado según el rol). | Administrador, IT, Logística, Dirección, Supervisor, Ventas, Inventario, Compras, Almacén, Chofer |
| `POST` | `/api/orders` | Alta de pedido de entrega. | IT, Logística, Supervisor, Ventas |
| `PUT` | `/api/orders/{id:int}` | Edición de datos del pedido. | IT, Logística, Supervisor, Ventas |
| `PATCH` | `/api/orders/{id:int}/estatus` | Cambio de estatus heredado; se valida contra el flujo por departamento. | Cualquier sesión |
| `GET` | `/api/orders/{id:int}/historial` | Historial de estatus del pedido. | IT, Administrador, Dirección, Logística, Supervisor |

### Planeación de rutas

`RouteController` · 2 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `POST` | `/api/route/plan` | Planeación automática de rutas y cargas del día. | Política CanPlanRoutes |
| `GET` | `/api/route/pending` | Pendientes de ruteo con zona y diagnóstico de coordenadas. | Política CanPlanRoutes |

### Proveedores

`SuppliersController` · 1 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/suppliers` | Catálogo de proveedores. | Administrador, Dirección, IT, Ventas, Compras, Inventario, Almacén |

### Reportes ejecutivos

`ReportsController` · 1 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/reports/{area}` | Reporte ejecutivo del área (it, sales, logistics, purchasing) para el periodo. | Cualquier sesión |

### Salud del sistema

`SystemHealthController` · 1 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/system/health` | Salud del sistema por componente. | Política ItSupport |

### Seguimiento

`TrackingController` · 1 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/tracking` | Pedidos en ruta para el seguimiento (el chofer ve solo los suyos). | IT, Administrador, Dirección, Logística, Supervisor, Chofer |

### Sucursales **[NUEVO · 1.0.1]**

`BranchesController` · 5 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/branches/context` | Sucursales a las que el usuario puede cambiar de contexto. | Cualquier sesión |
| `GET` | `/api/branches` | Sucursales con usuarios, ventas del día y cortes abiertos. | Política BranchManagement |
| `GET` | `/api/branches/{id:int}` | Ficha de la sucursal. | Política BranchManagement |
| `POST` | `/api/branches` | Alta de sucursal (rechaza coordenadas inválidas). · *modo consulta* | Política BranchManagement |
| `PUT` | `/api/branches/{id:int}` | Edición de sucursal (rechaza coordenadas inválidas). · *modo consulta* | Política BranchManagement |

### Telemetría GPS

`TelemetryController` · 4 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `POST` | `/api/telemetry/positions` | Recibe lecturas GPS (equipo con X-Telemetry-Key o chofer autenticado). | Público |
| `GET` | `/api/telemetry/latest` | Última posición de cada unidad. | IT, Administrador, Dirección, Logística, Supervisor, Chofer |
| `GET` | `/api/telemetry/vehicles/{vehicleId:int}/track` | Recorrido de una unidad. | IT, Administrador, Dirección, Logística, Supervisor, Chofer |
| `GET` | `/api/telemetry/status` | Estado de la telemetría por unidad. | IT, Administrador, Dirección, Logística, Supervisor, Chofer |

### Traspasos

`WarehouseTransfersController` · 4 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/transfers` | Traspasos recientes, filtrables por estatus. | IT, Administrador, Dirección, Inventario, Almacén |
| `GET` | `/api/transfers/{id:int}` | Detalle de un traspaso. | IT, Administrador, Dirección, Inventario, Almacén |
| `POST` | `/api/transfers/{id:int}/approve` | Aprueba un traspaso solicitado. | IT, Inventario |
| `POST` | `/api/transfers/{id:int}/receive` | Recibe el traspaso: salida del origen y entrada al destino. | IT, Administrador, Dirección, Inventario, Almacén |

### Trazabilidad

`AuditTrailController` · 1 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/audit/trail` | Trazabilidad de un registro: quién lo creó, última modificación y campos cambiados. | Cualquier sesión |

### Usuarios

`UsersController` · 9 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/users` | Listado de usuarios. | Política CanManageUsers |
| `GET` | `/api/users/{id}` | Detalle de un usuario. | Política CanManageUsers |
| `GET` | `/api/users/capabilities` | Qué puede hacer el usuario actual en el módulo. | Política CanManageUsers |
| `POST` | `/api/users` | Alta de usuario (solo IT). | Política CanCreateUsers |
| `PUT` | `/api/users/{id}/role` | Cambia el rol de un usuario (solo IT). | Política CanChangeUserRoles |
| `PUT` | `/api/users/{id}/email` | Registra o quita el correo de recuperación. | Política CanCreateUsers |
| `PUT` | `/api/users/{id}/warehouse` | Vincula al usuario con su sucursal. | Política CanCreateUsers |
| `POST` | `/api/users/{id}/password-reset-link` | Genera un enlace de restablecimiento. | Política CanResetPasswords |
| `PATCH` | `/api/users/{id}/status` | Activa o desactiva la cuenta (solo IT; protege la última cuenta IT). | Política CanChangeUserStatus |

### Vehículos

`VehiclesController` · 5 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/vehicles` | Listado de unidades. | Administrador, IT, Dirección, Logística, Supervisor |
| `GET` | `/api/vehicles/Available` | Unidades disponibles para ruta. | Administrador, IT, Dirección, Logística, Supervisor |
| `GET` | `/api/vehicles/{id:int}` | Detalle de una unidad con historial. | Administrador, IT, Dirección, Logística, Supervisor |
| `POST` | `/api/vehicles` | Alta de unidad. | IT, Logística |
| `PUT` | `/api/vehicles/{id:int}` | Edición de unidad. | IT, Logística |

### Ventas

`SalesController` · 7 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `POST` | `/api/sales/availability` | Disponibilidad por partida: local, otros almacenes y si es comprable. · *modo consulta* | Política SalesModule |
| `POST` | `/api/sales/orders` | Registra la venta multi-partida con surtido y pago. | Política SalesModule |
| `GET` | `/api/sales/orders/{id:int}` | Detalle de la venta: partidas, abonos y saldo. | Política SalesModule |
| `POST` | `/api/sales/orders/{id:int}/payments` | Registra un abono hasta liquidar. | Política SalesModule |
| `GET` | `/api/sales/analytics/top-materials` | Materiales más vendidos por volumen y monto. | Política SalesModule |
| `GET` | `/api/sales/analytics/heatmap` | Ventas por día de la semana y hora. | Política SalesModule |
| `GET` | `/api/sales/analytics/warehouses` | Comparativo por sucursal y candidatos a traspaso. | Política SalesModule |

### Zonas

`ZonesController` · 2 endpoint(s)

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| `GET` | `/api/zones` | Zonas logísticas de Mérida. | Cualquier sesión |
| `POST` | `/api/zones/quote` | Zona y cargo extra de una ubicación. · *modo consulta* | Cualquier sesión |

### Formato de error (ProblemDetails)

```json
{
  "status": 422,
  "title": "Regla de negocio",
  "message": "El abono excede el saldo pendiente.",
  "errorCode": "sales.overpayment",
  "traceId": "00-4f1c…-01",
  "correlationId": "c0a8e7d2…",
  "incidentTicket": null
}
```

En un 500 inesperado, `incidentTicket` trae el folio `TK-xxxxxx`.

### Códigos de error nuevos **[NUEVO · 1.0.1]**

| Código | HTTP | Cuándo |
|---|---|---|
| `sales.insufficient_stock` / `sales.insufficient_transfer_stock` | 409 | Sin existencia en el almacén ni para traspaso. |
| `cfdi.receiver_invalid` | 422 | RFC, régimen, uso o CP del receptor no válidos (antes de cobrar). |
| `credit.exceeds_approval` | 422 | El monto financiado excede lo aprobado; pide anticipo. |
| `payment.declined` | 422 | La pasarela rechazó la tarjeta. |
| `quote.already_converted` / `quote.expired` | 409 / 422 | Cotización ya convertida o vencida. |
| `credit_line.self_approval` | 422 | Quien solicita no puede autorizar. |
| `branch.invalid_coordinates` | 400 | `(0,0)`, fuera de la península o centro por defecto. |
| `auth.read_only_role` | 403 | Mutación de Administración o Dirección fuera de las excepciones. |

### Tiempo real · SignalR

Hub `/hubs/notifications` (WebSockets), publicado por Nginx en el mismo origen. Al conectar, el usuario se une a los grupos de su usuario y de su departamento. Eventos principales: aviso de tarea del flujo, cambios del tablero logístico y `vehiclePosition`. Los avisos se envían **después del commit** y quedan persistidos en `WORKFLOWNOTIFICATIONS` para la campanita.

## 2.15 Pruebas realizadas y resultados **[ACTUALIZADO · 1.0.1]**

| Indicador | Resultado |
|---|---|
| Pruebas de backend (xUnit) | **383 / 383** en verde |
| Pruebas de frontend (Vitest) | **206 / 206** en 38 archivos |
| Pasos E2E contra SQL Server 2022 | **33 / 33** |
| Compilación de producción (`ng build`) | Sin errores (solo el aviso de presupuesto CSS de Inventario, heredado) |
| Total automatizado | **589 pruebas** + 33 pasos E2E |

> Las cifras provienen de las ejecuciones registradas en `ValidacionYPruebas.md` §1, §8, §10 y §11 (19 y 20/11/2026).

### Estrategia de pruebas

| Nivel | Herramienta | Qué cubre |
|---|---|---|
| Unitarias y de servicio | xUnit + EF Core InMemory + TestHarness | Reglas de negocio, máquina de estados, optimizador, precios, gobernanza de roles, contabilidad y arranque. |
| Componentes de interfaz | Vitest + jsdom | Formularios, tableros, mapas, accesos, modo consulta, monitor fiscal y reportes. |
| Extremo a extremo de API **[NUEVO · 1.0.1]** | `e2e/run-accounting-e2e.ps1` + `accounting.e2e.mjs` | API real contra SQL Server 2022 en la base desechable `DIGIPAC_E2E` (migraciones al arranque, seed, correo en carpeta temporal). |
| Verificación manual | Navegador + `curl` | Compilaciones, identidad Digipac con Roboto Flex, PDF ejecutivo, salud HTTP de `:4200`. |

### Resultados de la ejecución de la 1.0.1 Beta (19/11/2026)

| Verificación | Comando | Resultado |
|---|---|---|
| Compilación de la solución .NET | `dotnet build Digipac.slnx` | 0 errores, 0 advertencias de código |
| Pruebas de backend | `dotnet test Digipac.Tests` (contenedor `mcr.microsoft.com/dotnet/sdk:10.0`) | **383 / 383**; `Api_version_comes_from_the_assembly` espera `1.0.1` |
| Pruebas de frontend | `ng test --watch=false` | **206 / 206** en 38 archivos |
| Compilación frontend de producción | `ng build --configuration production` | Aprobada |
| E2E | `Digipac/e2e/run-accounting-e2e.ps1` | **33 / 33** pasos |
| Imágenes | `docker compose build backend frontend` | `digipac-api:1.0.1` y `digipac-front:1.0.1`, levantadas con `up -d --no-deps` |
| Migraciones en `LOGAPI_CON` | Arranque de la API | De 25 a 28, todas aditivas, con respaldo previo |
| HTTP `http://localhost:4200` | `curl` | `/healthz`, `/dashboard`, `/branches`, login, `/api/branches`, `/api/accounting/invoices`, `/api/warehouses` → 200; sin `fail`/`crit` en los logs |
| Bundle | Búsqueda en el JS de producción | `appVersion:"1.0.1"`, `version-tag`, `invoices-table` y el aviso `REQUEST_DENIED` presentes |
| Google Maps en `:4200` | Navegador | Maps JavaScript carga sin `gm_authFailure`; la geocodificación responde `REQUEST_DENIED` (F-11) |

### Pruebas nuevas de la 1.0.1

| Archivo | Caso |
|---|---|
| `accounting-page.spec.ts` | El detalle del CFDI se abre en la fila siguiente al comprobante (`.detail-row`), no al final, y «Ocultar» lo cierra. |
| `maps-logistics.spec.ts` | Combina los resultados de Google (domicilio en vez de *plus code*, más CP, estado y país); mover el pin reemplaza toda la dirección y sin dirección conserva la capturada; detecta `REQUEST_DENIED`. |
| `dashboard.spec.ts` | `versionLabel('1.0.1')` → `v1.0.1 Beta`. |

### Pasos E2E contra SQL Server **[NUEVO · 1.0.1]**

| Paso | Verifica |
|---|---|
| A0 | 6 ventas simultáneas del mismo material: todas 201 y un solo corte de caja abierto. |
| A1 | Disponibilidad local vs otras sucursales; sin stock 409; traspaso generado. |
| A2 | Cancelar libera la reserva; el monitor marca el CFDI «pedido cancelado». |
| B1–B3 | PUE con formas 04, 28, 03, 05 y 01; XML con `TimbreFiscalDigital` y PDF; pasarela rechazada (422) y aprobada. |
| C1–C5 | Clientes fiscales; $100,000 vs $90,000 → Limitado (422); score bajo → Rechazado; PPD con anticipo, CxC y REP 2.0. |
| C1b | Crédito del perfil fiscal → Pendiente; IT no autoriza (403); Dirección sí autoriza. |
| D1–D4 | Monitor y cancelación; corte por método y arqueo; pólizas cuadradas; reporte de 6 secciones PDF/XLSX. |
| E1 | Alcance por rol: Ventas 403 en monitor y en ventas de otra sucursal; Contabilidad 200 en monitor y 403 al vender. |
| F1 | Cotización con precio congelado → venta con CFDI PUE y tarjeta `************1234`; segunda conversión 409. |
| F2 | Buró en tiempo real 720 → verde, 520 → rojo; solicitud manual → Pendiente; Dirección rechaza con motivo. |
| F3 | Baja masiva con `ELIMINAR`, auditoría con Excel, insumo con entrada, salida y alerta. |
| G1 | Tres pedidos a «Pendiente de ruteo» y plan con secuencia 1…n y regreso. |
| H1 | Sucursales: serie repetida 409, aislamiento del cajero, `X-Branch-Context` ajeno 403 e inexistente 400. |
| H2 | Devolución parcial y total con CFDI E `TipoRelacion="01"`, reembolso y tercera devolución 422. |
| H3 | Clave de idempotencia SHA-256; 3 reintentos simultáneos 409 con el mismo UUID. |
| H4 | Conciliación por importe y autorización; reimportar no duplica; el mes en curso no se cierra. |
| H5 | Zona automática dentro y fuera de Mérida con su cargo. |
| H6 | Recuperación de contraseña con correo en mayúsculas y token de un solo uso. |
| I1 | Datos muestra idempotentes; Ventas 403. |
| I2 | Cuatro pedidos del norte en una sola carga, orden óptimo contra los 24 posibles, sin el pedido del sur. |
| I3 | Sucursal con las coordenadas exactas del pin; `(0,0)` y centro por defecto → 400. |
| I4 | Diagnóstico de correo sin exponer la contraseña; correo de prueba en `.eml`; Dirección 403. |

### Verificación del entorno de demostración (20/11/2026) **[NUEVO · 1.0.1]**

| Verificación | Resultado |
|---|---|
| Siembra `seed_demo.py` por la API real | Con las mismas validaciones de negocio que en operación. |
| Usuarios `.demo@digipac.local` | Los seis inician sesión. |
| Crédito al límite `DEMO-LIM` | Línea de $80,000 con saldo de $69,078 (86 %); venta de $15,000 → «Limitada» hasta $10,922. |
| Monitor fiscal SAT | 16 timbrados, 2 con error `PAC_UNAVAILABLE` (A-18, A-19) y 1 cancelado (A-12, motivo 02). |
| Rutas | Carga #5 asignada (YUC-DEMO-03, `chofer.demo`), #3 y #4 en tránsito, VENTA-000014 y 000015 pendientes. |
| Idempotencia | Una segunda corrida no creó nada. |
| Reversión | `reset_demo.ps1 -To lista` restaura `DIGIPAC_PRUEBA_demo_lista_20261120.bak`. |
| Aislamiento | `LOGAPI_CON` con 0 clientes y 0 usuarios de demo; producción no se reinició. |

### Backend · métodos de prueba por clase

| Clase | Métodos | Resultado | Qué cubre |
|---|---|---|---|
| **AccountingModuleTests** **[NUEVO · 1.0.1]** | 26 | Aprobada | Contabilidad: stock y traspaso, crédito $90k vs $100k, PPD + CxC + REP, PUE con 5 formas de pago, corte, PAC Sandbox, IEPS, validación SAT, reintento, cancelación 03, reporte y alcance global. |
| **ItModuleTests** | 21 | Aprobada | Mesa de ayuda: tickets, etapas, prioridades, asignación y salud del sistema. |
| **InventoryPurchasingTests** | 18 | Aprobada | Compras: solicitud, aprobación, recepción parcial y total, kárdex y costo promedio. |
| **WorkflowStateMachineTests** | 17 | Aprobada | Máquina de estados del pedido, responsable por etapa y acciones en masa solo para IT. |
| **RoleGovernanceTests** | 15 | Aprobada | Gobernanza de 4 niveles: filtro de solo lectura, recorte de importes y costos, Almacén en surtido y compras, chofer con su carga. |
| **SecurityAndNotificationsTests** | 15 | Aprobada | Matriz de políticas, IT con todas, escritura exclusiva de IT, solo IT administra cuentas y notificaciones por departamento. |
| **CommercialModuleTests** **[NUEVO · 1.0.1]** | 12 | Aprobada | Cotizaciones, conversión, sugerencia y autorización de crédito, frecuencia, enmascarado de tarjeta, baja masiva, auditoría e insumos. |
| **SalesModuleTests** | 12 | Aprobada | Venta multi-partida, surtido (reserva, traspaso, compra), pagos, abonos y portal público. |
| **DatabaseInitializerTests** | 11 | Aprobada | Auto-migración y siembra idempotente del usuario IT inicial. |
| **IncidentsAndSeedTests** | 11 | Aprobada | Incidentes automáticos por error 500 y datos semilla. |
| **ExecutiveReportTests** | 9 | Aprobada | Periodo por omisión y comparativo; métricas por área; N/D sin inventar datos; rangos inválidos. |
| **LogisticsMapsAndDemoTests** **[NUEVO · 1.0.1]** | 9 | Aprobada | Zonas de Mérida, coordenadas inválidas, ruta eficiente, carga Norte óptima, regeocodificación, sucursal con pin y datos muestra. |
| **OperationsModuleTests** **[NUEVO · 1.0.1]** | 9 | Aprobada | Sucursales y aislamiento, devoluciones con nota de crédito, idempotencia del timbrado y conciliación. |
| **PriceResolutionTests** | 9 | Aprobada | Resolución de precio por lista, cliente, almacén, temporada y escala. |
| **RouteOptimizerTests** | 9 | Aprobada | Armado de cargas, prioridad y orden de paradas (vecino más cercano y 2-opt). |
| **ForwardedHeadersTests** **[NUEVO · 1.0.1]** | 6 | Aprobada | IP real del cliente detrás de Nginx; encabezados falsificados ignorados. |
| **OrderConcurrencyTests** | 6 | Aprobada | Concurrencia optimista con RowVersion. |
| **DiagnosticsAndAuditTests** | 5 | Aprobada | Bitácora de errores y auditoría. |
| **LoadLifecycleTests** | 5 | Aprobada | Ciclo de la carga y retorno obligatorio de la unidad. |
| **MeridaZoningTests** | 5 | Aprobada | Zonas de entrega, sectores y cargo fuera de Mérida. |
| **WarehouseScopeTests** | 5 | Aprobada | Vista por sucursal frente a vista global. |
| **InventoryFulfillmentTests** | 4 | Aprobada | Salida de inventario al entregar (total o proporcional). |
| **XlsxTemplateTests** | 4 | Aprobada | Plantillas Excel de importación. |
| **LogisticsBoardTests** | 3 | Aprobada | Clasificación del tablero logístico por chips. |

Inventario estático: 246 métodos (Fact y Theory) que se ejecutan como 383 casos.

### Frontend · pruebas por archivo

| Archivo | Pruebas | Qué cubre |
|---|---|---|
| `core/security/access.spec.ts` | 13 | Matriz de 4 niveles por rol en el frontend, incluido Contabilidad. |
| `shared/reports/report-pdf.spec.ts` | 13 | Reportes en diapositivas: formatos, tendencias, gráficas desde tablas, tipografía, auditoría. |
| `shared/maps-logistics.spec.ts` **[NUEVO · 1.0.1]** | 11 | Coordenadas, pines separados, `routeWaypoints`, pendientes por zona, `LocationPicker`, `mergeGeocoderResults`, reemplazo de la dirección y `REQUEST_DENIED`. |
| `features/sales/pages/sales-page/sales-page.spec.ts` | 10 | Captura de venta, instrumentos de pago y crédito. |
| `shared/operations.spec.ts` **[NUEVO · 1.0.1]** | 9 | Sucursales, devoluciones, conciliación y diagnóstico de correo. |
| `features/warehouses/warehouses-page.spec.ts` | 8 | Alta y edición de almacenes; sin botones para Administración y Dirección. |
| `shared/commercial-helpers.spec.ts` **[NUEVO · 1.0.1]** | 8 | Cotizaciones, frecuencia, tacómetro de buró y enmascarado de tarjeta. |
| `core/services/accounting.spec.ts` **[NUEVO · 1.0.1]** | 7 | Servicio de contabilidad: monitor, CxC, corte, pólizas y reporte. |
| `features/accounting/accounting-page.spec.ts` **[NUEVO · 1.0.1]** | 6 | Monitor fiscal SAT: detalle del CFDI en la fila siguiente (`.detail-row`) y «Ocultar». |
| `shared/fleet-cluster.spec.ts` | 6 | Agrupación de flota en el mapa; `dispose()` sin fallar cuando Google rechaza la llave. |
| `core/services/error-reporter.spec.ts` | 5 | Reporte de errores del navegador. |
| `features/auth/pages/password-recovery/password-recovery.spec.ts` | 5 | Recuperación de contraseña. |
| `features/it/it-board.spec.ts` | 5 | Tablero de IT. |
| `features/logistics/logistics-board-page.spec.ts` | 5 | Tablero logístico. |
| `features/sales-dashboard/sales-dashboard-page.spec.ts` | 5 | Dashboard de ventas. |
| `features/support/support-page.spec.ts` | 5 | Soporte técnico. |
| `shared/import-dialog/import-dialog.spec.ts` | 5 | Diálogo de importación. |
| `shared/pager/pager.spec.ts` | 5 | Paginación. |
| `shared/road-route.spec.ts` | 5 | Trazado de rutas sobre calles. |
| `shared/stock-level.spec.ts` | 5 | Nivel de existencia. |
| `core/errors/app-error.spec.ts` | 4 | Traducción de errores de la API. |
| `core/interceptors/read-only.interceptor.spec.ts` | 4 | El navegador bloquea las mutaciones de Administración y Dirección, salvo las excepciones documentadas. |
| `core/services/places-autocomplete.spec.ts` | 4 | Autocompletado de direcciones. |
| `core/services/realtime-hub.spec.ts` **[NUEVO · 1.0.1]** | 4 | Conexión SignalR y reconexión. |
| `features/auth/pages/login-page/login-page.spec.ts` | 4 | Inicio de sesión y consulta pública. |
| `features/inventory/pages/inventory-page/inventory-page.spec.ts` | 4 | Catálogo de inventario. |
| `features/it/it-page.spec.ts` | 4 | Módulo de IT. |
| `features/purchases/pages/purchases-page/purchases-page.spec.ts` | 4 | Compras. |
| `shared/audit-trail/audit-trail.spec.ts` | 4 | Tarjeta de trazabilidad. |
| `app.spec.ts` | 3 | Arranque de la aplicación. |
| `core/services/google-maps-loader.spec.ts` **[NUEVO · 1.0.1]** | 3 | Carga de Google Maps y aviso del dominio a autorizar. |
| `core/services/it-support.spec.ts` | 3 | Servicio de mesa de ayuda. |
| `core/services/loading.spec.ts` | 3 | Indicador de carga. |
| `features/dashboard/dashboard.spec.ts` | 3 | Panel principal; `versionLabel('1.0.1')` → `v1.0.1 Beta`. |
| `features/orders-panel/orders-panel-page.spec.ts` | 3 | Panel de órdenes. |
| `features/sales-history/sales-history-page.spec.ts` | 3 | Historial de ventas (pestaña de Ventas). |
| `shared/map-motion.spec.ts` | 3 | Animación de unidades en el mapa. |
| `core/routing/digipac-title-strategy.spec.ts` | 2 | Títulos de pestaña. |

Inventario estático: 203 bloques `it` en 38 archivos que se ejecutan como 206 pruebas (incluye casos parametrizados).

### Lo que todavía no cubren las pruebas **[ACTUALIZADO · 1.0.1]**

- Recorrido visual en navegador con sesión iniciada (demo de 18 pasos, mapas y pin de `/branches`): requiere habilitar Geocoding API (E-1, M-4, F-11).
- Google real (Routes, Directions, Geocoding y Places New): las pruebas simulan a Google y la E2E ordena en línea recta.
- Envío real por Gmail o SMTP corporativo (M-3).
- Acceso a la demo desde otra computadora de la red (E-2).
- PAC, buró y pasarela reales (C-1, C-5, C-6).

## 2.16 Despliegue y configuración **[ACTUALIZADO · 1.0.1]**

Guía rápida para levantar DigiPac, operar los dos entornos locales y preparar producción.

### 2.16.1 Requisitos y comandos de desarrollo

| Requisito | Detalle |
|---|---|
| Desarrollo | .NET SDK 10, SQL Server (LocalDB o contenedor), Node.js con npm, Angular CLI 21. |
| Contenedores **[NUEVO · 1.0.1]** | Docker Desktop con Docker Compose; red `digipac-net`. |
| Hosting de producción | Proxy inverso (Nginx o IIS) con HTTPS y WebSockets para SignalR. |
| Google | Llave de navegador y llave de servidor (2.16.5). |

```bash
# 1. Configuración (archivos reales fuera de git)
cp Digipac/appsettings.Example.json Digipac/appsettings.json
cp Digipac-Front/src/environments/environment.example.ts Digipac-Front/src/environments/environment.ts
cp .env.example .env            # Docker: MSSQL_SA_PASSWORD, JWT_SIGNING_KEY, BOOTSTRAP_ADMIN_PASSWORD, llaves de Google, SMTP_*

# 2. Base de datos: la API migra y siembra sola al arrancar (DatabaseInitializer.cs)
export Auth__BootstrapUser__Password='<contraseña segura>'   # usuario IT inicial: it@digipac.com

# 3. Backend y frontend en desarrollo
dotnet build Digipac.slnx && dotnet test Digipac.Tests && dotnet run --project Digipac
cd Digipac-Front && npm ci && npm start      # http://localhost:4200
npx ng test --watch=false && npx ng build --configuration production
```

> **Smart App Control (`0x800711C7`):** en la máquina de desarrollo bloquea `Digipac.dll` en `dotnet run`, `dotnet test` y `dotnet ef`. No apagarlo: las pruebas y `dotnet ef` se ejecutan en Docker (`Digipac/ef-docker.ps1` y el SDK `mcr.microsoft.com/dotnet/sdk:10.0`); en LocalDB las migraciones se aplican como script idempotente con `sqlcmd -I` (Pendientes Q-5).

### 2.16.2 Arranque autónomo

1. **Migraciones.** `Database.MigrateAsync()` crea la base si no existe y aplica solo las pendientes, con candado para varias réplicas.
2. **Reintentos.** Si SQL Server aún no acepta conexiones, espera exponencial de 2 s a 30 s hasta 10 intentos; un error de migración detiene el arranque.
3. **Catálogo de materiales.** Se importa solo si la tabla está vacía.
4. **Usuario IT inicial.** `it@digipac.com` solo si no hay ninguna cuenta IT activa; nunca cambia contraseñas, no reactiva ni duplica.
5. **Datos de demostración.** Solo con `Database:SeedSampleData = true` (desarrollo).

> La contraseña por omisión del usuario IT inicial (`Digipac#Inicio2026`) es pública: defínela con `Auth__BootstrapUser__Password` antes del primer arranque o cámbiala en el primer inicio de sesión. Los roles no se siembran: son constantes de `Security/AppRoles.cs` (ahora 11, con `Accounting`).

### 2.16.3 Entornos y puertos **[NUEVO · 1.0.1]**

```mermaid
flowchart LR
  subgraph PROD["Producción local · http://localhost:4200"]
    FE1["digipac-frontend<br/>digipac-front:1.0.1 (Nginx)"] --> BE1["digipac-backend<br/>digipac-api:1.0.1"]
  end
  subgraph DEMO["Demostración / pruebas · http://localhost:4280 y http://127.0.0.1:4280"]
    FE2["digipac-front-prueba<br/>digipac-prueba.conf"] --> BE2["digipac-api-prueba<br/>PAC Sandbox · DemoData"]
  end
  SQL[("digipac-sqlserver<br/>127.0.0.1:14333")]
  BE1 --> DB1[("LOGAPI_CON")]
  BE2 --> DB2[("DIGIPAC_PRUEBA")]
  DB1 -.- SQL
  DB2 -.- SQL
  E2E[("DIGIPAC_E2E<br/>desechable")] -.- SQL
```

|  | Producción local | Demostración / pruebas |
|---|---|---|
| URL | **http://localhost:4200** | **http://localhost:4280** o **http://127.0.0.1:4280** |
| Publicación del puerto | `0.0.0.0:4200` (`"4200:80"` en `docker-compose.yml`) | `127.0.0.1:4280` (solo este equipo) |
| Frontend (Nginx) | `digipac-frontend` (`digipac-front:1.0.1`) | `digipac-front-prueba` (`digipac-front:1.0.1` con `e2e/demo/digipac-prueba.conf`) |
| API | `digipac-backend` (`digipac-api:1.0.1`, 8080 solo dentro de `digipac-net`) | `digipac-api-prueba` (`digipac-api:1.0.1`) |
| Base de datos | `LOGAPI_CON` | `DIGIPAC_PRUEBA` |
| Cómo se levanta | `docker compose up -d --no-deps backend frontend` | `Digipac\e2e\demo\prueba_stack.ps1 up` |
| Configuración | `.env` de la raíz vía `docker-compose.yml` | `.env` de la raíz con base fija `DIGIPAC_PRUEBA`, PAC Sandbox, `DemoData__Enabled=true`, `Cfdi__BackgroundStamping=false` y sin `SMTP_*` |

- **SQL Server compartido:** `digipac-sqlserver`, publicado solo en `127.0.0.1:14333`, atiende a los dos entornos. Los scripts de demo nunca lo reinician; `reset_demo.ps1` restaura únicamente `DIGIPAC_PRUEBA`.
- **`DIGIPAC_E2E`:** base desechable de `e2e/run-accounting-e2e.ps1`; se crea y se borra en cada corrida y no forma parte de la demo.
- **Mismo origen:** el frontend llama a `/api` y `/hubs` a través del Nginx de cada entorno; no hace falta CORS adicional al abrir la app por IP o por `127.0.0.1`.
- **`.env.example`:** todavía trae `PUBLIC_URL=http://localhost:8080` y `FRONTEND_PORT=8080`; el `.env` vigente usa `http://localhost:4200` (Pendientes E-3).

### 2.16.4 Entorno de demostración y red local **[NUEVO · 1.0.1]**

| Archivo (`Digipac/e2e/demo/`) | Qué hace |
|---|---|
| `prueba_stack.ps1 up \\| down` | Crea, recrea o elimina **solo** `digipac-api-prueba` y `digipac-front-prueba`. `up -PacOutage` simula una caída del PAC para sembrar CFDI con error. |
| `seed_demo.py [paso…]` | Siembra por la API real (usuarios, sucursales, unidad, clientes, crédito al límite, cancelación de CFDI, cotizaciones y rutas del Poniente). Idempotente; guarda los ids en `demo_state.json`. Solo acepta URLs `:4280`. |
| `reset_demo.ps1 -To lista \\| pre [-KeepStopped]` | Detiene la demo, restaura `DIGIPAC_PRUEBA` desde `DIGIPAC_PRUEBA_demo_lista_20261120.bak` (`lista`) o `…_pre_demo_20261120.bak` (`pre`) y la vuelve a levantar. |
| `digipac-prueba.conf` | Nginx del frontend de demo (proxy a `digipac-api-prueba:8080`). |
| `GuionDemo.md` | Recorrido de 18 pasos de la venta al cierre (resumen en 1.16). |

Antes de cada ensayo: `.\reset_demo.ps1 -To lista`. Usuarios `direccion`, `contabilidad`, `ventas`, `logistica`, `almacen` y `chofer` `.demo@digipac.local`, contraseña `Demo#Digipac2026`; existen **solo** en `DIGIPAC_PRUEBA`.

**Abrir el puerto 4280 en la red local.** `prueba_stack.ps1` publica la demo solo en `127.0.0.1:4280`. Para que otra computadora la abra en `http://<IP-de-este-equipo>:4280`, recrea **solo** el frontend de demo en todas las interfaces (la API de demo y producción no se tocan). Desde `Digipac\e2e\demo`:

```powershell
docker rm -f digipac-front-prueba
docker run -d --name digipac-front-prueba --network digipac-net -p 0.0.0.0:4280:80 `
  -v "${PWD}\digipac-prueba.conf:/etc/nginx/conf.d/digipac.conf:ro" digipac-front:1.0.1

# Una sola vez, en PowerShell como administrador y solo para redes privadas:
New-NetFirewallRule -DisplayName 'Digipac demo 4280' -Direction Inbound -Protocol TCP -LocalPort 4280 -Action Allow -Profile Private
ipconfig   # la IPv4 del adaptador de la oficina es la que se comparte
```

- **Google Maps:** agrega `http://<IP-de-este-equipo>:4280/*` a la llave del navegador; si falta, en otras computadoras el mapa queda gris (`RefererNotAllowedMapError`).
- **Recuperación de contraseña:** los enlaces siguen apuntando a `http://localhost:4280`; la demo no envía correos.
- **Seguridad:** comparte el puerto solo en la red interna de confianza y durante la demo. **Nunca publiques `14333`** (SQL Server).
- **Volver a solo este equipo:** `.\prueba_stack.ps1 up`; cerrar el firewall con `Remove-NetFirewallRule -DisplayName 'Digipac demo 4280'`.
- **Producción:** ya se publica en `0.0.0.0:4200`; desde otra computadora requiere la misma regla en el puerto 4200 y el origen `http://<IP>:4200/*` en la llave.
- **Sin verificar:** el acceso desde otra computadora no se ha probado (Pendientes E-2).

### 2.16.5 Google Cloud · Maps y Geocoding **[NUEVO · 1.0.1]**

| Llave | Dónde se configura | APIs habilitadas |
|---|---|---|
| Navegador (`GOOGLE_MAPS_BROWSER_KEY`, `googleMapsApiKey`) | Google Cloud Console; pública por diseño, protegida por restricciones | **Maps JavaScript API**, **Geocoding API**, **Places API (New)** y **Directions API** |
| Servidor (`GOOGLE_MAPS_SERVER_KEY`, `GoogleMaps:ApiKey`) | `.env` / variable `GoogleMaps__ApiKey` | **Routes API** (computeRoutes y computeRouteMatrix) y **Geocoding API**; restringida por la IP pública del servidor Docker |

**Paso 1 · Restricciones de sitios web** (APIs y servicios → Credenciales → llave del navegador → Restricciones de aplicaciones → Sitios web):

| Origen | Uso |
|---|---|
| `http://localhost:4200/*` | Producción local (Docker Compose) y `ng serve` |
| `http://localhost:4280/*` | Demostración/pruebas (`DIGIPAC_PRUEBA`) |
| `http://127.0.0.1:4280/*` | La misma demo abierta por IP; para Google son orígenes distintos |
| `http://<IP-de-la-PC>:4280/*` (opcional) | Demo compartida en la red de la oficina |
| `https://<dominio-de-producción>/*` | Servidor definitivo |

**Paso 2 · Habilitar Geocoding API** (sin ella el pin responde `REQUEST_DENIED`):

1. **APIs y servicios → Biblioteca → Geocoding API → Habilitar**, en el mismo proyecto de la llave.
2. **Credenciales → llave del navegador → Restricciones de API:** marca Geocoding API junto con Maps JavaScript, Places (New) y Directions; guarda.
3. Espera unos minutos (no requiere recompilar) y recarga `/branches` con Ctrl+F5. Al mover el pin deben llenarse dirección, ciudad, **estado** y CP, y el aviso `REQUEST_DENIED` debe desaparecer.

Si falta un origen, Google responde `RefererNotAllowedMapError` y `/tracking` muestra el origen exacto que hay que agregar.

### 2.16.6 Correo SMTP (recuperación de contraseña) **[NUEVO · 1.0.1]**

1. Edita `SMTP_HOST`, `SMTP_PORT`, `SMTP_ENABLE_SSL`, `SMTP_USER`, `SMTP_PASSWORD` y `SMTP_FROM` en el `.env` de la raíz (compose los pasa como `Email__Smtp__*`). Para Gmail usa una contraseña de aplicación, puerto 587 con STARTTLS.
2. Desde la raíz, recrea **solo** el backend: `docker compose up -d --force-recreate --no-deps backend`. Un `docker restart` conserva las variables anteriores; `--no-deps` deja intactos `digipac-sqlserver` y `digipac-frontend`.
3. Comprueba con `docker logs digipac-backend` la línea `SMTP smtp.gmail.com:587 (STARTTLS/SSL sí, usuario t***@gmail.com)` sin errores.
4. En **IT → Diagnóstico**, pulsa **«Enviar correo de prueba»**.

> **Estado 1.0.1:** el SMTP de Gmail ya se aplicó en `digipac-backend` y la configuración cargó sin errores; **falta enviar el correo de prueba** (Pendientes M-3). `PUBLIC_URL=http://localhost:4200` en el `.env` para que los enlaces de recuperación apunten al puerto correcto.

### 2.16.7 Despliegue de la 1.0.1 en Docker, respaldo y reversión **[NUEVO · 1.0.1]**

**1 · Respaldo de `LOGAPI_CON` antes de migrar** (dentro de `digipac-sqlserver`, volumen `digipac-sqlserver-data`):

```sql
BACKUP DATABASE [LOGAPI_CON] TO DISK = N'/var/opt/mssql/backup/LOGAPI_CON_pre_1.0.1_20261119.bak' WITH COPY_ONLY, INIT, CHECKSUM;
```

**2 · Construir y levantar** (desde la raíz; `--no-deps` evita recrear o reiniciar `digipac-sqlserver`):

```powershell
docker compose build backend frontend
docker compose up -d --no-deps backend frontend
```

La API aplica al arrancar las migraciones pendientes (`20261117012008`, `20261117192609` y `20261119014513`); ninguna borra datos. Imágenes retiradas: `digipac-api:1.0.0`, `digipac-front:1.0.0`, `digipac-api:prueba` y `digipac-front:prueba`.

**3 · Dónde se fija la versión:**

| Capa | Archivo | Valor |
|---|---|---|
| API (.NET) | `Digipac/Digipac.csproj` → `<Version>` | `1.0.1` (la reporta `ErrorLogService.ApiVersion`) |
| Frontend | `package.json`, `environment*.ts` (`appVersion`) | `1.0.1` |
| Imagen del frontend | `Digipac-Front/Dockerfile` → `ARG APP_VERSION` | `1.0.1` (genera `environment.ts` en el build) |
| Docker Compose | `docker-compose.yml` (`APP_VERSION:-1.0.1`), `.env` → `APP_VERSION` | etiquetas `digipac-api:1.0.1` y `digipac-front:1.0.1` |
| Canal | `features/dashboard/dashboard.ts` → `RELEASE_CHANNEL` | `Beta` (al pasar a estable se deja vacía) |

**4 · Volver a la 1.0.0:** desde el commit `5828376`, `APP_VERSION=1.0.0 docker compose build backend frontend` y `docker compose up -d --no-deps backend frontend`. Si hace falta restaurar el esquema, usa el `.bak` anterior **con la API detenida**.

### 2.16.8 IP real del cliente detrás del proxy

`app.UseForwardedHeaders()` se ejecuta antes que cualquier otro middleware: lee `X-Forwarded-For` y `X-Forwarded-Proto` **solo** si la petición viene de loopback o de `ForwardedHeaders:KnownNetworks` (en compose, `DIGIPAC_SUBNET`, 172.30.10.0/24), con `ForwardLimit = 1`. Un `X-Forwarded-For` falsificado se ignora y una red mal escrita detiene el arranque. Con otro proxy delante (balanceador, Cloudflare) hay que configurar `real_ip_header`/`set_real_ip_from` en Nginx.

### 2.16.9 Parámetros de configuración **[ACTUALIZADO · 1.0.1]**

| Clave | Uso | Obligatorio |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | Cadena de conexión a SQL Server. | Sí |
| `Auth:Jwt:SigningKey / Issuer / Audience` | Firma y validación del JWT (32 bytes aleatorios o más). | Sí |
| `Cors:AllowedOrigins` | Dominios del frontend autorizados (sin comodines). | Sí |
| `Auth:BootstrapUser:Username / Email / Password` | Usuario IT inicial (por omisión it@digipac.com); definir la contraseña antes del primer arranque. | Sí |
| `Database:ApplyMigrationsOnStartup` | Auto-migración al arrancar (por omisión true; false solo verifica). | Opcional |
| `Database:StartupRetry:MaxAttempts / DelaySeconds` | Reintentos de conexión al arrancar (10 intentos, desde 2 s). | Opcional |
| `GoogleMaps:ApiKey` | Llave de servidor para Routes, Route Matrix y Geocoding. | Recomendado |
| `Telemetry:DeviceApiKey` | Llave de los equipos GPS (encabezado X-Telemetry-Key). | Opcional |
| `Email:Smtp:Host / From` | Servidor de correo para recuperar contraseñas. | Recomendado |
| `Auth:PasswordReset:ResetUrl / TokenMinutes` | URL pública y vigencia del enlace. | Recomendado |
| `Database:SeedSampleData` | Datos de ejemplo de ventas (solo desarrollo). | Desarrollo |
| `Logistics:OutsideMerida:BaseFee / PerKm` | Cargo fuera de Mérida (por omisión 150 + 12 por km). | Opcional |
| `environment.ts: apiUrl, googleMapsApiKey, appVersion` | Configuración del frontend por ambiente. | Sí |
| `ForwardedHeaders:KnownNetworks` | Redes (CIDR) del proxy de confianza; vacío = solo loopback. **[NUEVO · 1.0.1]** | Docker |
| `Pac:SandboxMode (PAC_SANDBOX_MODE)` | true por omisión: UUID simulados sin validez fiscal. Con false la API no arranca sin las tres siguientes. **[NUEVO · 1.0.1]** | Producción |
| `Pac:ApiUrl / User / Password (PAC_API_URL, PAC_USER, PAC_PASSWORD)` | URL y credenciales del PAC; la contraseña es secreto. **[NUEVO · 1.0.1]** | Producción |
| `Company:LegalName / Rfc / FiscalRegime / PostalCode / CreditNoteSerie` | Emisor del CFDI; por omisión el contribuyente de pruebas del SAT (EKU9003173C9, 601, 42501); serie NC para notas de crédito. **[NUEVO · 1.0.1]** | Producción |
| `Credit:MinimumScore / MaxDebtToIncomeRatio / DefaultCreditDays` | 600 · 1.0 · 30. **[NUEVO · 1.0.1]** | Opcional |
| `CreditBureau:ConsentValidityDays` | Vigencia de la autorización de buró (1,095 días). **[NUEVO · 1.0.1]** | Opcional |
| `Cfdi:RetryIntervalSeconds / BackgroundStamping` | Cola de reintento de timbrado (60 s · true; la demo usa false). **[NUEVO · 1.0.1]** | Opcional |
| `DemoData:Enabled` | Habilita POST /api/dev/demo-data (false fuera de Development; la demo lo activa). **[NUEVO · 1.0.1]** | Desarrollo |
| `SMTP_* (Email__Smtp__*) y PUBLIC_URL` | Correo de recuperación y URL pública (http://localhost:4200). **[NUEVO · 1.0.1]** | Recomendado |
| `APP_VERSION` | Etiqueta de imágenes y versión del frontend (1.0.1). **[NUEVO · 1.0.1]** | Docker |

## 2.17 Pendientes y lista de verificación para producción **[ACTUALIZADO · 1.0.1]**

Corte al 20/11/2026 (1.0.1 Beta), tomado de `Pendientes.md`. Prioridad: 🔴 bloquea producción · 🟠 importante · 🟢 mejora · ✅ resuelto.

### Seguridad y configuración

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| S-1 | **Rotar los secretos expuestos** | 🔴 | `appsettings*.json` y `environment*.ts` ya no se versionan, pero siguen en el historial de GitHub: rotar las llaves de Google y la contraseña de SQL Server; en producción, variables de entorno o almacén de secretos. |
| S-2 | Llaves de Google Maps de producción | 🔴 | Llave de navegador restringida por dominio y de servidor por IP, con Routes, Directions y Geocoding; la de desarrollo restringida a `localhost`. |
| S-3 | JWT de producción | 🔴 | `Auth:Jwt:SigningKey` (≥ 32 bytes), `Issuer` y `Audience` propios por ambiente, fuera del repositorio. |
| S-4 | CORS de producción | 🔴 | `Cors:AllowedOrigins` con los dominios definitivos, sin comodines. |
| S-5 | SMTP para recuperar contraseñas | 🟠 | Configurado en Docker (ver M-3); falta `Auth:PasswordReset:ResetUrl` / `PUBLIC_URL` del dominio público. |
| S-6 | Comunicar la gobernanza de roles | 🟠 | Administración y Dirección en solo lectura; `Owner` → `Direction`; nuevo rol Contabilidad. |
| S-7 | Revisar las excepciones de solo lectura | 🟢 | Confirmar con Dirección la lista (incluye sucursales, líneas de crédito y datos muestra). |

### Base de datos y despliegue

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| D-1 | Migraciones pendientes en cada servidor | 🔴 | Sin ellas la API no arranca. En `LOGAPI_CON` la 1.0.1 ya aplicó las 28 al arrancar (2.15); confirmar en cada servidor nuevo. |
| D-2 | Estrategia de migraciones en producción | 🟠 | Auto-migración activa por omisión; si el DBA prefiere scripts revisados, `ApplyMigrationsOnStartup=false`. Cambiar la contraseña del IT inicial y desactivar `SeedSampleData`. |
| D-3 | Publicación | 🔴 | Hosting con HTTPS y WebSockets; `ng build --configuration production`. |
| D-4 | Telemetría GPS | 🟠 | `Telemetry:DeviceApiKey` y `GpsDeviceId` por unidad. |
| D-5 | Respaldos y monitoreo | 🟠 | Plan de respaldo de SQL Server (ya existe el procedimiento `COPY_ONLY` de 2.16.7), retención de `AUDITENTRIES` y `VehiclePositions` y alertas sobre la bitácora. |

### Repositorio

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| R-1 | Subir la versión | 🟠 | Repositorio unificado; falta `git push` y trabajar en ramas. |
| R-2 | Limpiar archivos generados | ✅ | Hecho en 1.0.0. |

### Pruebas y calidad

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| Q-1 | Verificación visual en navegador | 🟠 | Pantallas recientes sin revisar en pantalla. |
| Q-2 | Pruebas de extremo a extremo de navegador | 🟠 | Ya hay 33 pasos E2E de API contra SQL Server; faltan las de navegador (Playwright). |
| Q-3 | Pruebas del backend faltantes | 🟠 | `AuditTrailController`, `Description` en almacenes y la petición `HIGH_QUALITY`. |
| Q-4 | Pruebas del frontend faltantes | 🟠 | `routes-page`. |
| Q-5 | Smart App Control (`0x800711C7`) | 🟢 | Pruebas y `dotnet ef` en Docker; migraciones de LocalDB con `sqlcmd -I`; en CI, un agente sin esa política. |

### Funcionalidad e integraciones

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| F-1 | Replanificar cargas anteriores al 10/11 | 🟠 | Guardaron la polilínea simplificada; replanificar o vaciar `PlannedPolyline`. |
| F-2 | Unificar la importación de materiales | 🟠 | Dejar solo `POST /api/imports/materials` con validación previa. |
| F-3 | Precio congelado en el pedido | 🟢 | Resuelto en Ventas y cotizaciones; abierto para `POST /api/orders` directo. |
| F-4 | Endpoint heredado de MAS-Admin | 🟠 | **Decisión del proyecto: DigiPac sustituye a MAS-Admin**, por lo que no se definirá contrato ni conciliación con él. Retirar o restringir `POST /api/integrations/mas-admin/orders`, cuyos pedidos no pasan por la reserva de Ventas (brecha #4). |
| F-5 | Tarjeta de trazabilidad en más pantallas | 🟢 | Hoy solo en Almacenes. |
| F-6 | Origen de traspasos | 🟢 | Sin considerar distancia ni costo. |
| F-7 | Costo por proveedor | 🟢 | Las compras usan `Material.UnitCost`. |
| F-8 | Rutas de más de 24 paradas | 🟢 | Dividir en sub-rutas. |
| F-9 | Conversión de cotizaciones en el reporte ejecutivo | 🟢 | Convertidas ÷ emitidas (hoy «N/D»). |
| F-10 | Primera respuesta en tickets | 🟢 | Para medir el tiempo de respuesta real. |
| F-11 **[NUEVO · 1.0.1]** | Places API (New) **y Geocoding API** en la llave del navegador, y sus dominios | 🟠 | En `localhost:4200` el mapa carga, pero la geocodificación responde `REQUEST_DENIED`: el pin fija coordenadas sin llenar dirección ni Estado. Habilitar Geocoding API y agregar los orígenes `:4200`, `:4280`, `127.0.0.1:4280`, `<IP>:4280` y producción (2.16.5). |
| F-12 **[NUEVO · 1.0.1]** | Colonia y país como columnas de la sucursal | 🟢 | El pin los detecta y los muestra, pero se guardan dentro de «Dirección»; agregar `Neighborhood`/`Country` requiere una migración. |

### Contabilidad y facturación (17/11/2026) **[NUEVO · 1.0.1]**

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| C-1 | Contratar PAC y adaptador definitivo | 🔴 | Implementar `IFacturacionPacService` (Facturama o SW SmarterWEB), cargar el CSD y configurar `PAC_SANDBOX_MODE=false`, `PAC_API_URL`, `PAC_USER`, `PAC_PASSWORD` y `Company__*`. |
| C-2 | Sellado con CSD | 🔴 | El XML lleva sello simulado; lo debe aplicar el PAC o un componente con `.cer/.key`. |
| C-3 | Idempotencia con el PAC real | 🟢 | Resuelta en DigiPac; falta que el adaptador implemente `TimbrarAsync(xml, clave)` y `ConsultarAsync(clave)`. |
| C-4 | Devolución de dinero en cancelaciones | 🟢 | Resuelto con devoluciones y CFDI E; falta el reverso automático con la pasarela real. |
| C-5 | Buró de crédito real | 🟠 | Contrato con Buró o Círculo de Crédito. |
| C-6 | Pasarela de pago real | 🟠 | Stripe, MercadoPago u Openpay con *webhooks*. |
| C-7 | Descuentos e IEPS en la UI | 🟢 | La API ya los calcula. |
| C-8 | Claves SAT de unidad por material | 🟢 | Hoy todo es `H87`. |
| C-9 | Factura global de público en general | 🟢 | Evaluar `InformacionGlobal` diaria. |

### Comercial, clientes e inventario (17/11/2026) **[NUEVO · 1.0.1]**

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| K-1 | Notificar solicitudes de crédito pendientes | 🟠 | Aviso en tiempo real y por correo a Administración y Dirección. |
| K-2 | PDF de cotización | 🟢 | Para enviar al cliente. |
| K-3 | Editar partidas de una cotización | 🟢 | Hoy se cancela y se crea otra. |
| K-4 | Conversión parcial | 🟢 | La conversión toma todas las partidas. |
| K-5 | Autorización del buró con evidencia | 🟢 | Resuelto con `AUTORIZACIONESBURO`; falta adjuntar el PDF firmado o el NIP del buró real. |
| K-6 | Insumos de oficina por sucursal | 🟢 | Inventario único, sin pólizas ni compras. |
| K-7 | `optimizeWaypointOrder` con más de 23 paradas | 🟢 | Se conserva el orden por prioridad y sector. |

### Sucursales, devoluciones y conciliación (18/11/2026) **[NUEVO · 1.0.1]**

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| S-1 (18/11) | Llave de Google con Places API (New) | 🟠 | Sin Places, el autocompletado recae en Geocoding (ver F-11). |
| S-2 (18/11) | SMTP de producción | 🟠 | Puerto 587 con STARTTLS; sin SMTP, `App_Data/mail-outbox` en Development o ticket a IT en producción. |
| S-3 (18/11) | Conciliación con banca electrónica | 🟢 | Conector directo (API del banco, MT940 o CAMT.053). |
| S-4 (18/11) | Comisiones de terminal como gasto | 🟢 | Póliza de gasto bancario. |
| S-5 (18/11) | Bloqueo contable por cierre | 🟢 | Las ventas y pólizas del mes cerrado aún no se bloquean. |
| S-6 (18/11) | Serie de notas de crédito por sucursal | 🟢 | Hoy `Company:CreditNoteSerie` (NC) para toda la empresa. |

### Mapas, correo real y datos muestra (19/11/2026) **[NUEVO · 1.0.1]**

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| M-1 | Llave del servidor con Routes y Geocoding | 🟠 | Sin ella, orden en línea recta y trazo en el navegador. |
| M-2 | Llave del navegador con Maps JavaScript, Directions, Geocoding y Places (New) | 🟠 | Restringida por dominio. |
| M-3 | Credenciales SMTP reales | 🟠 | `SMTP_*` (Gmail) ya está en el `.env` y se aplicó recreando solo `digipac-backend`; **falta enviar el correo de prueba**. |
| M-4 | Revisión visual de los mapas | 🟠 | Con la llave real. |
| M-5 | Más de 8 paradas | 🟢 | De 9 a 24 el orden es heurístico o el de Google. |
| M-6 | Zonas de ruteo configurables | 🟢 | Polígonos por sucursal en lugar de cuadrantes fijos. |

### Entorno de demostración `DIGIPAC_PRUEBA` (20/11/2026) **[NUEVO · 1.0.1]**

| # | Pendiente | Prioridad | Detalle |
|---|---|---|---|
| E-1 | Ensayo visual de la demo | 🟠 | Recorrer el guion de 18 pasos en pantalla tras `.\reset_demo.ps1 -To lista`. |
| E-2 | Compartir la demo en la red local | 🟢 | Procedimiento en 2.16.4, sin probar desde otra computadora; se podría agregar `-Lan` al script. |
| E-3 | `.env.example` con el puerto anterior | 🟢 | Alinear `PUBLIC_URL` y `FRONTEND_PORT` con `:4200`. |
| E-4 | Fecha de la carga #5 de la demo | 🟢 | Fechada el 21/11/2026; otro día, crear la carga en vivo en el paso 9. |

### Optimizaciones futuras

| # | Pendiente | Detalle |
|---|---|---|
| O-1 | ~~Persistir coordenadas geocodificadas~~ ✅ | Resuelto el 19/11/2026 (2.6). |
| O-2 | Caché de trazos por carga | Guardar la geometría en el servidor. |
| O-3 | Paginación del listado de almacenes | A revisar si crecen las sucursales. |
| O-4 | Depuración de bitácoras | Archivar `AUDITENTRIES`, `ERRORLOGS` y posiciones GPS. |

### Orden sugerido para salir a producción

1. R-1 (versionar) → S-1 (secretos y rotación de llaves) → D-1 (migraciones con respaldo previo).
2. S-2, S-3, S-4, D-2, D-3: configuración por ambiente y publicación; F-11 y M-1/M-2 (llaves de Google).
3. C-1 y C-2 (PAC y CSD) antes de emitir CFDI con validez fiscal.
4. Q-1, Q-2 y E-1 en un ambiente de pruebas con datos reales; F-1 (replanificar cargas).
5. S-5/M-3 (correo de prueba), D-4, D-5 y los 🟠 restantes; después, las mejoras 🟢.

## 2.18 Hoja de ruta **[ACTUALIZADO · 1.0.1]**

| Etapa | Versión | Alcance |
|---|---|---|
| Fase 1 · actual | **1.0.1 Beta** | Operación de ventas a entrega; inventario, compras y traspasos; rutas por zona, cargas y GPS; mesa de IT, auditoría y reportes; **contabilidad y facturación CFDI 4.0 con cuentas por cobrar**; área comercial; sucursales con pin; entorno de demostración. |
| Fase 1 · cierre | Versión estable (sin canal Beta) | Secretos rotados y configuración de producción; PAC y CSD reales; llaves de Google con Geocoding; correo de prueba enviado; pruebas visuales y E2E de navegador; publicación con HTTPS y WebSockets. |
| Fase 2 | Integraciones financieras | Posibles integraciones de **Contaduría**, **cuentas por pagar** y **Finanzas**, construidas sobre las ventas, cuentas por cobrar, pólizas, compras e inventario que DigiPac ya registra. **DigiPac reemplaza por completo a MAS-Admin.** |

> **Fase 2 · alcance.** Las **cuentas por cobrar** ya forman parte de la Fase 1 desde la 1.0.1 (CxC con REP, semáforo y conciliación), por lo que la Fase 2 parte de ellas para Finanzas. DigiPac sustituirá a MAS-Admin como sistema central, así que no contempla integrarse con él. **Recursos Humanos (RH) no forma parte del alcance**: se atenderá con un sistema externo.

### Mejoras funcionales

- App de chofer con GPS continuo.
- PDF de cotización, edición de partidas y conversión parcial (K-2 a K-4).
- Avisos en tiempo real de solicitudes de crédito (K-1).
- Factura global de público en general (C-9).
- Zonas de ruteo configurables por sucursal (M-6).

### Mejoras técnicas identificadas

- Unificar la importación de materiales en el diálogo con validación previa (F-2).
- Cachear trazos por carga para reducir cuotas de Google (O-2).
- Origen de traspasos por distancia y costo, y costo por proveedor en compras (F-6, F-7).
- Rutas de más de 24 paradas mediante sub-rutas (F-8).
- Depuración programada de bitácoras (O-4).
- Tarjeta de trazabilidad en más pantallas (F-5).
- Colonia y país como columnas de la sucursal (F-12).

## Anexo A · Catálogo de pruebas de backend **[ACTUALIZADO · 1.0.1]**

246 métodos de prueba xUnit (Fact y Theory con sus casos) que se ejecutan como 383 casos. Resultado de la última ejecución completa: aprobadas.

| Clase | Prueba | Tipo |
|---|---|---|
| `AccountingModuleTests` | Sale without local stock is blocked and transfer reserves stock in another branch | Fact |
| `AccountingModuleTests` | Debt rule limits a 100k request against 90k monthly income | Fact |
| `AccountingModuleTests` | Credit sale beyond payment capacity is rejected until the difference is paid upfront | Fact |
| `AccountingModuleTests` | Low bureau score rejects credit | Fact |
| `AccountingModuleTests` | Credit requires a candidate customer and an evaluation | Fact |
| `AccountingModuleTests` | Credit sale issues stamped ppd invoice and moves the balance to receivables due in 30 days | Fact |
| `AccountingModuleTests` | Receivable payments issue prorated payment complements until settled | Fact |
| `AccountingModuleTests` | Payment complement can be issued later for a payment registered without it | Fact |
| `AccountingModuleTests` | Due date semaphore and aging bucket rules | Fact |
| `AccountingModuleTests` | Cash sale is stamped as pue with its sat payment form and lands in the daily cash cut | Theory ×5 |
| `AccountingModuleTests` | Gateway card payment is authorized online and a decline blocks the sale | Fact |
| `AccountingModuleTests` | Card terminal requires the authorization number | Fact |
| `AccountingModuleTests` | Closing a cash cut freezes the count and later payments open a new cut | Fact |
| `AccountingModuleTests` | Sandbox pac returns a v4 uuid and rejects inconsistent totals like the sat | Fact |
| `AccountingModuleTests` | Discount and ieps are computed before vat and stamp consistently | Fact |
| `AccountingModuleTests` | Receiver fiscal data is validated like the sat | Theory ×10 |
| `AccountingModuleTests` | Invalid customer fiscal data blocks the sale before charging | Fact |
| `AccountingModuleTests` | Pac outage leaves the invoice in error and the monitor retry stamps it with corrected data | Fact |
| `AccountingModuleTests` | Cancelling with reason 03 reverses the accounting entries | Fact |
| `AccountingModuleTests` | Accounting role has global warehouse scope without an assigned branch | Fact |
| `AccountingModuleTests` | Cancelling an order releases the reservation and voids invoices never sent to the sat | Fact |
| `AccountingModuleTests` | Cancelling a credit order closes the receivable and flags its stamped invoice in the monitor | Fact |
| `AccountingModuleTests` | Payment complement of a cancelled ppd invoice is not retried by the queue | Fact |
| `AccountingModuleTests` | Opening the daily cash cut is idempotent so simultaneous first sales share it | Fact |
| `AccountingModuleTests` | Fiscal report contains every section and downloads as pdf and xlsx | Fact |
| `AccountingModuleTests` | Invoice and partial sale ticket render as pdf | Fact |
| `CommercialModuleTests` | Quote uses frequent customer offers and converts into a stamped sale with frozen prices | Fact |
| `CommercialModuleTests` | Expired quotes cannot be converted and a failed conversion keeps the quote open | Fact |
| `CommercialModuleTests` | Credit suggestion uses history income and score | Fact |
| `CommercialModuleTests` | Accepting the suggestion applies it but a manual edit waits for direction | Fact |
| `CommercialModuleTests` | Credit changes in the fiscal profile are queued for approval instead of applied | Fact |
| `CommercialModuleTests` | Approving a candidate without a fixed limit enables credit decided by the bureau | Fact |
| `CommercialModuleTests` | Customers with three sales in 180 days are frequent unless reclassified | Fact |
| `CommercialModuleTests` | Card data is stored only as the last four digits | Fact |
| `CommercialModuleTests` | Bulk delete removes unused materials retires referenced ones and blocks stocked ones | Fact |
| `CommercialModuleTests` | Inventory audit flags reservations above stock and ledger mismatches | Fact |
| `CommercialModuleTests` | Office supplies track entries issues by area and adjustments | Fact |
| `CommercialModuleTests` | Google optimized stop order is kept within each priority tier | Fact |
| `DatabaseInitializerTests` | Running the seeder twice creates a single IT user | Fact |
| `DatabaseInitializerTests` | A restart never overwrites a password that was already changed | Fact |
| `DatabaseInitializerTests` | A deactivated bootstrap account is not recreated nor reactivated | Fact |
| `DatabaseInitializerTests` | No bootstrap user when an active IT account already exists | Fact |
| `DatabaseInitializerTests` | Bootstrap IT user is created when only read only executives exist | Theory ×2 |
| `DatabaseInitializerTests` | Bootstrap user is created when only operational users exist | Fact |
| `DatabaseInitializerTests` | Bootstrap options fall back to the documented defaults | Fact |
| `DatabaseInitializerTests` | Bootstrap options come from configuration or environment | Fact |
| `DatabaseInitializerTests` | Startup retries connection errors until the database answers | Fact |
| `DatabaseInitializerTests` | Startup gives up after the configured attempts | Fact |
| `DatabaseInitializerTests` | Startup does not retry errors that are not about the connection | Fact |
| `DiagnosticsAndAuditTests` | Records time location correlation stack and version | Fact |
| `DiagnosticsAndAuditTests` | Repetitions of the same error are grouped with the latest correlation id | Fact |
| `DiagnosticsAndAuditTests` | Api version comes from the assembly | Fact |
| `DiagnosticsAndAuditTests` | Create update and delete are audited with user entity and changes | Fact |
| `DiagnosticsAndAuditTests` | Secrets are never copied and technical tables are skipped | Fact |
| `ExecutiveReportTests` | Periodo por omision son 30 dias y compara contra el anterior de igual duracion | Fact |
| `ExecutiveReportTests` | Reporte de IT calcula volumen resolucion tiempo y carga por tecnico | Fact |
| `ExecutiveReportTests` | Reporte de ventas calcula ingresos crecimiento ticket cobranza y no inventa prospectos | Fact |
| `ExecutiveReportTests` | Reporte de logistica valora inventario alerta stock bajo y traza traspasos | Fact |
| `ExecutiveReportTests` | Reporte de compras mide emision surtido pendientes y variacion de costos | Fact |
| `ExecutiveReportTests` | Rango invalido o area desconocida se rechazan | Fact |
| `ExecutiveReportTests` | Variacion sin base anterior es nula | Fact |
| `ExecutiveReportTests` | Almacen guarda ciudad estado cp y coordenadas con 8 decimales | Fact |
| `ExecutiveReportTests` | Codigo postal debe tener 5 digitos | Theory ×4 |
| `ForwardedHeadersTests` | Trusted proxy exposes real client ip | Fact |
| `ForwardedHeadersTests` | Different clients behind the same proxy get different ips | Fact |
| `ForwardedHeadersTests` | Untrusted sender cannot spoof its ip | Fact |
| `ForwardedHeadersTests` | Client supplied entries before the proxy entry are ignored | Fact |
| `ForwardedHeadersTests` | Without configured networks only loopback is trusted | Fact |
| `ForwardedHeadersTests` | Invalid network fails fast | Fact |
| `IncidentsAndSeedTests` | Sale payload from the frontend accepts payment methods by name | Fact |
| `IncidentsAndSeedTests` | Seed is idempotent and leaves every material ready to sell | Fact |
| `IncidentsAndSeedTests` | Seed repairs a material that could not be sold | Fact |
| `IncidentsAndSeedTests` | Seeded catalog supports a full multi line cash sale with quoted volume prices | Fact |
| `IncidentsAndSeedTests` | Seeded catalog supports a credit sale settled with a later card payment | Fact |
| `IncidentsAndSeedTests` | Unexpected error opens a system ticket with correlation trace and route | Fact |
| `IncidentsAndSeedTests` | Repeated errors are grouped and escalate until the ticket is resolved | Fact |
| `IncidentsAndSeedTests` | Anonymous or unknown users leave the reporter empty | Fact |
| `IncidentsAndSeedTests` | Support finds the incident by the folio the user saw | Fact |
| `IncidentsAndSeedTests` | Global handler reports 500s and returns the ticket folio | Fact |
| `IncidentsAndSeedTests` | Global handler does not open tickets for business errors | Fact |
| `InventoryFulfillmentTests` | Cancelling an order releases its reservation | Fact |
| `InventoryFulfillmentTests` | Full delivery dispatches the reserved material | Fact |
| `InventoryFulfillmentTests` | Partial delivery dispatches the delivered proportion and keeps the rest reserved | Fact |
| `InventoryFulfillmentTests` | Dispatch is idempotent when nothing remains reserved | Fact |
| `InventoryPurchasingTests` | Obsolete hides from current catalog keeps stock and can be reactivated | Fact |
| `InventoryPurchasingTests` | Obsolete requires reason and rejects double marking | Fact |
| `InventoryPurchasingTests` | Obsolete is blocked while a purchase is open | Fact |
| `InventoryPurchasingTests` | Csv detects semicolon quotes bom and skips blank rows | Fact |
| `InventoryPurchasingTests` | Xlsx reads shared and inline strings with sparse cells | Fact |
| `InventoryPurchasingTests` | Rejects unsupported extensions | Theory ×2 |
| `InventoryPurchasingTests` | Rejects corrupt xlsx and header only files | Fact |
| `InventoryPurchasingTests` | Parses decimals in both notations | Theory ×7 |
| `InventoryPurchasingTests` | Catalog import creates and updates only provided columns | Fact |
| `InventoryPurchasingTests` | Catalog import is all or nothing and reports each error | Fact |
| `InventoryPurchasingTests` | Catalog import requires description group and unit for new materials | Fact |
| `InventoryPurchasingTests` | Catalog dry run validates without saving | Fact |
| `InventoryPurchasingTests` | Catalog import requires key column | Fact |
| `InventoryPurchasingTests` | Price list import creates list with volume tiers and updates prices | Fact |
| `InventoryPurchasingTests` | Price list import rejects unknown or obsolete materials and bad tiers | Fact |
| `InventoryPurchasingTests` | Full flow from request to partial and total receipt | Fact |
| `InventoryPurchasingTests` | Requests reject obsolete or non purchasable materials | Fact |
| `InventoryPurchasingTests` | Cancel requires reason and records it | Fact |
| `ItModuleTests` | Create assigns code defaults and reporter | Fact |
| `ItModuleTests` | Create rejects undefined numeric priority | Fact |
| `ItModuleTests` | Enums keep the contract values | Fact |
| `ItModuleTests` | Priority json accepts name or number | Theory ×3 |
| `ItModuleTests` | Status serializes by name | Fact |
| `ItModuleTests` | List filters by status and priority | Fact |
| `ItModuleTests` | Regular users only see their own tickets support sees all | Fact |
| `ItModuleTests` | Regular users cannot assign or change status | Fact |
| `ItModuleTests` | Assign rejects users outside active support | Theory ×2 |
| `ItModuleTests` | Assign to support user and unassign | Fact |
| `ItModuleTests` | Tickets advance strictly stage by stage until archived | Fact |
| `ItModuleTests` | Stage order is the documented flow | Fact |
| `ItModuleTests` | Assignees are active support staff only | Fact |
| `ItModuleTests` | ClassifyGps uses age of last reading | Theory ×5 |
| `ItModuleTests` | ClassifyGps without readings | Theory ×2 |
| `ItModuleTests` | Worst level wins | Fact |
| `ItModuleTests` | Check reports each component | Fact |
| `ItModuleTests` | Unreachable google degrades without failing | Fact |
| `ItModuleTests` | Unexpected error returns structured json with the logged trace id | Fact |
| `ItModuleTests` | Correlation id honors a safe inbound header and rejects injection | Fact |
| `ItModuleTests` | Short id extracts the w3c trace id | Fact |
| `LoadLifecycleTests` | Load follows its orders from planned to finished | Fact |
| `LoadLifecycleTests` | Unrouting the last order cancels the load and frees the vehicle | Fact |
| `LoadLifecycleTests` | Registering the return frees the vehicle and returns orders still on board | Fact |
| `LoadLifecycleTests` | Return restores the legacy lock but never reactivates an administrative deactivation | Fact |
| `LoadLifecycleTests` | Return cannot be registered twice | Fact |
| `LogisticsBoardTests` | Groups orders into the four actionable states | Fact |
| `LogisticsBoardTests` | Overdue open orders count as incidents but keep their group | Fact |
| `LogisticsBoardTests` | Only recent deliveries are listed and the period is validated | Fact |
| `LogisticsMapsAndDemoTests` | The shorter route wins when it saves fuel without costing much more time | Fact |
| `LogisticsMapsAndDemoTests` | North orders form one load in optimal order and the south order never joins it | Fact |
| `LogisticsMapsAndDemoTests` | Bad coordinates are geocoded again persisted and google waypoint order is kept | Fact |
| `LogisticsMapsAndDemoTests` | Pending list shows each order zone and why its coordinates are not usable | Fact |
| `LogisticsMapsAndDemoTests` | Branch keeps the coordinates picked on the map and rejects placeholders | Fact |
| `LogisticsMapsAndDemoTests` | Smtp settings detect empty values legacy keys and gmail pitfalls | Fact |
| `LogisticsMapsAndDemoTests` | Dot env fills only the empty smtp keys | Fact |
| `LogisticsMapsAndDemoTests` | Test email reports pickup mode and explains an incomplete smtp configuration | Fact |
| `LogisticsMapsAndDemoTests` | Demo seed creates accounting and logistics scenarios once | Fact |
| `MeridaZoningTests` | Farther deliveries pay more | Fact |
| `MeridaZoningTests` | Suggests an operating radius for every zone inside the ring | Fact |
| `MeridaZoningTests` | Detects a route that goes around the city outside the ring | Fact |
| `MeridaZoningTests` | Decodes google encoded polylines | Fact |
| `MeridaZoningTests` | Polygon and fees are configurable | Fact |
| `OperationsModuleTests` | A retry after a lost pac response recovers the same uuid without stamping twice | Fact |
| `OperationsModuleTests` | Partial return of a paid sale emits a related credit note refunds the cash cut and frees stock | Fact |
| `OperationsModuleTests` | Returning an unpaid credit sale reduces the receivable instead of refunding | Fact |
| `OperationsModuleTests` | Returns need a stamped invoice and a valid refund method | Fact |
| `OperationsModuleTests` | Bank statement auto matches by amount and reference and the period closes only when reconciled | Fact |
| `OperationsModuleTests` | The bureau is queried only with the customers explicit authorization | Fact |
| `OperationsModuleTests` | Branches are created with their own series and main warehouse and invoice with it | Fact |
| `OperationsModuleTests` | Global roles operate inside the branch selected as context | Fact |
| `OperationsModuleTests` | Without smtp the reset email is written to the pickup folder | Fact |
| `OrderConcurrencyTests` | Editing with a stale version is rejected and nothing changes | Fact |
| `OrderConcurrencyTests` | Editing with the current version updates capture fields and keeps the status | Fact |
| `OrderConcurrencyTests` | Orders already in a load cannot be edited | Fact |
| `OrderConcurrencyTests` | Weight cannot drop below what was already delivered | Fact |
| `OrderConcurrencyTests` | Repository update never writes status or priority | Fact |
| `OrderConcurrencyTests` | Repository update with an outdated row version throws a concurrency exception | Fact |
| `PriceResolutionTests` | Customer list beats general list even with lower priority | Fact |
| `PriceResolutionTests` | Warehouse list applies only to its warehouse | Fact |
| `PriceResolutionTests` | Season applies only inside its dates inclusive | Fact |
| `PriceResolutionTests` | Customer price wins over season for that customer | Fact |
| `PriceResolutionTests` | Volume tier uses highest minimum reached | Theory ×4 |
| `PriceResolutionTests` | Falls through to next list when specific list lacks material | Fact |
| `PriceResolutionTests` | Quantity below every minimum falls through | Fact |
| `PriceResolutionTests` | Inactive lists and missing materials return null | Fact |
| `PriceResolutionTests` | Priority breaks ties between equally specific lists | Fact |
| `RoleGovernanceTests` | Executive roles cannot mutate | Theory ×8 |
| `RoleGovernanceTests` | Reads and non executive roles pass | Theory ×7 |
| `RoleGovernanceTests` | Allowlisted endpoints and anonymous calls pass | Fact |
| `RoleGovernanceTests` | Only the documented endpoints are open to read only roles | Fact |
| `RoleGovernanceTests` | Warehouse receives purchases without supplier costs or other actions | Fact |
| `RoleGovernanceTests` | Warehouse only sees what arrives physically | Theory ×5 |
| `RoleGovernanceTests` | Executive roles see costs but no actions | Theory ×2 |
| `RoleGovernanceTests` | Purchasing keeps costs and actions | Fact |
| `RoleGovernanceTests` | Order amounts are hidden from warehouse and driver | Theory ×4 |
| `RoleGovernanceTests` | Sales reads inventory without costs | Fact |
| `RoleGovernanceTests` | Executive roles see every stage but cannot act | Theory ×2 |
| `RoleGovernanceTests` | Direction cannot execute a workflow action even through the service | Fact |
| `RoleGovernanceTests` | Warehouse sees picking and loading tasks without amounts | Fact |
| `RoleGovernanceTests` | Warehouse advances picking but cannot take an order off the route | Fact |
| `RoleGovernanceTests` | Driver only sees the orders of their own active load | Fact |
| `RouteOptimizerTests` | Order visits more urgent tier first even if farther | Fact |
| `RouteOptimizerTests` | Order finds shortest round trip within a tier | Fact |
| `RouteOptimizerTests` | Order reaches optimal tour and beats input order | Fact |
| `RouteOptimizerTests` | Order prefers same sector when total cost ties | Fact |
| `RouteOptimizerTests` | Order avoids unreachable legs | Fact |
| `RouteOptimizerTests` | Order rejects matrix with wrong size | Fact |
| `RouteOptimizerTests` | Haversine distance merida to progreso is realistic | Fact |
| `RouteOptimizerTests` | ToCostMatrix maps google origins and destinations | Fact |
| `RouteOptimizerTests` | Tier puts priority orders first | Theory ×4 |
| `SalesModuleTests` | Multi line cash sale reserves each material and returns change | Fact |
| `SalesModuleTests` | Cash must cover total and nothing is saved otherwise | Fact |
| `SalesModuleTests` | Card requires authorization reference | Fact |
| `SalesModuleTests` | Credit sale tracks balance until settled | Fact |
| `SalesModuleTests` | Credit rejects down payment that covers total | Fact |
| `SalesModuleTests` | Phone must have ten digits | Theory ×3 |
| `SalesModuleTests` | Phone is normalized | Theory ×4 |
| `SalesModuleTests` | Fails whole sale when one line lacks stock and rejects duplicates | Fact |
| `SalesModuleTests` | Unit price falls back to price quote | Fact |
| `SalesModuleTests` | Portal finds order only with matching phone and folio | Fact |
| `SalesModuleTests` | Analytics rank materials heatmap and warehouses | Fact |
| `SalesModuleTests` | Analytics validate range | Fact |
| `SecurityAndNotificationsTests` | Emailed link resets the password once and only its hash is stored | Fact |
| `SecurityAndNotificationsTests` | Unknown or inactive accounts get no email no token and no ticket | Fact |
| `SecurityAndNotificationsTests` | Accounts without email open a single access ticket for IT | Fact |
| `SecurityAndNotificationsTests` | A new link invalidates the previous one and links expire | Fact |
| `SecurityAndNotificationsTests` | Repeated self requests within two minutes send a single email | Fact |
| `SecurityAndNotificationsTests` | Email delivery failure falls back to an IT ticket | Fact |
| `SecurityAndNotificationsTests` | Role matrix | Theory ×26 |
| `SecurityAndNotificationsTests` | IT has every policy | Fact |
| `SecurityAndNotificationsTests` | Executive roles see every operational and commercial module but hold no write policy | Theory ×2 |
| `SecurityAndNotificationsTests` | Write policies are exclusive to IT | Fact |
| `SecurityAndNotificationsTests` | Stock writes stay with IT and the material catalog is edited by IT and Inventory | Fact |
| `SecurityAndNotificationsTests` | Module controllers use their policies | Fact |
| `SecurityAndNotificationsTests` | Only IT manages accounts | Theory ×9 |
| `SecurityAndNotificationsTests` | Reading a notification removes it from the active tray | Fact |
| `SecurityAndNotificationsTests` | Opening the order dismisses only that users notices for it | Fact |
| `WarehouseScopeTests` | New tasks go to the least loaded user of the same branch | Fact |
| `WarehouseScopeTests` | Without candidates in the branch the order stays in the department pool | Fact |
| `WarehouseScopeTests` | Operational users only see orders of their branch | Fact |
| `WarehouseScopeTests` | Users without a branch are blocked until one is assigned | Fact |
| `WarehouseScopeTests` | Real scope reads the branch and gives global view to full access roles | Fact |
| `WorkflowStateMachineTests` | Terminal statuses have no pending stage | Fact |
| `WorkflowStateMachineTests` | Every action leads to a stage or a terminal status and never to Special | Fact |
| `WorkflowStateMachineTests` | CanAct respects the department that owns the stage | Theory ×6 |
| `WorkflowStateMachineTests` | Sales advances a created order to inventory with full history | Fact |
| `WorkflowStateMachineTests` | Target inside an action path stops at that status | Fact |
| `WorkflowStateMachineTests` | Skipping supervisor validation is rejected | Fact |
| `WorkflowStateMachineTests` | A department cannot act on another departments stage | Fact |
| `WorkflowStateMachineTests` | A cancelled order cannot be reactivated even by IT | Fact |
| `WorkflowStateMachineTests` | Delivery requires photographic evidence of the current stage | Fact |
| `WorkflowStateMachineTests` | Rollback only follows return actions | Fact |
| `WorkflowStateMachineTests` | Return action requires a reason | Fact |
| `WorkflowStateMachineTests` | Full access role moves every selected order in one operation | Fact |
| `WorkflowStateMachineTests` | One invalid order rejects the whole batch | Fact |
| `WorkflowStateMachineTests` | Cancelling in bulk requires a reason | Fact |
| `WorkflowStateMachineTests` | Roles other than IT cannot use bulk actions | Theory ×5 |
| `WorkflowStateMachineTests` | Options are the targets shared by every selected order | Fact |
| `WorkflowStateMachineTests` | Bulk policy is limited to IT | Fact |
| `XlsxTemplateTests` | Material template round trips through the reader with the same headers | Fact |
| `XlsxTemplateTests` | Price list template round trips with both volume tiers | Fact |
| `XlsxTemplateTests` | Template is styled and keeps the guide out of the imported sheet | Fact |
| `XlsxTemplateTests` | Csv templates keep their previous content | Fact |

## Anexo B · Catálogo de pruebas de frontend **[ACTUALIZADO · 1.0.1]**

203 bloques Vitest en 38 archivos (206 pruebas ejecutadas).

| Archivo | Prueba |
|---|---|
| `app` | should create the app |
| `app` | applies a theme to <html> on startup |
| `app` | hides the top bar while there is no session |
| `app-error` | reads traceId and the short correlationId from ProblemDetails |
| `app-error` | falls back to the X-Correlation-Id header and then to the traceId |
| `app-error` | does not append the folio to business (4xx) errors |
| `app-error` | reports the IT ticket the server opened automatically for an unexpected error |
| `read-only.interceptor` | ${role}: bloquea POST/PUT/PATCH/DELETE operativos sin llegar a la API |
| `read-only.interceptor` | ${role}: consulta (GET) y usa sus avisos con normalidad |
| `read-only.interceptor` | IT y los roles operativos no se ven afectados |
| `read-only.interceptor` | solo deja pasar la lista cerrada de mutaciones sin efecto operativo |
| `digipac-title-strategy` | compone «Vista · Digipac» y usa solo el nombre de la app si la vista no define título |
| `digipac-title-strategy` | toda ruta navegable (no redirección) declara su título |
| `access` | solo IT (control total) usa acciones en masa |
| `access` | IT: control total en absolutamente todos los módulos, con escritura |
| `access` | Administración: ve todo (también Usuarios e IT) pero no escribe en nada |
| `access` | Dirección: ve lo operativo y comercial, sin IT ni Usuarios y sin escribir |
| `access` | Almacén: Órdenes y Cargas para surtido/carga, Compras solo recepción y sin costos |
| `access` | Ventas: Listas de precios e Inventario en solo lectura, sin costos |
| `access` | Chofer: sus órdenes y seguimiento, sin importes |
| `access` | Supervisor ve supervisión y tableros logísticos, no ventas ni inventario |
| `access` | inventario: solo IT escribe |
| `access` | muestra el rol en español |
| `access` | abrir una notificación la retira de la bandeja |
| `access` | si el servidor falla, la notificación vuelve |
| `access` | abrir el pedido descarta todos sus avisos |
| `accounting` | computes the receivable semaphore with the 30-day due date rule |
| `accounting` | places the bureau score on the 300-850 bar and colors it against the minimum |
| `accounting` | reads the download name from Content-Disposition |
| `accounting` | downloads the fiscal report as PDF or Excel with the requested period |
| `accounting` | stamps immediately with corrected receiver data and cancels with a SAT reason |
| `accounting` | registers a receivable payment that requests the payment complement (REP) |
| `accounting` | evaluates credit with the requested amount and declared income |
| `error-reporter` | derives the location from the first own stack frame and the route |
| `error-reporter` | sends version, location and stack, and groups repetitions for a minute |
| `error-reporter` | caps the reports at 20 per minute so a render loop cannot flood the log |
| `error-reporter` | shows a single toast when the same template error repeats on every render |
| `error-reporter` | ignores known browser noise |
| `google-maps-loader` | notifies subscribers when Google rejects the key, and late subscribers immediately |
| `google-maps-loader` | keeps a previously installed gm_authFailure handler and supports unsubscribing |
| `google-maps-loader` | tells the user which origin to authorise |
| `it-support` | lists tickets sending only non-empty filters |
| `it-support` | creates, assigns and moves tickets on the expected endpoints |
| `it-support` | reads the system health endpoint |
| `loading` | stays active while any tracked operation is pending and resets its label |
| `loading` | closes the operation when the source fails and never goes below zero |
| `loading` | announces its label to screen readers and sizes itself |
| `places-autocomplete` | extrae ciudad, estado y CP del formato de Places (New) |
| `places-autocomplete` | acepta el formato del Geocoder y usa el municipio si no hay localidad |
| `places-autocomplete` | descarta códigos postales que no son de 5 dígitos y tolera listas vacías |
| `places-autocomplete` | conserva 8 decimales (≈ 1.1 mm) |
| `realtime-hub` | convierte una URL absoluta http en ws |
| `realtime-hub` | resuelve una URL relativa contra el origen del sitio (proxy Nginx) |
| `realtime-hub` | respeta URLs que ya son ws/wss |
| `realtime-hub` | devuelve null en lugar de lanzar con valores vacíos o inválidos |
| `accounting-page` | uses the local calendar day, not the UTC one (after 18:00 in Mérida UTC is already tomorrow) |
| `accounting-page` | shows the fiscal monitor with every SAT status and retries stamping immediately |
| `accounting-page` | opens each CFDI detail inside its own row instead of at the bottom of the page |
| `accounting-page` | sends corrected receiver data when stamping from the detail |
| `accounting-page` | lists receivables with the traffic-light semaphore |
| `accounting-page` | downloads the fiscal report in PDF and Excel |
| `login-page` | requires the phone and the folio before calling the API |
| `login-page` | looks up the order anonymously with phone + folio and opens the status card |
| `login-page` | shows the generic not-found message from the API |
| `login-page` | paints the wrong-credentials message as soon as the API answers (zoneless) |
| `password-recovery` | reads the token only from the URL fragment |
| `password-recovery` | mirrors the backend password rules |
| `password-recovery` | requests instructions and shows the same neutral message for any account |
| `password-recovery` | validates the link, enforces the rules and resets the password |
| `password-recovery` | shows a clear message when the link expired or was used |
| `dashboard` | shows the version with the Beta channel |
| `dashboard` | numbers visible cards consecutively across sections, without gaps |
| `dashboard` | orders sections by business flow regardless of input order and skips empty areas |
| `inventory-page` | renders only 50 rows of a large catalog and pages through it |
| `inventory-page` | expands the detail in place, right below the clicked row, and collapses it |
| `inventory-page` | opens the detail from the keyboard and switches rows without stacking fichas |
| `inventory-page` | returns to the first page when the filters change |
| `it-board` | builds the open-stage columns in order with Spanish labels |
| `it-board` | sorts each column by priority (critical first) and then by age |
| `it-board` | mirrors the backend transition rules |
| `it-board` | maps priorities to semantic colors |
| `it-board` | maps health levels and GPS states to tones |
| `it-page` | renders the four Kanban columns with priority-colored cards |
| `it-page` | closes one stage at a time and asks for the solution before validation |
| `it-page` | blocks skipping or going back stages |
| `it-page` | shows the health dashboard and marks GPS units online when a live position arrives |
| `logistics-board-page` | combines chips with OR and counts delayed orders as incidents too |
| `logistics-board-page` | narrows instantly by text across folio, customer, sector and vehicle |
| `logistics-board-page` | shows the four colored chips with their counts |
| `logistics-board-page` | filters instantly with multi-select chips without calling the API again |
| `logistics-board-page` | reloads with the chosen delivered period |
| `orders-panel-page` | shows selection checkboxes and moves the selected orders in one transactional request (IT) |
| `orders-panel-page` | blocks applying a target that requires a reason until one is typed |
| `orders-panel-page` | never renders selection or the bulk bar for operational roles |
| `purchases-page` | renders data as soon as the API answers, without any user interaction (zoneless regression) |
| `purchases-page` | links a supplier and converts the request into a purchase order |
| `purchases-page` | sends a partial receipt only for lines with quantity and blocks over-receipts |
| `purchases-page` | requires a reason before cancelling |
| `sales-dashboard-page` | builds 7×24 cells with a sequential ramp and neutral empty cells |
| `sales-dashboard-page` | finds the peak slot and the default 30-day range |
| `sales-dashboard-page` | shows KPIs, the peak hour, the heatmap and transfer candidates |
| `sales-dashboard-page` | switches the top list between amount and volume and offers a table view |
| `sales-dashboard-page` | rejects an inverted range without calling the API |
| `sales-history-page` | paints the finished orders as soon as the response arrives, without any click |
| `sales-history-page` | only renders the latest page when the user paginates quickly |
| `sales-history-page` | shows the error and keeps "Actualizar" working after a failure |
| `sales-page` | estimates totals with the same rounding as the API |
| `sales-page` | normalizes Mexican cell phones to 10 digits |
| `sales-page` | applies different payment rules for cash, card and credit |
| `sales-page` | asks for the reference that each cash instrument needs |
| `sales-page` | blocks credit without an approved evaluation that covers the financed amount ($90k vs $100k) |
| `sales-page` | only offers sellable materials and requires the customer phone |
| `sales-page` | sends a multi-line sale with the cash payment and shows the change |
| `sales-page` | registers a payment against a pending credit balance |
| `sales-page` | evaluates the candidate customer and sends a PPD credit sale with the approved evaluation |
| `sales-page` | keeps the seller on cash when the credit would exceed the approved amount |
| `support-page` | applies the same limits as the API |
| `support-page` | lets a standard user file a ticket with title, description, priority and category |
| `support-page` | validates the draft before calling the API |
| `support-page` | shows only my tickets to IT staff and labels automatic incidents |
| `support-page` | pre-fills the description with the error folio from the URL |
| `warehouses-page` | ${role} consulta el catálogo sin botones de alta ni edición (solo lectura) |
| `warehouses-page` | lists warehouses and opens the create modal from the header button |
| `warehouses-page` | does not call the API while required fields are missing |
| `warehouses-page` | creates a warehouse and shows it at the top of the table without reloading |
| `warehouses-page` | fills address, city, state, postal code and 8-decimal coordinates from the chosen Google suggestion |
| `warehouses-page` | shows the duplicate-code error next to the code field |
| `warehouses-page` | asks for both coordinates or none |
| `warehouses-page` | edits an existing warehouse in place |
| `audit-trail` | shows who created and who last changed the record, with role and changed fields |
| `audit-trail` | explains records that predate the audit log |
| `audit-trail` | reports a forbidden role without breaking the host screen |
| `audit-trail` | labels known fields in Spanish and splits unknown CamelCase names |
| `commercial-helpers` | mapea el score al semicírculo y al semáforo |
| `commercial-helpers` | separa paradas con la misma coordenada y conserva las que no tienen ubicación |
| `commercial-helpers` | traduce los rangos y requeridos de la API a español |
| `commercial-helpers` | solo conserva los últimos 4 dígitos |
| `commercial-helpers` | bloquea reservar más de lo disponible en el almacén seleccionado |
| `commercial-helpers` | Inventario edita el catálogo; Ventas no |
| `commercial-helpers` | solo Administración y Dirección autorizan créditos, aunque sean de solo lectura |
| `commercial-helpers` | el catálogo de clientes es visible para Ventas y Contabilidad, no para Chofer |
| `fleet-cluster` | does not throw when Google rejected the key and addListener returned undefined |
| `fleet-cluster` | removes the idle listener exactly once |
| `fleet-cluster` | groups units that overlap on screen and keeps distant ones apart |
| `fleet-cluster` | is stable regardless of the order positions arrive in |
| `fleet-cluster` | turns by the shortest way |
| `fleet-cluster` | uses the GPS heading, else the movement bearing, else keeps the last one |
| `import-dialog` | accepts .xlsx and .csv up to 10 MB |
| `import-dialog` | rejects other formats, empty and oversized files |
| `import-dialog` | blocks an invalid file before calling the API |
| `import-dialog` | validates with dryRun and shows the per-row error report |
| `import-dialog` | emits imported only when the import was applied |
| `map-motion` | eases smoothly from 0 to 1 without overshooting |
| `map-motion` | interpolates the truck position between two GPS readings |
| `map-motion` | reveals a route progressively from its origin |
| `maps-logistics` | descarta (0,0), puntos fuera de la península y el centro por defecto del mapa |
| `maps-logistics` | separa los pines con la misma dirección para que ninguno quede oculto |
| `maps-logistics` | traza almacén de salida → paradas en secuencia → almacén de retorno, ubicando por dirección las coordenadas inválidas |
| `maps-logistics` | muestra en español el método «Google optimizeWaypointOrder» |
| `maps-logistics` | filtra por zona, no mezcla zonas al elegir y avisa de coordenadas inválidas |
| `maps-logistics` | guarda la ubicación del pin a 8 decimales con la dirección de la geocodificación inversa |
| `maps-logistics` | autocompleta calle, colonia, CP, ciudad, estado y país combinando los resultados de Google |
| `maps-logistics` | al mover el pin reemplaza toda la dirección y no conserva datos del punto anterior |
| `maps-logistics` | no deja guardar una sucursal con (0,0) o con el centro por defecto del mapa |
| `maps-logistics` | resume si el correo sale de verdad, se queda en .eml o se canaliza a IT |
| `maps-logistics` | Dirección (solo lectura) puede cargar los datos muestra y nada más de /dev |
| `operations` | valida la sucursal antes de enviarla (ubicación para ruteo y serie fiscal) |
| `operations` | solo IT, Administración y Dirección entran al módulo; Administración y Dirección pueden guardar sucursales |
| `operations` | un rol global trabaja dentro de la sucursal elegida: el encabezado viaja en cada petición |
| `operations` | un rol de sucursal nunca envía contexto aunque haya uno guardado |
| `operations` | estima la nota de crédito y el reembolso como la API |
| `operations` | lee el CSV del estado de cuenta con encabezado, «;» y comillas |
| `operations` | ordena de forma estable: ante empate conserva el orden por Id |
| `operations` | el editor se abre bajo la fila del cliente, con botón Cerrar, y la paginación no reordena filas |
| `operations` | despliega la ficha directamente debajo de la fila elegida y pide la autorización del buró |
| `pager` | slices only the current page so the DOM never receives the whole catalog |
| `pager` | computes page counts and clamps pages |
| `pager` | shows a compact window with the first and last page always reachable |
| `pager` | renders the range and jumps to first/last page |
| `pager` | keeps the first visible item when the page size changes |
| `report-pdf` | da formato por tipo de indicador y marca N/D lo no disponible |
| `report-pdf` | una subida es buena salvo en indicadores donde bajar es mejor |
| `report-pdf` | sin dato, sin base o sin cambio no emite juicio |
| `report-pdf` | arma diapositivas 16:9 con lienzo oscuro, regla carmesí, metadatos y constancia de auditoría |
| `report-pdf` | cada diapositiva es una página: portada, indicadores, variación, gráfica + detalle, hallazgos y auditoría |
| `report-pdf` | usa las familias tipográficas recibidas (Roboto Flex) y Roboto por omisión |
| `report-pdf` | una tabla sin filas muestra «Sin registros en el periodo.» |
| `report-pdf` | interpreta las celdas formateadas por la API |
| `report-pdf` | elige el importe para barras, la participación para la dona e ignora la variación |
| `report-pdf` | una tabla sin columnas numéricas no genera gráfica |
| `report-pdf` | fechas de negocio sin desfase de zona horaria y nombre de archivo legible |
| `report-pdf` | la huella SHA-256 es estable para los mismos datos |
| `report-pdf` | los periodos del menú se calculan desde hoy |
| `road-route` | keeps short routes in a single request |
| `road-route` | splits long routes into chunks that share endpoints and never drop a stop |
| `road-route` | appends México only when missing |
| `road-route` | groups specific statuses into operational phases |
| `road-route` | maps every known status |
| `stock-level` | is red (critical) at or below the minimum |
| `stock-level` | is amber at the reorder point and green when sufficient |
| `stock-level` | caps the bar at 100% and scales without a maximum |
| `stock-level` | is neutral when no thresholds are configured |
| `stock-level` | renders the semantic fill and the minimum marker |

---

*Elaboró: **Ing. Ikbal Matus Estrada** · DigiPac · Documentación integral · Versión 1.0.1 Beta · Fase 1 · 20 de noviembre de 2026 · Construpac · Confidencial*
