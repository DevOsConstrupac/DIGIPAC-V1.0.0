import { CreditEvaluation } from '../../../../core/models/accounting.model';
import { PaymentInstrument, SalesFulfillmentAction, SalesPaymentRequest, isCardInstrument } from '../../../../core/models/sales.model';

export interface SaleLineDraft {
  materialId: number;
  label: string;
  unitOfMeasure: string;
  quantity: number;
  unitPrice: number | null;
  taxRate: number;
  weightKg: number | null;
  fulfillmentAction: SalesFulfillmentAction;
  supplierId: number | null;
  isPurchasable: boolean;
}

export interface SaleTotals {
  subtotal: number;
  tax: number;
  total: number;
  pendingQuote: boolean;
}

const round2 = (value: number) => Math.round((value + Number.EPSILON) * 100) / 100;

/** Mismo redondeo que el servidor: subtotal por partida a 2 decimales y el IVA sobre ese subtotal. */
export function estimateTotals(lines: readonly SaleLineDraft[]): SaleTotals {
  let subtotal = 0;
  let tax = 0;
  for (const line of lines) {
    const lineSubtotal = round2(line.quantity * (line.unitPrice ?? 0));
    subtotal += lineSubtotal;
    tax += round2((lineSubtotal * line.taxRate) / 100);
  }
  return {
    subtotal: round2(subtotal),
    tax: round2(tax),
    total: round2(subtotal + tax),
    pendingQuote: lines.some((line) => line.unitPrice === null),
  };
}

/** "+52 (999) 123-4567" → "9991234567"; null si no son 10 dígitos. */
export function normalizePhone(value: string): string | null {
  let digits = (value ?? '').replace(/\D/g, '');
  if (digits.length === 13 && digits.startsWith('521')) digits = digits.slice(3);
  else if (digits.length === 12 && digits.startsWith('52')) digits = digits.slice(2);
  return digits.length === 10 ? digits : null;
}

/** Referencia de un cobro no en efectivo: autorización del voucher, clave SPEI, folio del monedero o token en línea. */
function referenceProblem(payment: SalesPaymentRequest, instrument: PaymentInstrument): string | null {
  if (isCardInstrument(instrument) && payment.cardEntryMode === 'Gateway') {
    return (payment.gatewayToken ?? '').trim().startsWith('tok_') ? null : 'Captura el token de la tarjeta para el cobro en línea.';
  }
  if ((payment.reference ?? '').trim().length >= 4) return null;
  switch (instrument) {
    case 'BankTransfer':
      return 'Captura la clave de rastreo o referencia de la transferencia SPEI.';
    case 'ElectronicWallet':
      return 'Captura el folio de la operación del monedero electrónico.';
    default:
      return 'Captura el número de autorización de la terminal bancaria.';
  }
}

/** El servidor vuelve a validar. */
export function paymentProblem(payment: SalesPaymentRequest, total: number): string | null {
  switch (payment.method) {
    case 'Cash':
    case 'Card': {
      const instrument = payment.instrument ?? (payment.method === 'Card' ? 'Card' : 'Cash');
      if (instrument === 'Cash') {
        return payment.amountTendered === null || payment.amountTendered < total
          ? 'En efectivo, el monto recibido en caja debe cubrir el total de la venta.'
          : null;
      }
      return referenceProblem(payment, instrument);
    }
    case 'Credit': {
      const down = payment.downPayment ?? 0;
      if (!payment.creditEvaluationId) return 'Evalúa el crédito del cliente (buró y capacidad de pago) antes de vender.';
      if (down < 0) return 'El anticipo no puede ser negativo.';
      if (total > 0 && down >= total) return 'El anticipo cubre el total: registra la venta de contado.';
      const instrument = payment.downPaymentInstrument ?? 'Cash';
      if (down > 0 && instrument === 'Cash' && payment.amountTendered !== null && payment.amountTendered < down) {
        return 'El efectivo recibido no cubre el anticipo.';
      }
      if (down > 0 && instrument !== 'Cash') {
        const problem = referenceProblem(payment, instrument);
        return problem ? `Anticipo: ${problem}` : null;
      }
      return null;
    }
  }
}

/** La evaluación debe estar vigente, no rechazada y cubrir el monto financiado (total − anticipo). */
export function creditProblem(evaluation: CreditEvaluation | null, financed: number, customerId: number | null): string | null {
  if (!customerId) return 'Selecciona un cliente candidato a crédito.';
  if (!evaluation || evaluation.customerId !== customerId) return 'Evalúa el crédito del cliente antes de vender.';
  if (evaluation.decision === 'Rejected') return `Crédito rechazado: ${evaluation.reasons.join(' ')}`;
  if (financed > evaluation.maxApprovedAmount + 0.004) {
    const missing = Math.round((financed - evaluation.maxApprovedAmount) * 100) / 100;
    return `El monto a financiar supera lo aprobado (${evaluation.maxApprovedAmount.toFixed(2)}). Aumenta el anticipo al menos ${missing.toFixed(2)}.`;
  }
  return null;
}

/** Solo los últimos 4 dígitos salen del navegador; el número completo nunca se envía ni se guarda. */
export function cardLastFour(value: string | null | undefined): string | null {
  const digits = (value ?? '').replace(/\D/g, '');
  return digits.length >= 4 ? digits.slice(-4) : null;
}

/** Formato de despliegue: ************1234. */
export function maskCard(value: string | null | undefined): string | null {
  const last = cardLastFour(value);
  return last ? `************${last}` : null;
}

/** Las partidas que se reservan en el almacén de venta no pueden exceder su disponible (existencia − apartado). */
export function stockProblem(lines: readonly SaleLineDraft[], stock: Readonly<Record<number, { available: number }>>): string | null {
  if (Object.keys(stock).length === 0) return null;
  const short = lines.filter((line) => line.fulfillmentAction === 'Reserve' && line.quantity > (stock[line.materialId]?.available ?? 0));
  if (short.length === 0) return null;
  const detail = short.map((line) => `${line.label} (disponible ${stock[line.materialId]?.available ?? 0})`).join('; ');
  return `Sin existencia suficiente en el almacén seleccionado: ${detail}. Cambia el surtido a traspaso o compra, o ajusta la cantidad.`;
}
