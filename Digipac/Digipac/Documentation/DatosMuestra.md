# Digipac · Guía rápida de datos muestra (Mérida)

> Versión del **19/11/2026**. Para probar en el navegador Contabilidad, Comercial y Logística con datos realistas.
> Solo existe en **Development** (o con `DemoData:Enabled=true`) y solo para **IT** y **Dirección**. Es idempotente:
> repetirla no duplica nada, solo informa lo que ya existe.
>
> **Demo completa de la 1.0.1 Beta:** el entorno aislado `DIGIPAC_PRUEBA` (http://localhost:4280) parte de esta carga
> base y la amplía con `Digipac/e2e/demo/seed_demo.py`. Agrega usuarios `.demo@digipac.local` por rol, `DEMO-LIM` al
> 86 % de su línea, CFDI con error y cancelado, cotizaciones, sucursales completas y cargas asignadas. Guion de 18
> pasos y reversión con `.\reset_demo.ps1 -To lista`: [GuionDemo.md](GuionDemo.md). Para la demo no uses `LOGAPI_CON`
> ni `DIGIPAC_E2E`.

## 1. Cómo cargarlos

**Desde la aplicación (IT):** *IT → Diagnóstico → Datos muestra → «Cargar datos muestra»*. La lista muestra cada
escenario con su folio y dónde probarlo.

**Desde la API (IT o Dirección)**, con la API en Development. El token se pide en la consola: no queda en el historial ni en
archivos.

```powershell
$api = 'http://localhost:5199/api'
$cred = Get-Credential -Message 'Usuario de IT o Dirección'
$login = Invoke-RestMethod "$api/auth/login" -Method Post -ContentType 'application/json' `
  -Body (@{ username = $cred.UserName; password = $cred.GetNetworkCredential().Password } | ConvertTo-Json)
Invoke-RestMethod "$api/dev/demo-data" -Method Post -Headers @{ Authorization = "Bearer $($login.accessToken)" } -ContentType 'application/json' -Body '{}' |
  ConvertTo-Json -Depth 5
```

Fuera de Development la ruta responde **404**. Usa la vista consolidada: la carga ocurre en la **Matriz Mérida**
(`MTZ`). Si eliges otra sucursal de trabajo (`X-Branch-Context`), la API rechaza la venta con 403.

## 2. Qué crea

```mermaid
flowchart LR
  subgraph Clientes
    F[DEMO-FREC · Grupo Constructor Montebello<br/>historial entregado 834 · línea activa]
    P[DEMO-PEND · Inmobiliaria Paseo Norte<br/>solicitud editada → Pendiente]
    R[DEMO-RED · Ferretería Ramírez<br/>historial 506 desfavorable · no frecuente]
    G[CLI-0003 · Público en general]
  end
  subgraph Contabilidad
    A[pue-tarjeta · contado tarjeta ****1234<br/>CFDI PUE timbrado]
    B[ppd-credito · crédito PPD<br/>anticipo SPEI + CxC + REP]
    C[devolucion · contado efectivo<br/>lista para nota de crédito E]
    K[Corte del día abierto<br/>efectivo · tarjeta · SPEI]
  end
  subgraph Logística
    N[4 pedidos Zona Norte<br/>Montebello · Montes de Amé · Altabrisa · Temozón Norte]
    S[1 pedido Zona Sur · Dzununcán]
    U[Unidades YUC-DEMO-01 8 t · YUC-DEMO-02 3.5 t]
  end
  F --> A & B
  F --> N
  G --> C
  A & B & C & N --> K
```

| Clave | Escenario | Dónde probarlo |
|---|---|---|
| `DEMO-FREC` | Cliente **frecuente** (3 o más ventas en 180 días), RFC `DMN150319AB9` con score Sandbox **834**, autorización de buró registrada y **línea de crédito activa**, aplicada automáticamente con la sugerencia del buró. | Clientes (🟢), Contabilidad → Clientes y crédito |
| `DEMO-PEND` | RFC `IPN150312BB2` (score 708). Solicitud de línea **editada** a $250,000 y 60 días con motivo: queda **Pendiente**. La firma el usuario semilla para que cualquier Dirección la autorice. | Clientes → «Líneas de crédito pendientes de validación» (Dirección: Autorizar / Rechazar) |
| `DEMO-RED` | RFC `FRA150317AB7` (score 506), sin ventas: **no frecuente** (🔴), tacómetro en rojo. | Clientes → Buró en tiempo real |
| `CLI-0003` | Público en general (`XAXX010101000`). | Ventas |
| `pue-tarjeta` | Venta de contado con tarjeta de crédito en terminal. Se guarda solo `************1234` y la autorización `AUT-482913`. **CFDI PUE timbrado** (Sandbox). | Ventas → Historial de ventas (PDF/XML), Contabilidad → Monitor fiscal SAT |
| `ppd-credito` | Venta **a crédito PPD** con evaluación aprobada, anticipo de $5,000 por **SPEI**, **CxC activa** y un primer abono del 25 % con su **Complemento de Pago (REP)** timbrado. | Contabilidad → Cuentas por cobrar (registrar otro abono o liquidar) |
| `devolucion` | Venta de contado en efectivo al público en general, cobrada y lista para **devolución con nota de crédito tipo E** y reembolso. | Contabilidad → Devoluciones y notas de crédito |
| `corte-caja` | Corte del día **abierto** en la Matriz con movimientos en efectivo, tarjeta y SPEI. | Contabilidad → Corte de caja (arqueo y cierre) |
| `ruta-n1`…`ruta-n4` | Pedidos pagados por SPEI y validados hasta **Pendiente de ruteo**, con direcciones reales de la **Zona Norte**: Calle 37 #301 Montebello · Calle 21 #105 Montes de Amé · Calle 7 #401 Altabrisa · Calle 11 #250 Temozón Norte. Temozón está fuera del periférico y cobra «Fuera de Mérida». | Logística → Planificación de rutas |
| `ruta-s1` | Pedido de la **Zona Sur** (Dzununcán), que nunca debe entrar en la ruta Norte. | Logística |
| Unidades | `YUC-DEMO-01` (8,000 kg) y `YUC-DEMO-02` (3,500 kg), disponibles en la Matriz. | Logística → Unidades |

## 3. Recorrido sugerido en el navegador

1. **Logística → Planificación de rutas:**
   1. Elige la fecha de hoy y la zona **Norte**, que muestra 4 pedidos.
   2. Marca los 4 y pulsa «Planificar 4 pedido(s) elegidos».
   3. Resultado esperado: una sola carga «ZONA NORTE» que sale de la Matriz (pin **S**), visita las paradas 1–4 y regresa sin rodear el periférico sur.
   4. El pedido de Dzununcán sigue pendiente.
2. **Órdenes →** abre uno de los pedidos ruteados. El mapa muestra las 4 paradas numeradas, «Este pedido» resaltado y el trazo por calles.
3. **Contabilidad → Cuentas por cobrar:** registra un abono a la venta PPD. Se genera otro REP.
4. **Clientes → Líneas de crédito pendientes de validación** (como Dirección): autoriza o rechaza la solicitud de `DEMO-PEND`.
5. **Contabilidad → Devoluciones y notas de crédito:** devuelve parte de la venta `devolucion`. Se generan la nota de crédito E, el reembolso en el corte y el reingreso al inventario.
6. **Contabilidad → Corte de caja:** haz el arqueo y cierra el corte del día.

## 4. Pruebas

- xUnit `Demo_seed_creates_accounting_and_logistics_scenarios_once`:
  - Verifica cada escenario.
  - Una segunda ejecución no crea nada (los conteos quedan iguales).
  - Los 4 pedidos del norte forman una sola carga.
- E2E I1 (IT y Dirección cargan, Ventas recibe 403, sin duplicados) e I2 (ruteo Zona Norte) contra SQL Server.

> **23/11/2026:** ya no hay buró Sandbox. La carga registra para `DEMO-FREC` (834), `DEMO-PEND` (708) y `DEMO-RED` (506,
> desfavorable) un **historial crediticio entregado** (reporte de Buró que trajo el cliente). Si el cliente ya existía
> sin historial vigente, también se lo agrega. Ver [Contabilidad.md §10.4](Contabilidad.md).
