import { SalesFulfillmentAction, SalesPaymentRequest } from '../../../../core/models/sales.model';

/** Partida en captura (antes de enviarse). */
export interface SaleLineDraft {
  materialId: number;
  label: string;
  unitOfMeasure: string;
  quantity: number;
  /** null = el servidor cotiza con las listas de precios. */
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
  /** Hay partidas sin precio: el total final lo calcula el servidor con las listas de precios. */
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

/**
 * Validación previa del pago (el servidor vuelve a validar).
 * Efectivo: lo recibido cubre el total. Tarjeta: autorización. Crédito: anticipo menor que el total.
 */
export function paymentProblem(payment: SalesPaymentRequest, total: number): string | null {
  switch (payment.method) {
    case 'Cash':
      if (payment.amountTendered === null || payment.amountTendered < total) {
        return 'En efectivo, el monto recibido en caja debe cubrir el total de la venta.';
      }
      return null;
    case 'Card':
      return (payment.reference ?? '').trim().length >= 4 ? null : 'Captura el número de autorización de la tarjeta.';
    case 'Credit': {
      const down = payment.downPayment ?? 0;
      if (down < 0) return 'El anticipo no puede ser negativo.';
      if (total > 0 && down >= total) return 'El anticipo cubre el total: registra la venta de contado.';
      if (down > 0 && payment.downPaymentInstrument === 'Cash' && payment.amountTendered !== null && payment.amountTendered < down) {
        return 'El efectivo recibido no cubre el anticipo.';
      }
      if (down > 0 && payment.downPaymentInstrument !== 'Cash' && (payment.reference ?? '').trim().length < 4) {
        return 'Captura la referencia del anticipo (autorización o transferencia).';
      }
      return null;
    }
  }
}
