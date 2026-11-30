# Digipac · Contabilidad, facturación CFDI 4.0, crédito y cuentas por cobrar

Módulo agregado el 17/11/2026. Conecta Ventas e Inventario con la facturación electrónica (CFDI 4.0 vía PAC),
la evaluación de crédito, las cuentas por cobrar (CxC), el corte de caja, las pólizas automáticas y el reporte
contable y fiscal descargable.

> **Crédito sin buró automático (23/11/2026):** la evaluación usa el historial crediticio que entrega el cliente (§10.4).
>
> **Modo Sandbox por omisión.** Sin configuración, el PAC y la pasarela de tarjetas son
> simuladores: los UUID tienen formato válido (v4) pero **no tienen validez ante el SAT**. Cada factura guarda el
> proveedor que la timbró (`PacProvider = "Sandbox"`) y el monitor, el PDF y el reporte lo señalan.

## Índice

1. [Arquitectura](#1-arquitectura)
2. [Flujos de negocio](#2-flujos-de-negocio)
3. [Entidades y tablas](#3-entidades-y-tablas)
4. [Reglas fiscales y de crédito](#4-reglas-fiscales-y-de-crédito)
5. [Pólizas automáticas](#5-pólizas-automáticas)
6. [API REST](#6-api-rest)
7. [Variables de entorno](#7-variables-de-entorno)
8. [Integrar un PAC real (Facturama, SW SmarterWEB…)](#8-integrar-un-pac-real)
9. [Frontend](#9-frontend)
10. [Pruebas](#10-pruebas)
11. [Límites conocidos](#11-límites-conocidos)

---

## 1. Arquitectura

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

| Pieza | Archivo | Responsabilidad |
|---|---|---|
| `SalesAccountingService` | `Services/Accounting/SalesAccountingService.cs` | Único punto entre Ventas y Contabilidad: valida crédito y datos fiscales **antes** de cobrar; dentro de la transacción de la venta registra corte, factura, CxC, abonos y pólizas; **después** del commit timbra. |
| `CfdiService` | `Services/Accounting/CfdiService.cs` | Crea facturas de ingreso (PUE/PPD) y REP, valida, timbra, reintenta, cancela y entrega el XML. |
| `CfdiXmlBuilder` | `Services/Accounting/CfdiXmlBuilder.cs` | XML CFDI 4.0 (`cfdi:Comprobante`) y complemento de pagos 2.0 (`pago20:Pagos`) con prorrateo de impuestos. |
| `IFacturacionPacService` | `Services/Accounting/FacturacionPac.cs` | Adaptador al PAC: `SandboxPacService` (por omisión) y `RestPacService` (genérico). |
| `CreditEvaluationService` + `ICreditBureauService` | `Services/Accounting/CreditServices.cs` | Score de buró, capacidad de pago y decisión Aprobado / Limitado / Rechazado. |
| `IPaymentGatewayService` | `Services/Accounting/PaymentGateway.cs` | Cobro con tarjeta en línea: autoriza antes de guardar, captura tras el commit y anula si la venta falla. |
| `ReceivablesService` | `Services/Accounting/ReceivablesService.cs` | CxC a 30 días, parcialidades, semáforo y antigüedad. |
| `CashRegisterService` | `Services/Accounting/CashRegisterService.cs` | Corte de caja por sucursal y día, arqueo y cierre. |
| `AccountingPostingService` | `Services/Accounting/AccountingPostingService.cs` | Pólizas cuadradas por venta, cobro y cancelación. |
| `AccountingReportService` + `FiscalDocumentRenderer` | `Services/Accounting/` | Reporte contable y fiscal (JSON, PDF, XLSX), CFDI impreso y ticket. |
| `PdfDocumentWriter` / `XlsxWorkbookWriter` | `Services/Reports/` | Generadores PDF 1.4 y OOXML propios, sin dependencias ni licencias de terceros. |
| `CfdiStampingWorker` | `Services/Accounting/CfdiStampingWorker.cs` | Cola de reintento automático de timbrado. |
| `AccountingController` | `Controllers/AccountingController.cs` | Endpoints `/api/accounting/*`. |

---

## 2. Flujos de negocio

### 2.1 Validación de inventario y reserva (previo al cobro)

1. Al capturar cada partida, el vendedor pulsa **Disponibilidad** (`POST /api/sales/availability`): existencia local
   y en otras sucursales.
2. Con existencia local la partida se **reserva** (`Reserve`); sin ella pero con existencia en otro almacén se
   ofrece **traspaso** (`Transfer`, genera `WarehouseTransfer` y aparta en el origen); sin existencia en ningún
   almacén la venta se **bloquea** (`409 sales.insufficient_stock` / `sales.insufficient_transfer_stock`). La compra
   directa (`Purchase`) sigue disponible solo para materiales comprables con proveedor.
3. La reserva, el cobro, la factura y la CxC se guardan en **una sola transacción**: si el pago es rechazado o el
   crédito no alcanza, no queda reserva ni pedido.

### 2.2 Venta de contado (PUE)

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
    G-->>S: autorización (o rechazo → 422 payment.declined)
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

- **Tarjeta en terminal física**: se captura el número de autorización del voucher (≥ 4 caracteres).
- **Tarjeta en línea**: modo `Gateway` con token de la pasarela (`tok_visa`, `tok_debit`… en Sandbox).
- **Nunca se acumulan facturas sin timbrar**: si el PAC falla, la factura queda `Error` (tipo `Pac`) y el
  `CfdiStampingWorker` la reintenta cada minuto con espera creciente (intento² minutos, máximo 5 intentos); el monitor
  fiscal permite timbrar de inmediato. Un error de datos fiscales (tipo `Validation`) espera la corrección.
- El receptor es el cliente seleccionado (con su perfil fiscal) o, sin cliente, **público en general**
  (`XAXX010101000`, régimen 616, uso S01, CP del lugar de expedición).

### 2.3 Venta a crédito (PPD) y cuentas por cobrar

```mermaid
sequenceDiagram
  actor V as Vendedor
  participant C as CreditEvaluationService
  participant B as Buró
  participant S as SalesOrderService
  participant A as SalesAccountingService
  V->>C: POST /accounting/credit/evaluations (cliente candidato, monto a financiar, ingreso)
  C->>B: Score del RFC
  C-->>V: Aprobado / Limitado (máximo) / Rechazado + barra de score
  V->>S: Venta Credit + CreditEvaluationId + anticipo
  S->>A: PlanAsync: evaluación vigente, no usada y monto financiado ≤ aprobado
  S->>A: RegisterSale: factura PPD (forma 99), CxC con vencimiento +30 días, abono del anticipo + REP, pólizas
  A-->>V: Ticket de venta parcial + UUID PPD + vencimiento
  Note over V,A: Cada abono posterior (CxC o «Cobrar saldo») genera su REP timbrado
```

- Solo un cliente **candidato a crédito** (`Customer.IsCreditCandidate`, lo habilita Contabilidad) puede iniciar la
  venta a crédito; sin cliente o sin evaluación la API responde 422 (`credit.customer_required`,
  `credit.evaluation_required`).
- La evaluación vale 24 h (`Credit:EvaluationValidityHours`) y se consume con la venta (`credit.evaluation_used`).
- El saldo restante pasa a **CUENTASPORCOBRAR** con vencimiento = día de la venta + `Customer.CreditDays`
  (30 por omisión). Semáforo: **al corriente** (más de 7 días para vencer), **por vencer** (0–7 días), **vencido**.
- El anticipo y cada abono son una parcialidad en **ABONOSCREDITO** con saldo anterior e insoluto; con
  `GenerateComplement = true` (por omisión) se emite y timbra el **REP** relacionado al UUID de la factura PPD. Si se
  registró sin REP, `POST /api/accounting/receivables/payments/{id}/complement` lo genera después.

---

## 3. Entidades y tablas

Migración **`20261117012008_AddAccountingCfdiAndReceivables`** (generada con `dotnet ef migrations add`; el arranque la
aplica sola con `Database:ApplyMigrationsOnStartup=true`).

| Tabla | Entidad | Contenido |
|---|---|---|
| `FACTURASCFDI` | `CfdiInvoice` | Facturas de ingreso (I, PUE/PPD) y complementos de pago (P). Emisor, receptor, importes, estatus (`Pending`, `Stamped`, `Error`, `Cancelled`), UUID, XML timbrado, intentos, último error y tipo (`Validation`/`Pac`), cancelación. El folio es el Id. |
| `CUENTASPORCOBRAR` | `AccountReceivable` | Una por venta a crédito: cliente, importe original, saldo, días de crédito, vencimiento, estatus. |
| `ABONOSCREDITO` | `CreditPayment` | Parcialidades: número, saldo anterior, importe, insoluto, forma de pago SAT y el `SalesPayment` del cobro. |
| `EVALUACIONCREDITICIA` | `CreditEvaluation` | Score, ingreso, deuda abierta, capacidad, máximo aprobado, decisión, motivos, vigencia y pedido que la usó. |
| `CORTECAJA` | `CashRegisterCut` | Corte por sucursal, día y secuencia; totales congelados por instrumento al cerrar, efectivo contado y diferencia. |
| `POLIZASCONTABLES` / `POLIZASCONTABLESDETALLE` | `AccountingEntry` / `AccountingEntryLine` | Póliza de ingreso (`PI-`) o diario (`PD-`) con sus cargos y abonos. |

Columnas nuevas en tablas existentes:

| Tabla | Columnas |
|---|---|
| `CUSTOMERS` | `FiscalRegime`, `CfdiUse`, `FiscalPostalCode`, `IsCreditCandidate`, `CreditLimit`, `CreditDays` (30), `DeclaredMonthlyIncome` |
| `MATERIALS` | `IepsRate` (0) |
| `SALESORDERLINES` | `DiscountAmount`, `IepsRate`, `IepsAmount` |
| `DELIVERYORDER` | `DiscountAmount`, `IepsAmount` |
| `SALESPAYMENTS` | `CashRegisterCutId` (FK a `CORTECAJA`) |

`PaymentInstrument` admite ahora `CreditCard`, `DebitCard` y `ElectronicWallet` (además de `Cash`, `Card` y
`BankTransfer` = SPEI); se guarda como texto, sin migración de datos.

---

## 4. Reglas fiscales y de crédito

### 4.1 Validación del receptor (antes de vender y antes de cada timbrado)

| Regla | Detalle |
|---|---|
| RFC | 12 caracteres (moral) o 13 (física) con fecha válida: `^[A-ZÑ&]{3,4}\d{6}[A-Z\d]{2}[A\d]$`. |
| Régimen fiscal | Catálogo `c_RegimenFiscal`; debe corresponder al tipo de persona (p. ej. 612 solo personas físicas). |
| Uso de CFDI | Catálogo `c_UsoCFDI`; `CP01` solo en REP, `CN01` nunca en ventas, `D01–D10` solo personas físicas. |
| Código postal | 5 dígitos (`DomicilioFiscalReceptor`). |
| RFC genérico | `XAXX010101000` exige régimen 616, uso S01 y el CP del lugar de expedición. |

Si los datos del cliente no pasan, la venta se rechaza **antes de cobrar** (`422 cfdi.receiver_invalid`). En el
monitor fiscal, «Validar y timbrar» corrige el receptor de una factura con error y, opcionalmente, el perfil del
cliente.

### 4.2 Importes

Por partida: importe = cantidad × precio; **base** = importe − descuento; IEPS = base × tasa IEPS; IVA =
(base + IEPS) × tasa IVA (LIVA art. 18). El cargo por entrega fuera de zona se factura como concepto aparte
(`78101802`, objeto de impuesto 01). El PAC Sandbox rechaza como el SAT (`CFDI40108`) un total que no cuadre.

Formas de pago (`c_FormaPago`): efectivo 01, SPEI 03, tarjeta de crédito 04, monedero electrónico 05, tarjeta de
débito 28; PPD siempre 99. Clave de producto: `Material.SatCode` o `01010101`; unidad `H87`.

### 4.3 Evaluación de crédito

```
capacidad = ingreso mensual × Credit:MaxDebtToIncomeRatio − saldo abierto en CxC − deuda mensual externa del historial entregado
capacidad = min(capacidad, límite de crédito − saldo abierto)        (si el cliente tiene límite)
```

| Resultado | Condición |
|---|---|
| **Rechazado** | score < `Credit:MinimumScore` (600) o capacidad ≤ 0 |
| **Limitado** | monto solicitado > capacidad: se aprueba hasta la capacidad y la diferencia debe cubrirse con anticipo |
| **Aprobado** | monto ≤ capacidad |

Ejemplo del requerimiento: ingreso de **$90,000** y compra de **$100,000** → *Limitado* a $90,000; la venta a crédito
por $100,000 responde `422 credit.exceeds_approval` («solicita un anticipo adicional de al menos $10,000.00»); con
anticipo de $10,000 procede.

Bandas del score (barra 300–850): Excelente ≥ 750, Bueno ≥ 680, Regular ≥ 600, Deficiente < 600. Desde el 23/11/2026 el
score sale del historial que entregó el cliente y es **opcional**: sin score, un dictamen favorable deja la decisión a la
capacidad de pago y uno desfavorable rechaza (§10.4). Ya no existe el buró Sandbox ni `CreditBureau:SandboxScores`.

### 4.4 Cancelación de CFDI

Motivos SAT 01–04 (el 01 exige el UUID que sustituye). Una factura PPD con REP timbrados no se cancela hasta cancelar
los REP. Con motivo **03 (operación no realizada)** se generan pólizas de reversa y la CxC queda cancelada; con 01/02
la operación sigue vigente y solo se sustituye el comprobante.

---

## 5. Pólizas automáticas

Catálogo mínimo alineado al código agrupador del SAT (Anexo 24):

| Cuenta | Nombre |
|---|---|
| 101.01 | Caja y efectivo |
| 102.01 | Bancos nacionales (tarjetas, SPEI y monederos) |
| 105.01 | Clientes nacionales |
| 208.01 / 209.01 | IVA trasladado cobrado / no cobrado |
| 210.01 / 211.01 | IEPS trasladado cobrado / no cobrado |
| 401.01 | Ventas y/o servicios gravados a la tasa general |

| Evento | Póliza | Cargo | Abono |
|---|---|---|---|
| Venta de contado (PUE) | Ingreso `PI-` | Caja / Bancos (por instrumento) | Ventas, IVA cobrado, IEPS cobrado |
| Venta a crédito (PPD) | Diario `PD-` | Clientes | Ventas, IVA no cobrado, IEPS no cobrado |
| Anticipo o abono | Ingreso `PI-` | Caja / Bancos; IVA/IEPS no cobrado | Clientes; IVA/IEPS cobrado (traspaso acumulado: al liquidar queda en cero) |
| Cancelación motivo 03 | Diario `PD-` | reversa exacta de las pólizas del pedido | |

Toda póliza se valida cuadrada (cargos = abonos) antes de guardarse; `GET /api/accounting/entries` lo expone en
`isBalanced`.

---

## 6. API REST

Base `/api/accounting`. Todas requieren JWT; políticas en `Security/AppPolicies.cs`.

| Método y ruta | Política | Descripción |
|---|---|---|
| `GET catalogs` | FiscalDocuments | Emisor, PAC (Sandbox o no), regímenes, usos CFDI, motivos de cancelación. |
| `GET invoices?status&type&from&to&search&warehouseId&page&pageSize` | AccountingModule | Monitor fiscal paginado con conteo por estatus. |
| `GET invoices/{id}` | FiscalDocuments | Detalle del CFDI. |
| `GET invoices/{id}/xml` | FiscalDocuments | XML timbrado (`{Serie}-{Folio}_{UUID}.xml`) o preliminar sin timbre. |
| `GET invoices/{id}/pdf` | FiscalDocuments | Representación impresa. |
| `POST invoices/{id}/stamp` | AccountingWrite | Timbrado inmediato; cuerpo opcional para corregir receptor (`receiverRfc`, `receiverName`, `receiverFiscalRegime`, `receiverPostalCode`, `cfdiUse`, `updateCustomerProfile`). |
| `POST invoices/{id}/cancel` | AccountingWrite | `{ reason: "01".."04", replacementUuid }`. |
| `GET receivables?status&semaphore&customerId&warehouseId&search` | FiscalDocuments | Cartera con semáforo, antigüedad y resumen. |
| `GET receivables/{id}` | FiscalDocuments | Cuenta con sus parcialidades y REP. |
| `POST receivables/{id}/payments` | ReceivablesWrite | Abono (`RegisterSalesPaymentRequest` + `generateComplement`). |
| `POST receivables/payments/{creditPaymentId}/complement` | ReceivablesWrite | Emite el REP de un abono registrado sin él. |
| `POST credit/evaluations` | CreditEvaluation | `{ customerId, requestedAmount, declaredMonthlyIncome }`. |
| `GET customers?search&creditOnly` · `GET customers/{id}` | FiscalDocuments | Clientes con perfil fiscal, saldo abierto, vencido y problemas fiscales. |
| `POST customers` · `PUT customers/{id}` | AccountingWrite | Alta / edición del perfil fiscal y de crédito. |
| `GET cash-cuts?from&to&warehouseId` | AccountingModule | Cortes por sucursal y día con totales por instrumento. |
| `POST cash-cuts/{id}/close` | AccountingWrite | `{ countedCash, notes }`: congela el arqueo y la diferencia. |
| `GET entries?from&to&sourceType&orderId&warehouseId` | AccountingModule | Pólizas con detalle y cuadre. |
| `GET reports/fiscal?from&to&warehouseId` | AccountingModule | Reporte contable y fiscal (JSON). |
| `GET reports/fiscal/export?format=pdf\|xlsx&from&to&warehouseId` | AccountingModule | Descarga `reporte-fiscal_{RFC}_{desde}-{hasta}.pdf/.xlsx`. |
| `GET sales/{orderId}/ticket` | FiscalDocuments | Ticket de venta (parcial en crédito) en PDF. |

Cambios en Ventas (`/api/sales`): `SalesPaymentRequest` acepta `instrument`, `cardEntryMode` (`Terminal`/`Gateway`),
`gatewayToken` y `creditEvaluationId`; `SalesOrderLineRequest` acepta `discountAmount`; `RegisterSalesPaymentRequest`
acepta `generateComplement`; la respuesta incluye `fiscal` (factura, UUID, CxC, vencimiento y REP).

El reporte contiene las seis secciones obligatorias: **1** encabezado fiscal (razón social, RFC, régimen, sucursal),
**2** ingresos (ventas brutas, descuentos, netas, IVA 16 %, IEPS, contado vs crédito), **3** control CFDI (emitidas,
timbradas PUE/PPD, canceladas, pendientes y error, con UUID), **4** antigüedad de CxC (corriente, 1–30, 31–60, 61–90,
90+ y semáforo de riesgo verde/amarillo/rojo), **5** recaudación por método de pago y cortes, **6** relación de REP. El
Excel trae una hoja por sección (Resumen, CFDI, Antigüedad CxC, Recaudación, Complementos REP).

---

## 7. Variables de entorno

| Variable | Por omisión | Descripción |
|---|---|---|
| `PAC_SANDBOX_MODE` | `true` | `false` exige las tres siguientes; si faltan, la API **no arranca** (evita timbrar con UUID simulados en producción). |
| `PAC_API_URL` | — | URL base del PAC (contrato en §8). También `Pac__ApiUrl`. |
| `PAC_USER` | — | Usuario del PAC (Basic auth). También `Pac__User`. |
| `PAC_PASSWORD` | — | Contraseña del PAC. **Secreto.** También `Pac__Password`. |
| `Company__LegalName` | `ESCUELA KEMPER URGATE` | Razón social del emisor (como en la constancia). |
| `Company__Rfc` | `EKU9003173C9` | RFC del emisor. Los valores por omisión son los del contribuyente de pruebas del SAT. |
| `Company__FiscalRegime` | `601` | Régimen del emisor. |
| `Company__PostalCode` | `42501` | Lugar de expedición. |
| `Company__InvoiceSerie` / `Company__PaymentSerie` | `A` / `P` | Series de ingreso y de REP. |
| `Credit__MinimumScore` | `600` | Score mínimo aprobatorio. |
| `Credit__MaxDebtToIncomeRatio` | `1.0` | Deuda total a crédito permitida respecto al ingreso mensual. |
| `Credit__EvaluationValidityHours` | `24` | Vigencia de la evaluación. |
| `Credit__DefaultCreditDays` | `30` | Días de crédito si el cliente no tiene. |
| `Credit__DueSoonDays` | `7` | Días antes del vencimiento para el semáforo «por vencer». |
| `Cfdi__BackgroundStamping` | `true` | Activa el reintento automático. |
| `Cfdi__RetryIntervalSeconds` | `60` | Intervalo de la cola de timbrado (mínimo 10). |
| `Credit__HistoryValidityDays` | `90` | Días que un historial crediticio entregado y revisado respalda evaluaciones (1 a 730). |
| `Credit__HistoryMaxReportAgeDays` | `90` | Antigüedad máxima del documento al registrarlo (1 a 730). |

En docker compose se definen en `.env` como `PAC_*`, `COMPANY_*` y `CREDIT_*` (ver `.env.example`).

---

## 8. Integrar un PAC real

`RestPacService` sigue un contrato genérico, útil con un PAC propio o un *gateway* intermedio:

```
POST {PAC_API_URL}/stamp     Authorization: Basic base64(PAC_USER:PAC_PASSWORD)
     { "xml": "<base64 del CFDI 4.0>" }
  ←  200 { "uuid": "…", "xml": "<base64 del XML timbrado>", "fechaTimbrado": "…", "noCertificadoSAT": "…" }

POST {PAC_API_URL}/cancel
     { "uuid": "…", "rfcEmisor": "…", "motivo": "02", "folioSustitucion": null }
```

Facturama y SW SmarterWEB tienen contratos propios (JSON de emisión, token de sesión, sellado con el CSD cargado en
el PAC). Para usarlos se implementa otra clase de `IFacturacionPacService` (con su SDK o API) y se registra en
`Program.cs` en lugar de `RestPacService`; el resto del módulo no cambia. El XML que arma Digipac lleva un sello
simulado: **el sellado con el CSD (.cer/.key) lo debe aplicar el PAC en modo emisión** o un componente de sellado
que se agregue antes del timbrado.

---

## 9. Frontend

| Pantalla | Ruta / archivo | Contenido |
|---|---|---|
| Contabilidad y facturación | `/accounting` · `features/accounting/` | Pestañas: **Monitor fiscal SAT** (estatus, UUID, XML/PDF, «Timbrar ahora», corrección de receptor, cancelación; desde 1.0.1 el detalle de cada CFDI se despliega dentro de su propia fila con «Detalle»/«Ocultar», no al final de la página), **Cuentas por cobrar** (semáforo, antigüedad, abonos, REP), **Corte de caja** (totales por método, arqueo y cierre), **Pólizas** (detalle y cuadre), **Reporte fiscal** (6 secciones, descarga PDF/Excel), **Clientes y crédito** (perfil fiscal, evaluación con barra de score). |
| Ventas | `/sales` | Contado con 5 instrumentos y terminal física o cobro en línea; crédito con cliente candidato, evaluación y barra de score; ticket de venta parcial, factura PDF y XML tras vender. |
| Barra de score | `shared/credit-score-bar/` | Medidor accesible (`role="meter"`) 300–850 con marca del mínimo. |

Acceso (ver [MatrizDeRoles.md](MatrizDeRoles.md)): nuevo rol **Contabilidad** (`Accounting`), con alcance global de
sucursales. IT opera todo; Administración y Dirección consultan; Ventas evalúa crédito, cobra abonos e imprime tickets y
CFDI de sus ventas.

---

## 10. Pruebas

| Tipo | Dónde | Qué cubre |
|---|---|---|
| Unitarias .NET (35) | `Digipac.Tests/AccountingModuleTests.cs` | Bloqueo sin stock y traspaso; regla $90k vs $100k y score bajo; candidato y evaluación obligatorios; PPD + CxC a 30 días + REP del anticipo; REP prorrateado hasta liquidar; REP diferido; semáforo y antigüedad; PUE con las 5 formas de pago y corte de caja; pasarela aprobada/rechazada; terminal sin autorización; cierre de corte; PAC Sandbox (UUID v4, CFDI40108, CFDI40103); descuento e IEPS; validación SAT del receptor; caída del PAC y reintento con corrección; cancelación 03 con reversa; reporte con 6 secciones + PDF + XLSX; CFDI impreso y ticket; alcance global de Contabilidad. |
| Unitarias Angular | `core/services/accounting.spec.ts`, `features/accounting/accounting-page.spec.ts`, `features/sales/pages/sales-page/sales-page.spec.ts` | Semáforo, score, nombre de descarga, exportación PDF/Excel, timbrado y cancelación, monitor fiscal, CxC, flujo de crédito con evaluación y bloqueo $90k/$100k. |
| E2E real | `Digipac/e2e/run-accounting-e2e.ps1` + `accounting.e2e.mjs` | 16 pasos contra API + SQL Server reales (base aislada `DIGIPAC_E2E`, migraciones al arranque, seed). |

Totales de la 1.0.1 Beta: backend **383/383** y frontend **206/206** en 38 archivos. `accounting-page.spec.ts` comprueba que
el detalle del CFDI se abre en la fila siguiente al comprobante (`.detail-row`) y que «Ocultar» lo cierra
([ValidacionYPruebas.md §10](ValidacionYPruebas.md#10-verificación-de-la-versión-101-beta-19112026)). El conteo por clase
de esta tabla es el del 17/11/2026, y ValidacionYPruebas §1 registra el más reciente.

```powershell
powershell -ExecutionPolicy Bypass -File Digipac/e2e/run-accounting-e2e.ps1            # Auto: local o contenedor
powershell -ExecutionPolicy Bypass -File Digipac/e2e/run-accounting-e2e.ps1 -Runtime Docker -KeepDatabase
```

---

## 10.1 Cambios del 17/11/2026 (área comercial)

- **Menú:** «Contabilidad y facturación» pasó del área Administración al área **Comercial** del panel principal (numeración
  secuencial del área), junto a Ventas, Órdenes, Clientes, Listas de precios y Dashboard de ventas.
- **Crédito con autorización:** los cambios de crédito en el perfil fiscal (`PUT /api/accounting/customers/{id}`) ya no se
  aplican directo: generan una solicitud **Pendiente de validación** que solo Administración o Dirección autorizan
  (`/api/credit-lines/{id}/approve|reject`). Ver [Comercial.md §2](Comercial.md#2-clientes).
- **Tacómetro de riesgo:** la evaluación de crédito muestra un tacómetro verde/amarillo/rojo (`app-risk-gauge`) además de la
  barra de score.
- **Tarjetas:** los pagos guardan solo `************1234` (`SalesPayment.MaskedCardNumber`, máx. 19) y la referencia se
  limpia de cualquier número de tarjeta completo.
- **Cotizaciones:** la factura de una cotización convertida es la de la venta resultante (mismo flujo PUE/PPD).

## 10.2 Cambios del 18/11/2026: idempotencia, devoluciones, conciliación y autorización de buró

### Timbrado idempotente

```mermaid
sequenceDiagram
  participant S as CfdiService
  participant DB as SQL Server
  participant PAC
  S->>DB: guarda IdempotencyKey (SHA-256) + intento ANTES de llamar al PAC
  alt es un reintento
    S->>PAC: ConsultarAsync(clave)
    PAC-->>S: timbrado previo (mismo UUID) → se aplica sin timbrar otra vez
  end
  S->>PAC: TimbrarAsync(xml, clave) — encabezado Idempotency-Key en el adaptador REST
  PAC-->>S: UUID (si la clave ya existía, el mismo UUID)
  S->>DB: Stamped + UUID + XML
```

Si el proceso cae después de que el PAC timbró y antes de guardar el UUID, la factura queda con la clave y el intento
registrados; el `CfdiStampingWorker` (o el reintento manual) consulta al PAC y recupera el timbrado. El PAC Sandbox
deriva el UUID de la clave, así que incluso tras reiniciar el servidor el mismo comprobante recibe el mismo UUID.

### Devoluciones, notas de crédito (CFDI E) y reembolsos

`Contabilidad → Devoluciones y notas de crédito` (y `POST /api/sales/orders/{id}/returns`, política `SalesReturns`):

| Paso | Regla |
|---|---|
| Requisitos | La factura de ingreso debe estar **timbrada** (si está en error, primero se corrige; si está cancelada, no admite nota). Cantidades ≤ vendido − ya devuelto. |
| Importe | Proporcional a la partida; la última devolución de una partida toma el remanente exacto para que lo devuelto sume lo facturado. El cargo por entrega fuera de zona no se devuelve. |
| Dinero | Lo devuelto primero reduce lo que el cliente aún debe (CxC); solo lo cobrado de más se reembolsa: efectivo (descuenta el corte de caja abierto de la sucursal), SPEI o reverso a la tarjeta (con referencia). |
| Inventario | Lo que seguía apartado se libera; lo que ya salió del almacén vuelve a existencia con su costo promedio (`InventoryMovementType.Return`). |
| CFDI | Tipo **E**, serie `Company:CreditNoteSerie` (NC), MetodoPago PUE, `CfdiRelacionados TipoRelacion="01"` con el UUID original, uso G02 (S01 para público en general). |
| Póliza | Egreso: cargo a 402.01 Devoluciones sobre ventas e IVA/IEPS (cobrado/no cobrado en proporción), abono a caja/bancos por lo reembolsado y a clientes por lo aplicado a la CxC. |

Todo ocurre en una transacción; la nota se timbra después del commit (si el PAC falla, el worker la reintenta).

### Conciliación bancaria y cierre de periodo

`Contabilidad → Conciliación bancaria`: se importa el CSV del estado de cuenta (fecha, descripción, referencia,
importe), cada movimiento queda con una huella para no duplicarse, y la conciliación automática empareja 1 a 1 por
importe (±0.01), fecha (−1 / +4 días) y referencia. Los depósitos por lote se concilian a mano contra varios cobros; la
diferencia (comisión) exige nota. El **cierre del periodo** solo procede cuando el mes terminó y todos sus cobros con
tarjeta o SPEI y todos sus depósitos están conciliados o excluidos con motivo; después la conciliación del mes ya no cambia.

### Autorización explícita del buró (reemplazada el 23/11/2026)

> Ya no se consulta el buró, así que la autorización ya no se exige; la tabla `AUTORIZACIONESBURO` se conserva como
> historial. Ver §10.4.

Toda consulta al buró (evaluación de crédito y reporte de buró en Clientes) exige una autorización vigente del cliente:
marca explícita, folio del formato firmado o de la aceptación digital, fecha y hora y usuario que la capturó
(`AUTORIZACIONESBURO`, vigencia `CreditBureau:ConsentValidityDays`, 1095 días por omisión). La evaluación puede
registrarla en la misma petición (`consent`) y anota la autorización en sus motivos.

### Clientes y crédito (pantalla)

La tabla usa anchos fijos, una línea secundaria por celda, orden estable (empates por Id) y paginación; editar un cliente
abre su formulario **debajo de su fila** con botón «✕ Cerrar», además de Cancelar y Guardar.

## 10.3 Cambios del 19/11/2026: datos muestra contables y correo de recuperación

### Escenarios contables listos para probar

`POST /api/dev/demo-data` (solo en Development, para IT y Dirección; el detalle está en [DatosMuestra.md](DatosMuestra.md))
crea los escenarios con los mismos servicios que la operación diaria. Por eso las pólizas cuadran y los CFDI se timbran
en Sandbox:

| Escenario | Documentos que genera | Qué probar |
|---|---|---|
| Contado con tarjeta | Venta PUE, pago `CreditCard` con `************1234` y autorización, CFDI I PUE forma 04 | XML/PDF y monitor fiscal |
| Crédito PPD | Evaluación aprobada (buró 834), CFDI I PPD, anticipo SPEI, CxC abierta, abono del 25 % con REP 2.0 | Nuevo abono parcial o liquidación desde Cuentas por cobrar |
| Venta lista para devolución | Contado en efectivo al público en general, CFDI PUE | Devolución con nota de crédito E relacionada, reembolso en el corte |
| Corte del día | Corte abierto en la Matriz con efectivo, tarjeta y SPEI | Arqueo y cierre |
| Línea pendiente | Solicitud editada de `DEMO-PEND` ($250,000 a 60 días) | Autorizar o rechazar como Dirección |

El entorno de demostración (`DIGIPAC_PRUEBA`, http://localhost:4280; ver [GuionDemo.md](GuionDemo.md)) amplía estos
escenarios con `Digipac/e2e/demo/seed_demo.py`.

En el Monitor fiscal SAT quedan CFDI en los cuatro estados, para mostrar el **detalle desplegable dentro de cada fila** (1.0.1):

| Estado | Comprobante | Qué mostrar |
|---|---|---|
| Timbrado | 16, incluidos 2 REP (P-3 y P-4) | UUID y descarga de XML y PDF |
| Error | A-18 (`DEMO-CFDI`, VENTA-000016) y A-19 (VENTA-000017), con `PAC_UNAVAILABLE` | Intentos, PAC, error y corrección del receptor. Luego «Timbrar ahora». |
| Cancelado | A-12 (`DEMO-PTE`, VENTA-000010), motivo 02 | Estatus y motivo |
| Pendiente | 0 | — |

Los dos errores se generaron con una caída simulada del PAC (`prueba_stack.ps1 up -PacOutage`). El entorno de demo
corre con `Cfdi__BackgroundStamping=false`, así que no se reintentan solos.

En Cuentas por cobrar quedan dos saldos:
- `DEMO-LIM`: $69,078, vence el 20/12/2026; es el 86 % de su línea de $80,000.
- `DEMO-FREC`: $13,754.40, vence el 03/01/2027.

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

### Correo de recuperación de contraseña

Causa raíz de que no llegara: `Email:Smtp:Host` estaba vacío en `appsettings.json` y en el `.env`. Además, con
`dotnet run` el `.env` de la raíz no se leía; solo `docker compose` lo pasaba a la API. En Development los correos se
quedaban como `.eml`.

Correcciones:
- `SmtpSettings` valida la configuración: vacíos, puerto 465 no soportado, contraseña sin usuario, remitente, STARTTLS de Gmail y espacios en la contraseña de aplicación.
- La API completa las claves vacías con `SMTP_*` del `.env` en Development.
- El arranque registra un **error** si la configuración está incompleta.
- IT tiene `GET /api/diagnostics/email` y `POST /api/diagnostics/email/test`, que explica cada falla SMTP.

Configuración paso a paso: [README.md §1](../../README.md).

En Docker, al cambiar `SMTP_*` en el `.env` de la raíz hay que recrear solo el backend con
`docker compose up -d --force-recreate --no-deps backend`; un reinicio simple no relee el `.env`. Así se aplicó en la 1.0.1 Beta.
El arranque confirma `smtp.gmail.com:587` con STARTTLS, pero el envío real sigue pendiente de probar (Pendientes M-3).
El entorno de demo (`:4280`) no recibe `SMTP_*`. Procedimiento completo en [Despliegue.md](Despliegue.md#cambiar-la-configuración-smtp-correo-de-recuperación).

## 11. Límites conocidos

Ver también [Pendientes.md](Pendientes.md) (sección «Contabilidad y facturación»).

- **Validez fiscal**: Sandbox no timbra ante el SAT; producción requiere un PAC contratado, el CSD del emisor y su
  adaptador (§8).
- **Idempotencia del timbrado**: si el proceso cae justo después de que el PAC timbra y antes de guardar el UUID, el
  reintento puede timbrar dos veces; con un PAC real conviene su consulta por folio/hash antes de reintentar.
- **Cancelar un pedido** desde Órdenes libera la reserva, cancela la CxC y los CFDI que nunca llegaron al SAT y revierte
  las pólizas; un CFDI ya timbrado queda marcado «Pedido cancelado» en el monitor para cancelarlo con motivo 03.
- **Concurrencia**: dos cajas que venden el mismo material chocan en la `RowVersion` de existencias; la venta se reintenta
  hasta 8 veces revalidando el stock (nunca sobrevende). El corte del día se abre fuera de la transacción del cobro para
  que las primeras ventas simultáneas compartan el mismo corte.
- **Captura de descuentos e IEPS** en la pantalla de Ventas: la API ya los calcula y factura; falta el campo en la UI
  y la tasa IEPS en el catálogo de materiales.
- **Abonos con pasarela en línea**: los abonos de CxC aceptan tarjeta con autorización de terminal; el cobro en línea
  solo existe en la venta.
- **Buró real**: requiere contrato con Buró de Crédito / Círculo de Crédito y la autorización firmada del cliente.

## 10.4 Historial crediticio entregado por el cliente (23/11/2026)

Se retiró la consulta automática al buró (`ICreditBureauService` y su simulador Sandbox ya no existen). El cliente
**entrega** su historial y Contabilidad o Ventas lo registran en **Clientes → ficha → Historial crediticio**:

| Dato | Regla |
|---|---|
| Documento | Reporte de Buró o de Círculo de Crédito (lo obtiene el cliente), referencias comerciales, estados de cuenta u otro |
| Folio y fecha | Folio de 3 a 100 caracteres. La fecha no puede ser futura ni tener más de `Credit:HistoryMaxReportAgeDays` (90) días. |
| Score | **Opcional** (300–850) |
| Deuda mensual externa | Se resta de la capacidad de pago |
| Dictamen | Favorable o desfavorable; si es desfavorable, las notas son obligatorias |
| PDF | Opcional, solo PDF real (firma `%PDF-`) de hasta 10 MB. Se guarda en `App_Data/credit-history/{cliente}/{guid}.pdf` (volumen de evidencias) con su SHA-256. |
| Vigencia | `Credit:HistoryValidityDays` (90 días). Gana el historial vigente más reciente. |

Evaluación (`POST /api/accounting/credit/evaluations`):
- **Sin historial vigente:** responde 422 `credit.history_required`.
- **Dictamen desfavorable:** rechaza.
- **Score menor al mínimo:** rechaza.
- **Sin score:** decide la regla de capacidad de pago.
- **Trazabilidad:** la evaluación guarda `CreditHistoryReviewId` y en sus motivos queda el documento, el folio, la fecha, el dictamen y quién lo revisó.

La línea de crédito sugerida (`POST /api/customer-directory/{id}/credit-report`, antes `bureau-report`) usa el mismo historial:
- **Sin score:** se toma el 50 % de la capacidad, a 30 días si el cliente paga a tiempo (95 %+) o a 15 si no.
- **Sin historial vigente o con dictamen desfavorable:** el cliente no califica.

Cualquier edición manual de la línea sigue quedando **pendiente de Dirección** (control de cuatro ojos).

| Ruta | Política |
|---|---|
| `GET /api/customer-directory/{id}/credit-history` | CustomersRead |
| `POST /api/customer-directory/{id}/credit-history` (multipart: campos + `attachment` PDF opcional) | CustomersWrite (IT, Ventas, Contabilidad) |
| `GET /api/customer-directory/{id}/credit-history/{historialId}/attachment` | CustomersRead |

Esquema: tabla `HISTORIALESCREDITICIOS` y columna `EVALUACIONCREDITICIA.CreditHistoryReviewId`.
- **Migración EF:** `20261123120000_AddCreditHistoryReviews`.
- **Script SQL equivalente:** `Database/006_AddCreditHistoryReviews.sql`, con su `_Rollback.sql`.
- **`DIGIPAC_PRUEBA`:** se probó el 23/11/2026 con el ciclo aplicar, re-aplicar, revertir, re-revertir y aplicar.

⚠️ La API aplica las migraciones al arrancar, así que **publicar esta versión en producción creará la tabla en
`LOGAPI_CON`**. Respalda antes la base (Pendientes V-4).

Pruebas: `CreditHistoryTests` (8), ajustes en `AccountingModuleTests`, `CommercialModuleTests` y `LogisticsMapsAndDemoTests`;
Vitest en `sales-page.spec.ts` y `operations.spec.ts`. La E2E (`accounting.e2e.mjs` C2, C3 y F2) se actualizó, pero no se ejecutó.
