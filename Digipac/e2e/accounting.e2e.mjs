// E2E del módulo de contabilidad contra la API real (SQL Server + migraciones + PAC/pasarela Sandbox).
// Uso: run-accounting-e2e.ps1 (levanta la API) o, con una API ya arriba:
//   E2E_API=http://127.0.0.1:5199/api E2E_ADMIN_USER=it@digipac.com E2E_ADMIN_PASSWORD=... node accounting.e2e.mjs
// El crédito usa el historial crediticio ENTREGADO por el cliente (ya no se consulta el buró): la prueba lo registra.

import { createHash } from 'node:crypto';
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join } from 'node:path';

const BASE = process.env.E2E_API ?? 'http://127.0.0.1:5199/api';
const MAIL_DIR = process.env.E2E_MAIL_DIR;
const ADMIN_USER = process.env.E2E_ADMIN_USER ?? 'it@digipac.com';
const ADMIN_PASSWORD = process.env.E2E_ADMIN_PASSWORD;
const UUID_V4 = /^[0-9A-F]{8}-[0-9A-F]{4}-4[0-9A-F]{3}-[89AB][0-9A-F]{3}-[0-9A-F]{12}$/;
const MERIDA = { deliveryLatitude: 20.9674, deliveryLongitude: -89.6243 };
const run = Date.now().toString(36).toUpperCase();

const results = [];
const ctx = {};

class AssertionError extends Error {}
function assert(condition, message) {
  if (!condition) throw new AssertionError(message);
}

async function step(name, fn) {
  const started = performance.now();
  try {
    await fn();
    results.push({ name, ok: true, ms: Math.round(performance.now() - started) });
    console.log(`  PASS  ${name}`);
  } catch (error) {
    results.push({ name, ok: false, ms: Math.round(performance.now() - started), error: error.message });
    console.log(`  FAIL  ${name}\n        ${error.message}`);
  }
}

async function api(method, path, { body, token = ctx.token, raw = false, headers = {} } = {}) {
  const response = await fetch(`${BASE}${path}`, {
    method,
    headers: { ...(body ? { 'Content-Type': 'application/json' } : {}), ...(token ? { Authorization: `Bearer ${token}` } : {}), ...headers },
    body: body ? JSON.stringify(body) : undefined,
  });
  const buffer = Buffer.from(await response.arrayBuffer());
  let json = null;
  if (!raw && (response.headers.get('content-type') ?? '').includes('json') && buffer.length > 0) json = JSON.parse(buffer.toString('utf8'));
  return { status: response.status, headers: response.headers, buffer, json };
}

/** Registra el historial crediticio que entregó el cliente (multipart, PDF opcional). */
async function recordHistory(customerId, fields, pdf = null) {
  const form = new FormData();
  for (const [key, value] of Object.entries(fields)) if (value !== null && value !== undefined) form.append(key, String(value));
  if (pdf) form.append('attachment', new Blob([pdf], { type: 'application/pdf' }), 'historial-e2e.pdf');
  const response = await fetch(`${BASE}/customer-directory/${customerId}/credit-history`, {
    method: 'POST', headers: { Authorization: `Bearer ${ctx.token}` }, body: form,
  });
  const buffer = Buffer.from(await response.arrayBuffer());
  return { status: response.status, buffer, json: buffer.length ? JSON.parse(buffer.toString('utf8')) : null };
}

const historyDate = () => new Date(Date.now() - 2 * 86_400_000).toISOString().slice(0, 10);

const expectStatus = (response, status, what) =>
  assert(response.status === status, `${what}: HTTP ${response.status} (esperado ${status}) ${response.buffer.toString('utf8').slice(0, 400)}`);

async function login(username, password) {
  const response = await api('POST', '/auth/login', { body: { username, password }, token: null });
  expectStatus(response, 200, `login ${username}`);
  return response.json.accessToken;
}

function sale(lines, payment, extra = {}) {
  return {
    customer: extra.customer ?? `Cliente E2E ${run}`,
    customerPhone: '9991234567',
    weight: 120,
    deliveryAddress: 'Calle 60 #500, Centro, Mérida',
    sector: 'Centro',
    scheduledDate: null,
    warehouseId: extra.warehouseId ?? ctx.main.id,
    destinationWarehouseId: null,
    customerId: extra.customerId ?? null,
    ...MERIDA,
    lines,
    payment: { amountTendered: null, reference: null, downPayment: null, downPaymentInstrument: null, ...payment },
  };
}

const line = (materialId, quantity, unitPrice, fulfillmentAction = 'Reserve') => ({ materialId, quantity, unitPrice, fulfillmentAction, supplierId: null });

/** Mismo UUID v4 que SandboxPacService.UuidFor: el PAC Sandbox deriva el UUID de la clave de idempotencia. */
function sandboxUuid(key) {
  const bytes = createHash('sha256').update(key, 'utf8').digest().subarray(0, 16);
  bytes[6] = (bytes[6] & 0x0f) | 0x40;
  bytes[8] = (bytes[8] & 0x3f) | 0x80;
  const hex = Buffer.from(bytes).toString('hex').toUpperCase();
  return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-${hex.slice(12, 16)}-${hex.slice(16, 20)}-${hex.slice(20)}`;
}

/** Texto del correo .eml (cuerpo en base64 o quoted-printable). */
function mailText(raw) {
  const [headers, ...rest] = raw.split(/\r?\n\r?\n/);
  const body = rest.join('\n\n');
  if (/Content-Transfer-Encoding:\s*base64/i.test(headers)) return Buffer.from(body.replace(/\s+/g, ''), 'base64').toString('utf8');
  if (/Content-Transfer-Encoding:\s*quoted-printable/i.test(headers)) {
    return Buffer.from(body.replace(/=\r?\n/g, '').replace(/=([0-9A-F]{2})/gi, (_, h) => String.fromCharCode(parseInt(h, 16))), 'latin1').toString('utf8');
  }
  return body;
}

async function main() {
  assert(ADMIN_PASSWORD, 'Define E2E_ADMIN_PASSWORD.');
  console.log(`E2E contabilidad contra ${BASE} (corrida ${run})`);

  await step('Login IT y catálogos SAT con PAC Sandbox', async () => {
    ctx.token = await login(ADMIN_USER, ADMIN_PASSWORD);
    const catalogs = await api('GET', '/accounting/catalogs');
    expectStatus(catalogs, 200, 'catálogos');
    assert(catalogs.json.pac.isSandbox === true, 'el PAC debe estar en Sandbox por omisión');
    assert(catalogs.json.fiscalRegimes.some((r) => r.code === '601'), 'catálogo de regímenes');
    ctx.company = catalogs.json.company;
  });

  await step('Datos semilla: sucursales, materiales y existencias', async () => {
    const warehouses = await api('GET', '/warehouses');
    expectStatus(warehouses, 200, 'almacenes');
    ctx.main = warehouses.json.find((w) => w.name === 'Matriz Mérida');
    ctx.branch = warehouses.json.find((w) => w.name === 'Sucursal Norte');
    assert(ctx.main && ctx.branch, 'faltan las sucursales del seed');
    const materials = await api('GET', '/materials?active=true');
    expectStatus(materials, 200, 'materiales');
    ctx.cement = materials.json.find((m) => m.sourceKey === 'SEED-CEM-GRIS-50');
    ctx.block = materials.json.find((m) => m.sourceKey === 'SEED-BLOCK-15');
    assert(ctx.cement && ctx.block, 'faltan materiales del seed');
  });

  // ---- A0. Concurrencia: primeras ventas simultáneas del día comparten un solo corte de caja
  await step('A0. Seis primeras ventas simultáneas en la misma sucursal: todas se guardan y comparten el corte del día', async () => {
    const responses = await Promise.all(Array.from({ length: 6 }, (_, index) =>
      api('POST', '/sales/orders', { body: sale([line(ctx.cement.id, 1, 245)], { method: 'Cash', instrument: 'Cash', amountTendered: 300 }, { customer: `Simultánea ${index}` }) })));
    for (const response of responses) expectStatus(response, 201, 'venta simultánea');
    const cuts = await api('GET', `/accounting/cash-cuts?warehouseId=${ctx.main.id}`);
    const open = cuts.json.cuts.filter((c) => c.status === 'Open');
    assert(open.length === 1 && open[0].paymentsCount === 6, `cortes abiertos ${JSON.stringify(open.map((c) => [c.sequence, c.paymentsCount]))}`);
  });

  // ---- A. Inventario: bloqueo, traspaso y reserva
  await step('A1. Sin existencia local la venta se bloquea; con stock en otra sucursal se ofrece traspaso', async () => {
    const check = await api('POST', '/sales/availability', { body: { materialId: ctx.block.id, warehouseId: ctx.branch.id, quantity: 1 } });
    expectStatus(check, 200, 'disponibilidad');
    const local = check.json.localAvailableQuantity;
    const quantity = Math.floor(local) + 1;
    const over = await api('POST', '/sales/availability', { body: { materialId: ctx.block.id, warehouseId: ctx.branch.id, quantity } });
    assert(over.json.canReserve === false && over.json.canTransfer === true, `disponibilidad ${JSON.stringify(over.json)}`);

    const blocked = await api('POST', '/sales/orders', { body: sale([line(ctx.block.id, quantity, 16)], { method: 'Cash', instrument: 'Cash', amountTendered: 999999 }, { warehouseId: ctx.branch.id }) });
    expectStatus(blocked, 409, 'venta sin existencia local');
    assert(blocked.json.errorCode === 'sales.insufficient_stock', `código ${blocked.json.errorCode}`);

    const transfer = await api('POST', '/sales/orders', { body: sale([line(ctx.block.id, quantity, 16, 'Transfer')], { method: 'Cash', instrument: 'Cash', amountTendered: 999999 }, { warehouseId: ctx.branch.id }) });
    expectStatus(transfer, 201, 'venta con traspaso');
    assert(/TR-\d{6}/.test(transfer.json.folio), `el folio debe incluir el traspaso: ${transfer.json.folio}`);
    assert(transfer.json.fiscal.invoiceStatus === 'Stamped', 'la venta con traspaso también se timbra');
    ctx.branchOrderId = transfer.json.id;

    const nowhere = await api('POST', '/sales/orders', { body: sale([line(ctx.block.id, 10_000_000, 16, 'Transfer')], { method: 'Cash', instrument: 'Cash', amountTendered: 999999999 }, { warehouseId: ctx.branch.id }) });
    expectStatus(nowhere, 409, 'sin stock en ningún almacén');
    assert(nowhere.json.errorCode === 'sales.insufficient_transfer_stock', `código ${nowhere.json.errorCode}`);
  });

  await step('A2. Cancelar el pedido libera la reserva y el monitor señala su CFDI timbrado', async () => {
    const before = await api('POST', '/sales/availability', { body: { materialId: ctx.cement.id, warehouseId: ctx.main.id, quantity: 1 } });
    const created = await api('POST', '/sales/orders', { body: sale([line(ctx.cement.id, 5, 245)], { method: 'Cash', instrument: 'Cash', amountTendered: 2000 }) });
    expectStatus(created, 201, 'venta a cancelar');
    const reserved = await api('POST', '/sales/availability', { body: { materialId: ctx.cement.id, warehouseId: ctx.main.id, quantity: 1 } });
    assert(reserved.json.localAvailableQuantity === before.json.localAvailableQuantity - 5, 'la venta reserva 5 unidades');

    const cancel = await api('PATCH', `/orders/${created.json.id}/estatus`, { body: { newStatus: 11 /* OrderStatus.Cancelled */, reason: 'Cliente desistió (E2E)', ticketReference: null, isRollback: false } });
    expectStatus(cancel, 200, 'cancelación del pedido');
    const released = await api('POST', '/sales/availability', { body: { materialId: ctx.cement.id, warehouseId: ctx.main.id, quantity: 1 } });
    assert(released.json.localAvailableQuantity === before.json.localAvailableQuantity, 'la reserva se libera al cancelar');

    const monitor = await api('GET', '/accounting/invoices?pageSize=200');
    const invoice = monitor.json.items.find((i) => i.deliveryOrderId === created.json.id);
    assert(invoice && invoice.status === 'Stamped' && invoice.orderCancelled === true, `monitor ${JSON.stringify(invoice)}`);
    const pay = await api('POST', `/sales/orders/${created.json.id}/payments`, { body: { instrument: 'Cash', amount: 1, amountTendered: 1, reference: null, notes: null } });
    assert(pay.status === 409 || pay.status === 422, `abono a pedido cancelado: HTTP ${pay.status}`);
  });

  // ---- B. Contado (PUE)
  await step('B1. Contado con tarjeta de crédito en terminal física: PUE timbrada, forma 04, XML y PDF', async () => {
    const response = await api('POST', '/sales/orders', { body: sale([line(ctx.cement.id, 2, 245)], { method: 'Card', instrument: 'CreditCard', cardEntryMode: 'Terminal', reference: '883421' }) });
    expectStatus(response, 201, 'venta con tarjeta');
    const fiscal = response.json.fiscal;
    assert(fiscal.paymentMethodCode === 'PUE' && fiscal.invoiceStatus === 'Stamped', `fiscal ${JSON.stringify(fiscal)}`);
    assert(UUID_V4.test(fiscal.invoiceUuid), `UUID inválido ${fiscal.invoiceUuid}`);
    ctx.pueInvoiceId = fiscal.invoiceId;

    const xml = await api('GET', `/accounting/invoices/${fiscal.invoiceId}/xml`, { raw: true });
    expectStatus(xml, 200, 'XML');
    const text = xml.buffer.toString('utf8');
    assert(text.includes('TimbreFiscalDigital') && text.includes('FormaPago="04"') && text.includes('Version="4.0"'), 'XML CFDI 4.0 timbrado con forma 04');
    assert((xml.headers.get('content-disposition') ?? '').includes(fiscal.invoiceUuid), 'el nombre del XML lleva el UUID');

    const pdf = await api('GET', `/accounting/invoices/${fiscal.invoiceId}/pdf`, { raw: true });
    expectStatus(pdf, 200, 'PDF');
    assert(pdf.headers.get('content-type') === 'application/pdf' && pdf.buffer.subarray(0, 8).toString() === '%PDF-1.4', 'PDF válido');
  });

  await step('B2. Débito, SPEI, monedero y efectivo generan la forma de pago SAT correcta', async () => {
    const cases = [
      [{ method: 'Card', instrument: 'DebitCard', cardEntryMode: 'Terminal', reference: '552211' }, '28'],
      [{ method: 'Cash', instrument: 'BankTransfer', reference: 'SPEI-E2E-001' }, '03'],
      [{ method: 'Cash', instrument: 'ElectronicWallet', reference: 'MON-7781' }, '05'],
      [{ method: 'Cash', instrument: 'Cash', amountTendered: 1000 }, '01'],
    ];
    for (const [payment, form] of cases) {
      const response = await api('POST', '/sales/orders', { body: sale([line(ctx.cement.id, 1, 245)], payment) });
      expectStatus(response, 201, `venta ${payment.instrument}`);
      const xml = await api('GET', `/accounting/invoices/${response.json.fiscal.invoiceId}/xml`, { raw: true });
      assert(xml.buffer.toString('utf8').includes(`FormaPago="${form}"`), `${payment.instrument} debe facturarse con forma ${form}`);
    }
  });

  await step('B3. Pasarela Sandbox: tarjeta rechazada bloquea la venta; aprobada captura autorización', async () => {
    const declined = await api('POST', '/sales/orders', { body: sale([line(ctx.cement.id, 1, 245)], { method: 'Card', instrument: 'CreditCard', cardEntryMode: 'Gateway', gatewayToken: 'tok_chargeDeclined' }) });
    expectStatus(declined, 422, 'tarjeta rechazada');
    assert(declined.json.errorCode === 'payment.declined', `código ${declined.json.errorCode}`);

    const approved = await api('POST', '/sales/orders', { body: sale([line(ctx.cement.id, 1, 245)], { method: 'Card', instrument: 'CreditCard', cardEntryMode: 'Gateway', gatewayToken: 'tok_visa' }) });
    expectStatus(approved, 201, 'tarjeta aprobada');
    assert(/^\d{6}$/.test(approved.json.payments[0].reference), 'la autorización de la pasarela queda como referencia');
  });

  // ---- C. Crédito (PPD), buró y CxC
  await step('C1. Alta de clientes fiscales candidatos a crédito', async () => {
    const good = await api('POST', '/accounting/customers', { body: {
      customerCode: `E2E-${run}`, legalName: 'CONSTRUCTORA E2E', taxId: 'CEE101010AA1', fiscalRegime: '601', cfdiUse: 'G01', fiscalPostalCode: '97000',
      contactName: 'Compras', phone: '9991112233', email: 'compras@e2e.test', defaultDeliveryAddress: 'Calle 1', isCreditCandidate: true,
      creditLimit: null, creditDays: 30, declaredMonthlyIncome: 90000,
    } });
    expectStatus(good, 201, 'cliente con buen score');
    ctx.customer = good.json;
    assert(good.json.fiscalProblems.length === 0, `perfil fiscal con problemas: ${good.json.fiscalProblems}`);
    assert(good.json.isCreditCandidate === false, 'el crédito capturado a mano no se aplica sin autorización');

    const risky = await api('POST', '/accounting/customers', { body: {
      customerCode: `E2E-LOW-${run}`, legalName: 'RIESGOSA E2E', taxId: 'LSC101010BB2', fiscalRegime: '601', cfdiUse: 'G03', fiscalPostalCode: '97000',
      contactName: null, phone: null, email: null, defaultDeliveryAddress: null, isCreditCandidate: true, creditLimit: null, creditDays: 30, declaredMonthlyIncome: 500000,
    } });
    expectStatus(risky, 201, 'cliente con score bajo');
    ctx.risky = risky.json;

    const invalid = await api('POST', '/accounting/customers', { body: { legalName: 'X', taxId: 'CEE101010AA1', fiscalRegime: '612', cfdiUse: 'G01', fiscalPostalCode: '970', creditDays: 30, isCreditCandidate: false } });
    expectStatus(invalid, 400, 'perfil fiscal inválido');
  });

  await step('C1b. Línea de crédito «Pendiente de validación»: IT no autoriza; Dirección (solo lectura) sí, y se aplica', async () => {
    const pending = await api('GET', '/credit-lines?status=Pending');
    expectStatus(pending, 200, 'solicitudes pendientes');
    const requests = pending.json.filter((r) => r.customerId === ctx.customer.id || r.customerId === ctx.risky.id);
    assert(requests.length === 2, `solicitudes pendientes de los clientes E2E: ${requests.length}`);

    const byIt = await api('POST', `/credit-lines/${requests[0].id}/approve`, { body: { notes: null } });
    expectStatus(byIt, 403, 'IT autorizando crédito');

    ctx.password = `E2e#${run}Segura!`;
    const direction = await api('POST', '/users', { body: { username: `direccion.${run}`.toLowerCase(), password: ctx.password, role: 'Direction', email: null, warehouseId: null } });
    assert(direction.status === 201 || direction.status === 200, `alta Dirección: HTTP ${direction.status} ${direction.buffer.toString('utf8').slice(0, 300)}`);
    ctx.directionToken = await login(`direccion.${run}`.toLowerCase(), ctx.password);
    expectStatus(await api('POST', '/sales/orders', { token: ctx.directionToken, body: sale([line(ctx.cement.id, 1, 245)], { method: 'Cash', instrument: 'Cash', amountTendered: 300 }) }), 403, 'Dirección sigue en solo lectura para vender');

    for (const request of requests) {
      const approved = await api('POST', `/credit-lines/${request.id}/approve`, { token: ctx.directionToken, body: { notes: 'Autorizado por Dirección (E2E)' } });
      expectStatus(approved, 200, 'Dirección autoriza');
      assert(approved.json.status === 'Approved', `estado ${approved.json.status}`);
    }
    const customers = await api('GET', `/customer-directory?search=${encodeURIComponent('E2E')}`);
    const applied = customers.json.find((c) => c.id === ctx.customer.id);
    assert(applied && applied.isCreditCandidate === true && applied.creditDays === 30 && applied.pendingCreditRequestId === null, `crédito aplicado ${JSON.stringify(applied)}`);
  });

  await step('C2. Historial entregado: $100,000 contra ingreso de $90,000 se limita a $90,000 y la venta a crédito se rechaza', async () => {
    const noHistory = await api('POST', '/accounting/credit/evaluations', { body: { customerId: ctx.customer.id, requestedAmount: 100000, declaredMonthlyIncome: 90000 } });
    expectStatus(noHistory, 422, 'crédito sin historial entregado');
    assert(noHistory.json.errorCode === 'credit.history_required', `código ${noHistory.json.errorCode}`);
    const history = await recordHistory(ctx.customer.id, { documentType: 'CustomerReport', documentReference: `BC-${run}-1`, reportDate: historyDate(),
      score: 720, externalMonthlyDebt: 0, verdict: 'Favorable', notes: 'Reporte de Buró que trajo el cliente (E2E).' }, Buffer.from('%PDF-1.4\n% E2E\n%%EOF'));
    expectStatus(history, 200, 'historial entregado');
    assert(history.json.isCurrent && history.json.hasAttachment && history.json.score === 720, `historial ${JSON.stringify(history.json)}`);
    ctx.historyId = history.json.id;
    const evaluation = await api('POST', '/accounting/credit/evaluations', { body: { customerId: ctx.customer.id, requestedAmount: 100000, declaredMonthlyIncome: 90000 } });
    expectStatus(evaluation, 200, 'evaluación');
    assert(evaluation.json.decision === 'Limited' && evaluation.json.maxApprovedAmount === 90000, `decisión ${JSON.stringify(evaluation.json)}`);
    assert(evaluation.json.score === 720 && evaluation.json.creditHistoryReviewId === ctx.historyId, `score/historial ${JSON.stringify(evaluation.json)}`);
    ctx.evaluationId = evaluation.json.id;

    const rejected = await api('POST', '/sales/orders', { body: sale([line(ctx.cement.id, 1, 86206.9)],
      { method: 'Credit', creditEvaluationId: ctx.evaluationId }, { customerId: ctx.customer.id, customer: 'CONSTRUCTORA E2E' }) });
    expectStatus(rejected, 422, 'crédito por encima de la capacidad');
    assert(rejected.json.errorCode === 'credit.exceeds_approval', `código ${rejected.json.errorCode}`);
  });

  await step('C3. Score bajo en el historial entregado rechaza el crédito', async () => {
    const history = await recordHistory(ctx.risky.id, { documentType: 'CirculoReport', documentReference: `CC-${run}-2`, reportDate: historyDate(),
      score: 520, externalMonthlyDebt: 3000, verdict: 'Favorable' });
    expectStatus(history, 200, 'historial score bajo');
    const evaluation = await api('POST', '/accounting/credit/evaluations', { body: { customerId: ctx.risky.id, requestedAmount: 5000, declaredMonthlyIncome: null } });
    expectStatus(evaluation, 200, 'evaluación score bajo');
    assert(evaluation.json.decision === 'Rejected' && evaluation.json.score === 520, `decisión ${JSON.stringify(evaluation.json)}`);
  });

  await step('C4. Con anticipo de $10,000 la venta PPD se timbra y $90,000 pasan a CxC con vencimiento a 30 días', async () => {
    const response = await api('POST', '/sales/orders', { body: sale([line(ctx.cement.id, 1, 86206.9)],
      { method: 'Credit', creditEvaluationId: ctx.evaluationId, downPayment: 10000, downPaymentInstrument: 'BankTransfer', reference: 'SPEI-ANT-01' },
      { customerId: ctx.customer.id, customer: 'CONSTRUCTORA E2E' }) });
    expectStatus(response, 201, 'venta a crédito');
    assert(response.json.total === 100000 && response.json.balanceDue === 90000, `importes ${response.json.total}/${response.json.balanceDue}`);
    const fiscal = response.json.fiscal;
    assert(fiscal.paymentMethodCode === 'PPD' && fiscal.invoiceStatus === 'Stamped' && UUID_V4.test(fiscal.invoiceUuid), `fiscal ${JSON.stringify(fiscal)}`);
    const created = new Date(response.json.createdAt);
    const days = Math.round((new Date(fiscal.dueDate) - new Date(created.toISOString().slice(0, 10))) / 86400000);
    assert(days >= 29 && days <= 31, `vencimiento a 30 días (llegó ${days})`);
    assert(fiscal.complements.length === 1 && fiscal.complements[0].complementStatus === 'Stamped', 'REP del anticipo timbrado');
    ctx.creditOrderId = response.json.id;
    ctx.receivableId = fiscal.receivableId;
    ctx.ppdUuid = fiscal.invoiceUuid;

    const ticket = await api('GET', `/accounting/sales/${ctx.creditOrderId}/ticket`, { raw: true });
    expectStatus(ticket, 200, 'ticket');
    assert(ticket.buffer.toString('latin1').includes('Ticket de venta parcial'), 'ticket de venta parcial en PDF');

    const reuse = await api('POST', '/sales/orders', { body: sale([line(ctx.cement.id, 1, 100)],
      { method: 'Credit', creditEvaluationId: ctx.evaluationId }, { customerId: ctx.customer.id }) });
    expectStatus(reuse, 409, 'evaluación ya usada');
  });

  await step('C5. Abono en CxC genera y timbra el complemento de pago (REP 2.0)', async () => {
    const response = await api('POST', `/accounting/receivables/${ctx.receivableId}/payments`, { body: {
      instrument: 'DebitCard', amount: 40000, amountTendered: null, reference: 'AUT-5521', notes: null, generateComplement: true,
    } });
    expectStatus(response, 200, 'abono');
    assert(response.json.balance === 50000 && response.json.semaphore === 'Current', `saldo ${response.json.balance} ${response.json.semaphore}`);
    const rep = response.json.payments.find((p) => p.partialityNumber === 2);
    assert(rep && rep.complementStatus === 'Stamped' && UUID_V4.test(rep.complementUuid), `REP ${JSON.stringify(rep)}`);

    const xml = await api('GET', `/accounting/invoices/${rep.complementInvoiceId}/xml`, { raw: true });
    const text = xml.buffer.toString('utf8');
    assert(text.includes('pago20:Pagos') && text.includes(`IdDocumento="${ctx.ppdUuid}"`), 'REP relacionado con la factura PPD');
    assert(text.includes('ImpSaldoAnt="90000.00"') && text.includes('ImpSaldoInsoluto="50000.00"') && text.includes('FormaDePagoP="28"'), 'saldos del REP');
  });

  // ---- D. Monitor, corte, pólizas y reporte
  await step('D1. Monitor fiscal: nada pendiente ni con error; cancelación con motivo SAT', async () => {
    const page = await api('GET', '/accounting/invoices?pageSize=200');
    expectStatus(page, 200, 'monitor');
    assert(page.json.counts.pending === 0 && page.json.counts.error === 0, `pendientes/errores ${JSON.stringify(page.json.counts)}`);
    assert(page.json.counts.stamped >= 10, `timbradas ${page.json.counts.stamped}`);

    const cancel = await api('POST', `/accounting/invoices/${ctx.pueInvoiceId}/cancel`, { body: { reason: '02', replacementUuid: null } });
    expectStatus(cancel, 200, 'cancelación');
    assert(cancel.json.status === 'Cancelled', 'CFDI cancelado');
  });

  await step('D2. Corte de caja por sucursal y método de pago; cierre con arqueo', async () => {
    const summary = await api('GET', '/accounting/cash-cuts');
    expectStatus(summary, 200, 'corte de caja');
    const t = summary.json.totals;
    assert(t.creditCard > 0 && t.debitCard > 0 && t.transfer > 0 && t.wallet > 0 && t.cash > 0, `totales ${JSON.stringify(t)}`);
    const cut = summary.json.cuts.find((c) => c.status === 'Open' && c.warehouseId === ctx.main.id);
    const closed = await api('POST', `/accounting/cash-cuts/${cut.id}/close`, { body: { countedCash: cut.cash, notes: 'Arqueo E2E' } });
    expectStatus(closed, 200, 'cierre de corte');
    assert(closed.json.status === 'Closed' && closed.json.cashDifference === 0, `cierre ${JSON.stringify(closed.json)}`);
  });

  await step('D3. Pólizas automáticas cuadradas (cargo = abono)', async () => {
    const entries = await api('GET', '/accounting/entries');
    expectStatus(entries, 200, 'pólizas');
    assert(entries.json.length >= 10, `pólizas ${entries.json.length}`);
    assert(entries.json.every((e) => e.isBalanced), 'todas las pólizas deben cuadrar');
    assert(entries.json.some((e) => e.lines.some((l) => l.accountCode === '105.01')), 'póliza de clientes (CxC)');
  });

  await step('D4. Reporte contable y fiscal con las 6 secciones; descarga PDF y Excel', async () => {
    const report = await api('GET', '/accounting/reports/fiscal');
    expectStatus(report, 200, 'reporte');
    const r = report.json;
    assert(r.header.rfc === ctx.company.rfc && r.header.fiscalRegimeLabel.startsWith('601'), 'encabezado fiscal');
    assert(r.income.iva > 0 && r.income.netSales > 0 && r.income.creditSales >= 100000, `ingresos ${JSON.stringify(r.income)}`);
    assert(r.cfdi.stampedPue >= 6 && r.cfdi.stampedPpd >= 1 && r.cfdi.cancelled >= 1 && r.cfdi.paymentComplements >= 2, `cfdi ${JSON.stringify({ ...r.cfdi, invoices: r.cfdi.invoices.length })}`);
    const aging = r.aging.customers.find((c) => c.rfc === 'CEE101010AA1');
    assert(aging && aging.current === 50000 && aging.risk === 'Green', `antigüedad ${JSON.stringify(aging)}`);
    assert(r.collections.totals.total > 0 && r.collections.cuts.length >= 2, 'recaudación por método');
    assert(r.complements.filter((c) => c.customerRfc === 'CEE101010AA1').length === 2, 'relación de REP');

    const pdf = await api('GET', '/accounting/reports/fiscal/export?format=pdf', { raw: true });
    expectStatus(pdf, 200, 'reporte PDF');
    assert(pdf.headers.get('content-type') === 'application/pdf', `content-type ${pdf.headers.get('content-type')}`);
    assert(pdf.buffer.subarray(0, 8).toString() === '%PDF-1.4' && pdf.buffer.length > 4000, `PDF de ${pdf.buffer.length} bytes`);
    assert(/filename=.*reporte-fiscal_.*\.pdf/.test(pdf.headers.get('content-disposition') ?? ''), 'nombre del PDF');
    const pdfText = pdf.buffer.toString('latin1');
    for (const section of ['1. Encabezado fiscal', '2. Resumen de ingresos', '3. Control de facturaci', '4. Antig', '5. Corte y recaudaci', '6. Relaci']) {
      assert(pdfText.includes(section), `falta la sección «${section}» en el PDF`);
    }

    const xlsx = await api('GET', '/accounting/reports/fiscal/export?format=xlsx', { raw: true });
    expectStatus(xlsx, 200, 'reporte Excel');
    assert(xlsx.headers.get('content-type') === 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet', 'content-type Excel');
    assert(xlsx.buffer.subarray(0, 2).toString() === 'PK', 'Excel (zip OOXML) válido');

    const bad = await api('GET', '/accounting/reports/fiscal/export?format=doc', { raw: true });
    expectStatus(bad, 400, 'formato inválido');
  });


  // ---- F. Comercial: cotización → venta → factura, buró y tarjeta enmascarada
  await step('F1. Cotización → venta → CFDI: precios congelados, tarjeta guardada como ************1234', async () => {
    const stock = await api('GET', `/sales/stock?warehouseId=${ctx.main.id}`);
    expectStatus(stock, 200, 'existencias del almacén');
    const cement = stock.json.find((item) => item.materialId === ctx.cement.id);
    assert(cement && cement.available >= 3, `existencia del cemento en Matriz ${JSON.stringify(cement)}`);

    const quote = await api('POST', '/sales/quotes', { body: { customerId: ctx.customer.id, warehouseId: ctx.main.id, validDays: 15, notes: 'E2E',
      lines: [{ materialId: ctx.cement.id, quantity: 3, unitPrice: 240, discountAmount: null }] } });
    expectStatus(quote, 201, 'cotización');
    assert(/^COT-\d{6}$/.test(quote.json.folio) && quote.json.status === 'Draft' && quote.json.total === 835.2, `cotización ${JSON.stringify(quote.json)}`);

    const converted = await api('POST', `/sales/quotes/${quote.json.id}/convert`, { body: {
      customer: 'CONSTRUCTORA E2E', customerPhone: '9991112233', weight: 150, deliveryAddress: 'Calle 60 #500, Centro, Mérida', sector: 'Centro',
      scheduledDate: null, ...MERIDA, destinationWarehouseId: null, fulfillment: [],
      payment: { method: 'Card', instrument: 'CreditCard', cardEntryMode: 'Terminal', reference: '771234', cardNumber: '4111 1111 1111 1234',
        amountTendered: null, downPayment: null, downPaymentInstrument: null },
    } });
    expectStatus(converted, 200, 'conversión a venta');
    const saleResult = converted.json;
    assert(saleResult.total === 835.2 && saleResult.lines[0].unitPrice === 240, `importes de la venta ${saleResult.total}`);
    assert(saleResult.fiscal.invoiceStatus === 'Stamped' && saleResult.fiscal.paymentMethodCode === 'PUE', `fiscal ${JSON.stringify(saleResult.fiscal)}`);
    const payment = saleResult.payments[0];
    assert(payment.maskedCardNumber === '************1234' && !JSON.stringify(saleResult).includes('4111'), `tarjeta ${JSON.stringify(payment)}`);
    const xml = await api('GET', `/accounting/invoices/${saleResult.fiscal.invoiceId}/xml`, { raw: true });
    assert(xml.buffer.toString('utf8').includes('Rfc="CEE101010AA1"'), 'la factura se emite al RFC del cliente cotizado');

    const after = await api('GET', `/sales/quotes/${quote.json.id}`);
    assert(after.json.status === 'Converted' && after.json.convertedOrderId === saleResult.id && after.json.invoiceStatus === 'Stamped', `cotización ${JSON.stringify(after.json)}`);
    const again = await api('POST', `/sales/quotes/${quote.json.id}/convert`, { body: { customer: 'X', customerPhone: '9991112233', weight: 1, deliveryAddress: 'Calle 1', sector: 'Centro',
      payment: { method: 'Cash', instrument: 'Cash', amountTendered: 2000, reference: null, downPayment: null, downPaymentInstrument: null } } });
    expectStatus(again, 409, 'segunda conversión');
  });

  await step('F2. Historial entregado: reporte de comportamiento, tacómetro, línea sugerida y PDF; edición manual queda pendiente', async () => {
    const report = await api('POST', `/customer-directory/${ctx.customer.id}/credit-report`, { body: {} });
    expectStatus(report, 200, 'reporte de crédito');
    assert(report.json.score === 720 && report.json.risk === 'Green' && report.json.suggestion.eligible === true, `reporte ${JSON.stringify(report.json.suggestion)}`);
    assert(report.json.creditHistory?.id === ctx.historyId, `historial vigente ${JSON.stringify(report.json.creditHistory)}`);
    const pdf = await api('GET', `/customer-directory/${ctx.customer.id}/credit-history/${ctx.historyId}/attachment`, { raw: true });
    expectStatus(pdf, 200, 'PDF del historial');
    assert(pdf.buffer.subarray(0, 5).toString() === '%PDF-', 'el adjunto debe ser el PDF entregado');
    const legacy = await api('POST', `/customer-directory/${ctx.customer.id}/bureau-report`, { body: {} });
    expectStatus(legacy, 404, 'la consulta automática al buró ya no existe');
    const risky = await api('POST', `/customer-directory/${ctx.risky.id}/credit-report`, { body: {} });
    assert(risky.json.risk === 'Red' && risky.json.suggestion.eligible === false, `riesgo ${risky.json.risk}`);

    const manual = await api('POST', `/customer-directory/${ctx.customer.id}/credit-line`, { body: { limit: report.json.suggestion.suggestedLimit + 50000, days: 45, reason: 'Cliente histórico (E2E)' } });
    expectStatus(manual, 200, 'solicitud manual');
    assert(manual.json.status === 'Pending', `estado ${manual.json.status}`);
    const rejected = await api('POST', `/credit-lines/${manual.json.id}/reject`, { token: ctx.directionToken, body: { notes: 'Sin historial suficiente' } });
    expectStatus(rejected, 200, 'Dirección rechaza');
    assert(rejected.json.status === 'Rejected', `estado ${rejected.json.status}`);
  });

  await step('F3. Inventario: baja masiva en vista previa, confirmación obligatoria, auditoría e insumos de oficina', async () => {
    const preview = await api('POST', '/materials/bulk-delete', { body: { materialIds: [ctx.cement.id, ctx.block.id], dryRun: true } });
    expectStatus(preview, 200, 'vista previa de baja masiva');
    assert(preview.json.dryRun === true && preview.json.blocked === 2, `con existencia se bloquean ${JSON.stringify(preview.json)}`);
    const unconfirmed = await api('POST', '/materials/bulk-delete', { body: { materialIds: [ctx.cement.id], dryRun: false } });
    expectStatus(unconfirmed, 400, 'baja sin confirmación');

    const audit = await api('GET', `/inventory/audit?warehouseId=${ctx.main.id}`);
    expectStatus(audit, 200, 'auditoría');
    const row = audit.json.rows.find((r) => r.materialId === ctx.cement.id);
    assert(row && row.movementsInPeriod > 0 && row.lastMovementUserId, `trazabilidad ${JSON.stringify(row)}`);
    const exported = await api('GET', `/inventory/audit/export?warehouseId=${ctx.main.id}`, { raw: true });
    assert(exported.status === 200 && exported.buffer.subarray(0, 2).toString() === 'PK', 'auditoría en Excel');

    const supply = await api('POST', '/office-supplies', { body: { code: `PAP-${run}`, name: 'Hojas carta E2E', category: 'Papelería', unitOfMeasure: 'PAQ', minimumQuantity: 2, location: 'Recepción', isActive: true } });
    expectStatus(supply, 200, 'alta de insumo');
    await api('POST', `/office-supplies/${supply.json.id}/movements`, { body: { type: 'Entry', quantity: 10, area: null, notes: null } });
    const issue = await api('POST', `/office-supplies/${supply.json.id}/movements`, { body: { type: 'Issue', quantity: 9, area: 'Ventas', notes: null } });
    assert(issue.status === 200 && issue.json.quantity === 1 && issue.json.isLow === true, `salida ${JSON.stringify(issue.json)}`);
  });

  // ---- G. Logística: pedidos en ruta con todas sus paradas
  await step('G1. Ruteo: cada pedido liberado aparece como parada con secuencia continua y regreso al almacén', async () => {
    const created = [];
    for (const [index, address] of ['Calle 60 #500, Centro, Mérida', 'Calle 60 #500, Centro, Mérida', 'Calle 21 #100, Itzimná, Mérida'].entries()) {
      const response = await api('POST', '/sales/orders', { body: { ...sale([line(ctx.cement.id, 1, 245)], { method: 'Cash', instrument: 'Cash', amountTendered: 300 },
        { customer: `Ruta ${run}-${index}` }), deliveryAddress: address } });
      expectStatus(response, 201, 'venta para ruta');
      created.push(response.json.id);
    }
    for (const id of created) {
      for (let hop = 0; hop < 4; hop++) {
        const order = await api('GET', `/orders/${id}`);
        if (order.json?.status === 19 || order.json?.status === 'PendingRouting') break;
        const moved = await api('POST', `/workflow/orders/${id}/actions/approve`, { body: { reason: null, comments: 'E2E ruteo' } });
        expectStatus(moved, 200, `avance de workflow del pedido ${id}`);
      }
    }
    const vehicle = await api('POST', '/vehicles', { body: { name: `Unidad E2E ${run}`, brand: 'Isuzu', model: 'ELF', licensePlate: `E2E-${run}`.slice(0, 15), capacity: 5000, isAvailable: true, warehouseId: ctx.main.id } });
    assert(vehicle.status === 200 || vehicle.status === 201, `alta de unidad: HTTP ${vehicle.status} ${vehicle.buffer.toString('utf8').slice(0, 200)}`);

    const plan = await api('POST', '/route/plan', { body: { date: new Date().toISOString(), returnWarehouseId: ctx.main.id, originWarehouseId: ctx.main.id } });
    expectStatus(plan, 200, 'plan de rutas');
    const stops = plan.json.routePlans.flatMap((route) => route.stops);
    for (const id of created) assert(stops.some((stop) => stop.orderId === id), `el pedido ${id} no quedó como parada: ${plan.json.message}`);
    for (const route of plan.json.routePlans) {
      const sequences = route.stops.map((stop) => stop.sequence);
      assert(sequences.every((value, index) => value === index + 1), `secuencia de paradas ${sequences}`);
      assert(route.returnWarehouseId === ctx.main.id, 'la ruta regresa al almacén indicado');
    }
  });

  // ---- H. Sucursales, devoluciones, idempotencia, conciliación, zonas y contraseña
  await step('H1. Sucursales: IT y Dirección las crean desde la API; Ventas no; el contexto aísla la operación', async () => {
    const branch = (code, serie, extra = {}) => ({ code, name: `Sucursal ${code}`, address: 'Calle 50 #100, Caucel, Mérida', city: 'Mérida', state: 'Yucatán',
      postalCode: '97314', latitude: 21.0123, longitude: -89.7012, invoiceSerie: serie, mainWarehouseId: null, createMainWarehouse: true, isActive: true, ...extra });
    const byIt = await api('POST', '/branches', { body: branch(`P${run}`.slice(0, 12), `P${run}`.slice(0, 12)) });
    expectStatus(byIt, 201, 'sucursal creada por IT');
    assert(byIt.json.mainWarehouseName && byIt.json.invoiceSerie === `P${run}`.slice(0, 12), `sucursal ${JSON.stringify(byIt.json)}`);
    ctx.newBranch = byIt.json;

    const byDirection = await api('POST', '/branches', { token: ctx.directionToken, body: branch(`D${run}`.slice(0, 12), `D${run}`.slice(0, 12), { createMainWarehouse: false, mainWarehouseId: ctx.main.id }) });
    expectStatus(byDirection, 201, 'sucursal creada por Dirección (solo lectura con excepción documentada)');
    const duplicate = await api('POST', '/branches', { body: branch(`X${run}`.slice(0, 12), `P${run}`.slice(0, 12)) });
    expectStatus(duplicate, 409, 'serie fiscal repetida');

    const cashier = await api('POST', '/users', { body: { username: `cajero.${run}`.toLowerCase(), password: ctx.password, role: 'Sales', email: null, warehouseId: ctx.newBranch.id } });
    assert(cashier.status === 201 || cashier.status === 200, `alta de cajero: HTTP ${cashier.status}`);
    ctx.cashierToken = await login(`cajero.${run}`.toLowerCase(), ctx.password);
    expectStatus(await api('GET', '/branches', { token: ctx.cashierToken }), 403, 'Ventas en el módulo de sucursales');
    const own = await api('GET', '/branches/context', { token: ctx.cashierToken });
    assert(own.json.canSwitch === false && own.json.branches.length === 1 && own.json.branches[0].id === ctx.newBranch.id, `contexto del cajero ${JSON.stringify(own.json)}`);
    const foreign = await api('POST', '/sales/orders', { token: ctx.cashierToken, body: sale([line(ctx.cement.id, 1, 245)], { method: 'Cash', instrument: 'Cash', amountTendered: 300 }) });
    expectStatus(foreign, 403, 'cajero vendiendo en otra sucursal');

    const context = { 'X-Branch-Context': String(ctx.newBranch.id) };
    const scoped = await api('POST', '/sales/orders', { headers: context, body: sale([line(ctx.cement.id, 1, 245)], { method: 'Cash', instrument: 'Cash', amountTendered: 300 }) });
    expectStatus(scoped, 403, 'IT con contexto de otra sucursal');
    const report = await api('GET', '/reports/sales', { headers: context });
    expectStatus(report, 200, 'reporte local con contexto');
    const invalid = await api('GET', '/sales/returns', { headers: { 'X-Branch-Context': '999999' } });
    expectStatus(invalid, 400, 'contexto inexistente');
  });

  await step('H2. Devolución parcial y total de una venta cobrada: nota de crédito E relacionada, reembolso en el corte e inventario', async () => {
    const before = await api('POST', '/sales/availability', { body: { materialId: ctx.cement.id, warehouseId: ctx.main.id, quantity: 1 } });
    const sold = await api('POST', '/sales/orders', { body: sale([line(ctx.cement.id, 5, 245)], { method: 'Cash', instrument: 'Cash', amountTendered: 1500 }) });
    expectStatus(sold, 201, 'venta a devolver');
    ctx.returnSale = sold.json;
    const cutOf = async () => (await api('GET', `/accounting/cash-cuts?warehouseId=${ctx.main.id}`)).json.cuts.find((c) => c.status === 'Open');
    const cashBefore = (await cutOf()).cash;

    const returnable = await api('GET', `/sales/orders/${sold.json.id}/returnable`);
    expectStatus(returnable, 200, 'partidas a devolver');
    const partial = await api('POST', `/sales/orders/${sold.json.id}/returns`, { body: { reason: 'El cliente pidió de más (E2E)', refundMethod: 'Cash', refundReference: null, returnAll: false,
      lines: [{ salesOrderLineId: returnable.json.lines[0].salesOrderLineId, quantity: 2 }] } });
    expectStatus(partial, 200, 'devolución parcial');
    const p = partial.json;
    assert(p.kind === 'Partial' && p.total === 568.4 && p.refundAmount === 568.4 && p.creditNoteStatus === 'Stamped', `devolución ${JSON.stringify(p)}`);
    assert(p.relatedUuid === sold.json.fiscal.invoiceUuid, 'la nota de crédito se relaciona con el UUID de la factura');
    const xml = (await api('GET', `/accounting/invoices/${p.creditNoteInvoiceId}/xml`, { raw: true })).buffer.toString('utf8');
    assert(xml.includes('TipoDeComprobante="E"') && xml.includes('TipoRelacion="01"') && xml.includes(`UUID="${sold.json.fiscal.invoiceUuid}"`), 'XML de egreso relacionado');
    const cashAfter = (await cutOf()).cash;
    assert(Math.abs(cashBefore - cashAfter - 568.4) < 0.01, `el reembolso descuenta el corte (${cashBefore} → ${cashAfter})`);
    const freed = await api('POST', '/sales/availability', { body: { materialId: ctx.cement.id, warehouseId: ctx.main.id, quantity: 1 } });
    assert(freed.json.localAvailableQuantity === before.json.localAvailableQuantity - 3, 'se liberan las 2 unidades apartadas');

    const total = await api('POST', `/sales/orders/${sold.json.id}/returns`, { body: { reason: 'Cancelación de la venta cobrada (E2E)', refundMethod: 'Cash', refundReference: null, returnAll: true, lines: [] } });
    expectStatus(total, 200, 'devolución total');
    assert(total.json.kind === 'Total' && total.json.refundAmount === 852.6, `devolución total ${JSON.stringify(total.json)}`);
    const again = await api('POST', `/sales/orders/${sold.json.id}/returns`, { body: { reason: 'Otra vez (E2E)', refundMethod: 'Cash', refundReference: null, returnAll: true, lines: [] } });
    expectStatus(again, 422, 'nada pendiente de devolver');
    const entries = await api('GET', '/accounting/entries');
    assert(entries.json.filter((e) => e.sourceType === 'Return').every((e) => e.isBalanced), 'pólizas de devolución cuadradas');
  });

  await step('H3. Timbrado idempotente: clave SHA-256 por comprobante, UUID derivado de ella y sin doble timbrado al reintentar', async () => {
    const invoice = await api('GET', `/accounting/invoices/${ctx.returnSale.fiscal.invoiceId}`);
    expectStatus(invoice, 200, 'factura');
    assert(/^[0-9A-F]{64}$/.test(invoice.json.idempotencyKey ?? ''), `clave ${invoice.json.idempotencyKey}`);
    assert(invoice.json.uuid === sandboxUuid(invoice.json.idempotencyKey), 'el PAC timbró con la clave de idempotencia');
    const retries = await Promise.all([1, 2, 3].map(() => api('POST', `/accounting/invoices/${invoice.json.id}/stamp`, { body: null })));
    assert(retries.every((r) => r.status === 409), `reintentos sobre timbrada: ${retries.map((r) => r.status)}`);
    const after = await api('GET', `/accounting/invoices/${invoice.json.id}`);
    assert(after.json.uuid === invoice.json.uuid && after.json.stampAttempts === invoice.json.stampAttempts, 'el UUID no cambia');
    const monitor = await api('GET', '/accounting/invoices?pageSize=200');
    const uuids = monitor.json.items.filter((i) => i.uuid).map((i) => i.uuid);
    assert(new Set(uuids).size === uuids.length, 'ningún UUID repetido en el monitor');
  });

  await step('H4. Conciliación bancaria: el depósito de la terminal se concilia solo y el mes en curso no se cierra', async () => {
    const card = await api('POST', '/sales/orders', { body: sale([line(ctx.cement.id, 1, 245)], { method: 'Card', instrument: 'DebitCard', cardEntryMode: 'Terminal', reference: `T${run}`.slice(0, 10) }) });
    expectStatus(card, 201, 'venta con tarjeta');
    const today = new Date().toISOString().slice(0, 10);
    const imported = await api('POST', '/accounting/bank/statements', { body: { bankAccount: 'BBVA E2E', lines: [
      { date: today, description: `DEP TERMINAL ${card.json.payments[0].reference}`, reference: card.json.payments[0].reference, amount: card.json.total },
      { date: today, description: 'DEPOSITO SIN IDENTIFICAR', reference: null, amount: 1234.56 },
    ] } });
    expectStatus(imported, 200, 'importación de estado de cuenta');
    assert(imported.json.imported === 2 && imported.json.autoMatched >= 1, `importación ${JSON.stringify(imported.json)}`);
    const repeat = await api('POST', '/accounting/bank/statements', { body: { bankAccount: 'BBVA E2E', lines: [{ date: today, description: 'DEPOSITO SIN IDENTIFICAR', reference: null, amount: 1234.56 }] } });
    assert(repeat.json.duplicates === 1 && repeat.json.imported === 0, 'no se importa dos veces');
    const view = await api('GET', '/accounting/bank/reconciliation');
    const payment = view.json.payments.find((x) => x.salesPaymentId === card.json.payments[0].id);
    assert(payment && payment.bankStatementLineId, 'el cobro con tarjeta quedó conciliado');
    const now = new Date();
    const close = await api('POST', '/accounting/bank/periods/close', { body: { year: now.getFullYear(), month: now.getMonth() + 1, notes: null } });
    expectStatus(close, 422, 'cierre del mes en curso');
    assert(['period.not_finished', 'period.unreconciled'].includes(close.json.errorCode), `código ${close.json.errorCode}`);
  });

  await step('H5. Zona automática: coordenadas de Google ubican dentro o fuera de Mérida y la venta cobra el cargo', async () => {
    const inside = await api('POST', '/zones/quote', { body: { location: '20.9674,-89.6243' } });
    const outside = await api('POST', '/zones/quote', { body: { location: '21.2817,-89.6650' } });
    expectStatus(outside, 200, 'zona de Progreso');
    assert(inside.json.classification.outsideMerida === false && outside.json.classification.outsideMerida === true && outside.json.classification.surcharge > 0,
      `zonas ${JSON.stringify([inside.json.classification, outside.json.classification])}`);
    const far = await api('POST', '/sales/orders', { body: { ...sale([line(ctx.cement.id, 1, 245)], { method: 'Cash', instrument: 'Cash', amountTendered: 5000 }),
      deliveryAddress: 'Calle 80, Progreso, Yucatán', deliveryLatitude: 21.2817, deliveryLongitude: -89.665 } });
    expectStatus(far, 201, 'venta fuera de Mérida');
    assert(Math.abs(far.json.total - (284.2 + outside.json.classification.surcharge)) < 0.01, `total con cargo fuera de Mérida ${far.json.total}`);
  });

  await step('H6. Olvidé mi contraseña: correo real en la carpeta de recogida, token de un solo uso y nueva contraseña', async () => {
    assert(MAIL_DIR, 'El runner debe definir E2E_MAIL_DIR (carpeta de recogida del correo).');
    const username = `olvido.${run}`.toLowerCase();
    const email = `Olvido.${run}@Digipac.test`;
    const created = await api('POST', '/users', { body: { username, password: ctx.password, role: 'Sales', email, warehouseId: ctx.main.id } });
    assert(created.status === 201 || created.status === 200, `alta: HTTP ${created.status}`);

    const requested = await api('POST', '/auth/password-reset/request', { token: null, body: { identifier: email.toLowerCase() } });
    expectStatus(requested, 202, 'solicitud de restablecimiento');
    let file = null;
    for (let i = 0; i < 20 && !file; i++) {
      const files = readdirSync(MAIL_DIR).filter((name) => name.endsWith('.eml')).map((name) => join(MAIL_DIR, name)).sort((a, b) => statSync(b).mtimeMs - statSync(a).mtimeMs);
      file = files.find((path) => readFileSync(path, 'utf8').toLowerCase().includes(email.toLowerCase())) ?? null;
      if (!file) await new Promise((resolve) => setTimeout(resolve, 250));
    }
    assert(file, 'no llegó el correo a la carpeta de recogida');
    const text = mailText(readFileSync(file, 'utf8'));
    const token = /#token=([A-Za-z0-9_-]+)/.exec(text)?.[1];
    assert(token && text.includes('Digipac'), 'el correo trae el enlace con el token');

    const valid = await api('POST', '/auth/password-reset/validate', { token: null, body: { token } });
    expectStatus(valid, 200, 'validación del token');
    assert(valid.json.username === username, 'el token es de la cuenta');
    const newPassword = `Nueva#${run}Clave9`;
    const confirmed = await api('POST', '/auth/password-reset/confirm', { token: null, body: { token, newPassword } });
    assert(confirmed.status === 204 || confirmed.status === 200, `confirmación: HTTP ${confirmed.status}`);
    await login(username, newPassword);
    const old = await api('POST', '/auth/login', { token: null, body: { username, password: ctx.password } });
    expectStatus(old, 401, 'la contraseña anterior ya no sirve');
    const reused = await api('POST', '/auth/password-reset/confirm', { token: null, body: { token, newPassword: `Otra#${run}Clave77` } });
    expectStatus(reused, 400, 'token reutilizado');
  });

  // ---- I. Datos muestra, ruteo por zona, sucursales en el mapa y diagnóstico de correo
  await step('I1. Datos muestra: IT y Dirección los cargan, se crean una sola vez y Ventas no tiene acceso', async () => {
    const first = await api('POST', '/dev/demo-data', { body: {} });
    expectStatus(first, 200, 'datos muestra (IT)');
    assert(first.json.created.length > 0 && first.json.warnings.length === 0, `escenarios ${JSON.stringify(first.json).slice(0, 400)}`);
    const keys = first.json.items.map((item) => item.key);
    for (const key of ['DEMO-FREC', 'DEMO-PEND', 'DEMO-RED', 'pue-tarjeta', 'ppd-credito', 'devolucion', 'ruta-n1', 'ruta-n4', 'ruta-s1', 'corte-caja']) {
      assert(keys.includes(key), `falta el escenario ${key}`);
    }
    const again = await api('POST', '/dev/demo-data', { token: ctx.directionToken, body: {} });
    expectStatus(again, 200, 'datos muestra (Dirección, solo lectura con excepción documentada)');
    assert(again.json.created.length === 0, `la segunda carga duplicó: ${again.json.created.join(' | ')}`);
    assert(JSON.stringify(again.json.items.map((item) => item.orderId)) === JSON.stringify(first.json.items.map((item) => item.orderId)), 'los folios cambiaron');
    expectStatus(await api('POST', '/dev/demo-data', { token: ctx.cashierToken, body: {} }), 403, 'Ventas cargando datos muestra');
    ctx.demo = Object.fromEntries(first.json.items.map((item) => [item.key, item]));

    // Contabilidad: tarjeta enmascarada con CFDI PUE, PPD con CxC y REP, línea pendiente de Dirección.
    const card = await api('GET', `/sales/orders/${ctx.demo['pue-tarjeta'].orderId}`);
    assert(card.json.payments[0].maskedCardNumber === '************1234', `tarjeta ${JSON.stringify(card.json.payments)}`);
    assert(card.json.fiscal?.paymentMethodCode === 'PUE' && card.json.fiscal?.invoiceStatus === 'Stamped', `CFDI ${JSON.stringify(card.json.fiscal)}`);
    const ppd = await api('GET', `/sales/orders/${ctx.demo['ppd-credito'].orderId}`);
    assert(ppd.json.fiscal?.paymentMethodCode === 'PPD' && ppd.json.balanceDue > 0 && ppd.json.payments.length === 2, `venta PPD ${JSON.stringify(ppd.json).slice(0, 300)}`);
    const pendingLines = await api('GET', `/credit-lines?status=Pending&customerId=${ctx.demo['DEMO-PEND'].customerId}`);
    expectStatus(pendingLines, 200, 'líneas pendientes');
    assert(pendingLines.json.length === 1 && pendingLines.json[0].requestedLimit === 250000, `línea pendiente ${JSON.stringify(pendingLines.json)}`);
  });

  await step('I2. Ruteo Zona Norte: los 4 pedidos forman una carga con todos sus pines, orden óptimo y regreso a la Matriz; el del sur no se mezcla', async () => {
    const pending = await api('GET', `/route/pending?date=${new Date().toISOString()}`);
    expectStatus(pending, 200, 'pendientes de ruteo');
    const demoIds = ['ruta-n1', 'ruta-n2', 'ruta-n3', 'ruta-n4'].map((key) => ctx.demo[key].orderId);
    const north = pending.json.filter((order) => demoIds.includes(order.id));
    assert(north.length === 4 && north.every((order) => order.zone === 'N' && order.coordinateProblem === null), `zona de los pedidos ${JSON.stringify(north)}`);
    const south = pending.json.find((order) => order.id === ctx.demo['ruta-s1'].orderId);
    assert(south?.zone === 'S', `pedido del sur ${JSON.stringify(south)}`);

    const plan = await api('POST', '/route/plan', { body: { date: new Date().toISOString(), returnWarehouseId: ctx.main.id, originWarehouseId: ctx.main.id, orderIds: demoIds } });
    expectStatus(plan, 200, 'plan de la Zona Norte');
    assert(plan.json.routePlans.length === 1, `cargas: ${plan.json.message}`);
    const route = plan.json.routePlans[0];
    assert(route.zone === 'N' && route.stops.length === 4, `carga ${JSON.stringify(route).slice(0, 300)}`);
    assert(route.stops.every((stop) => stop.latitude !== null && stop.longitude !== null && stop.zone === 'N'), 'todas las paradas con pin');
    assert(route.stops.map((stop) => stop.sequence).join() === '1,2,3,4', 'secuencia 1..4');
    assert(!route.stops.some((stop) => stop.orderId === ctx.demo['ruta-s1'].orderId), 'el pedido del sur no entra a la ruta norte');

    // Orden óptimo: Matriz → paradas → Matriz es el circuito más corto de los 24 posibles.
    const rad = (value) => (value * Math.PI) / 180;
    const km = (a, b) => 2 * 6371 * Math.asin(Math.sqrt(Math.sin(rad(b[0] - a[0]) / 2) ** 2 + Math.cos(rad(a[0])) * Math.cos(rad(b[0])) * Math.sin(rad(b[1] - a[1]) / 2) ** 2));
    const home = [Number(route.originLatitude), Number(route.originLongitude)];
    const tour = (points) => [home, ...points, home].reduce((total, point, index, all) => (index === 0 ? 0 : total + km(all[index - 1], point)), 0);
    const points = route.stops.map((stop) => [Number(stop.latitude), Number(stop.longitude)]);
    const permutations = (items) => (items.length <= 1 ? [items] : items.flatMap((item, index) => permutations(items.filter((_, i) => i !== index)).map((rest) => [item, ...rest])));
    const best = Math.min(...permutations(points).map(tour));
    assert(Math.abs(tour(points) - best) < 1e-6, `orden ${tour(points).toFixed(3)} km vs óptimo ${best.toFixed(3)} km`);
    assert(route.returnWarehouseId === ctx.main.id, 'regresa a la Matriz');

    const load = await api('GET', `/loads/${route.loadId}/route`);
    expectStatus(load, 200, 'mapa de la carga en Órdenes');
    assert(load.json.stops.length === 4 && load.json.stops.every((stop) => stop.latitude !== null), 'el mapa de Órdenes recibe las 4 paradas con coordenadas');
  });

  await step('I3. Sucursal ubicada con el pin del mapa: guarda latitud/longitud exactas y rechaza (0,0) y el centro por defecto', async () => {
    const branch = (code, latitude, longitude) => ({ code, name: `Sucursal ${code}`, address: 'C. 37 301, Montebello, 97113 Mérida, Yuc.', city: 'Mérida', state: 'Yucatán',
      postalCode: '97113', latitude, longitude, invoiceSerie: code, mainWarehouseId: ctx.main.id, createMainWarehouse: false, isActive: true });
    const code = `M${run}`.slice(0, 12);
    const created = await api('POST', '/branches', { body: branch(code, 21.02543219, -89.60731234) });
    expectStatus(created, 201, 'sucursal ubicada en el mapa');
    const list = await api('GET', '/branches');
    const saved = list.json.find((item) => item.id === created.json.id);
    assert(Number(saved.latitude) === 21.02543219 && Number(saved.longitude) === -89.60731234, `coordenadas guardadas ${saved.latitude},${saved.longitude}`);

    const zero = await api('POST', '/branches', { body: branch(`Z${run}`.slice(0, 12), 0, 0) });
    expectStatus(zero, 400, 'sucursal en (0,0)');
    assert(zero.json.errorCode === 'branch.invalid_coordinates', `código ${zero.json.errorCode}`);
    const placeholder = await api('POST', '/branches', { body: branch(`C${run}`.slice(0, 12), 20.9674, -89.5926) });
    expectStatus(placeholder, 400, 'sucursal en el centro por defecto del mapa');
  });

  await step('I4. Diagnóstico de correo (solo IT): sin SMTP informa la carpeta de recogida y el correo de prueba queda como .eml', async () => {
    const diagnostics = await api('GET', '/diagnostics/email');
    expectStatus(diagnostics, 200, 'diagnóstico de correo');
    assert(diagnostics.json.mode === 'pickup' && diagnostics.json.canSendReal === false && diagnostics.json.hasPassword === false,
      `diagnóstico ${JSON.stringify(diagnostics.json)}`);
    assert(!('password' in diagnostics.json), 'el diagnóstico nunca expone la contraseña');
    const before = MAIL_DIR ? readdirSync(MAIL_DIR).filter((file) => file.endsWith('.eml')).length : 0;
    const test = await api('POST', '/diagnostics/email/test', { body: { to: 'it-e2e@digipac.test' } });
    expectStatus(test, 200, 'correo de prueba');
    assert(test.json.sent === true && test.json.mode === 'pickup', `prueba ${JSON.stringify(test.json)}`);
    if (MAIL_DIR) assert(readdirSync(MAIL_DIR).filter((file) => file.endsWith('.eml')).length === before + 1, 'el .eml de prueba no se escribió');
    expectStatus(await api('GET', '/diagnostics/email', { token: ctx.directionToken }), 403, 'Dirección en el diagnóstico de correo');
  });

  // ---- E. Autorización por rol
  await step('E1. Roles: Ventas evalúa crédito pero no ve el monitor; Contabilidad consulta pero no vende', async () => {
    const password = ctx.password ?? `E2e#${run}Segura!`;
    for (const [username, role] of [[`ventas.${run}`.toLowerCase(), 'Sales'], [`conta.${run}`.toLowerCase(), 'Accounting']]) {
      const created = await api('POST', '/users', { body: { username, password, role, email: null, warehouseId: role === 'Sales' ? ctx.main.id : null } });
      assert(created.status === 201 || created.status === 200, `alta ${role}: HTTP ${created.status} ${created.buffer.toString('utf8').slice(0, 300)}`);
    }

    const sales = await login(`ventas.${run}`.toLowerCase(), password);
    expectStatus(await api('GET', '/accounting/invoices', { token: sales }), 403, 'Ventas en monitor fiscal');
    expectStatus(await api('POST', '/accounting/credit/evaluations', { token: sales, body: { customerId: ctx.customer.id, requestedAmount: 1000, declaredMonthlyIncome: null } }), 200, 'Ventas evalúa crédito');
    expectStatus(await api('GET', `/accounting/sales/${ctx.creditOrderId}/ticket`, { token: sales, raw: true }), 200, 'Ventas imprime ticket');
    expectStatus(await api('GET', `/sales/orders/${ctx.branchOrderId}`, { token: sales }), 403, 'Ventas consulta venta de otra sucursal');
    expectStatus(await api('POST', `/sales/orders/${ctx.branchOrderId}/payments`, { token: sales,
      body: { instrument: 'Cash', amount: 1, amountTendered: 1, reference: null, notes: null } }), 403, 'Ventas abona venta de otra sucursal');
    expectStatus(await api('POST', `/accounting/receivables/${ctx.receivableId}/payments`, { token: sales,
      body: { instrument: 'Cash', amount: 1, amountTendered: 1, reference: null, notes: null, generateComplement: true } }), 200, 'Ventas abona CxC de su sucursal');

    const accounting = await login(`conta.${run}`.toLowerCase(), password);
    expectStatus(await api('GET', '/accounting/invoices', { token: accounting }), 200, 'Contabilidad en monitor');
    expectStatus(await api('GET', '/accounting/reports/fiscal', { token: accounting }), 200, 'Contabilidad en reporte');
    expectStatus(await api('POST', '/sales/orders', { token: accounting, body: sale([line(ctx.cement.id, 1, 245)], { method: 'Cash', instrument: 'Cash', amountTendered: 300 }) }), 403, 'Contabilidad no vende');
  });

  const failed = results.filter((r) => !r.ok);
  console.log(`\nResultado E2E: ${results.length - failed.length}/${results.length} pasos en verde.`);
  if (failed.length > 0) {
    for (const f of failed) console.log(` - ${f.name}: ${f.error}`);
    process.exit(1);
  }
}

main().catch((error) => {
  console.error(error);
  process.exit(1);
});
