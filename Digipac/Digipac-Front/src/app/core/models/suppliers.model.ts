export type CurrencyCode = 'MXN' | 'USD';

export const CURRENCIES: readonly CurrencyCode[] = ['MXN', 'USD'];

export interface SupplierSummary {
  id: number;
  supplierCode: string;
  legalName: string;
  taxId: string;
  contactName: string;
  phone: string;
  email: string;
  isActive: boolean;
  isForeign?: boolean;
  defaultCurrency?: CurrencyCode;
  creditDays?: number;
  category?: string | null;
}

/** Ficha completa. La cuenta bancaria llega enmascarada (últimos 4 dígitos). */
export interface SupplierDetail {
  id: number;
  supplierCode: string;
  legalName: string;
  tradeName: string | null;
  taxId: string;
  isForeign: boolean;
  country: string;
  fiscalRegime: string | null;
  postalCode: string | null;
  address: string | null;
  contactName: string;
  phone: string;
  email: string;
  defaultCurrency: CurrencyCode;
  creditDays: number;
  creditLimit: number;
  bankName: string | null;
  maskedBankAccount: string | null;
  category: string | null;
  notes: string | null;
  isActive: boolean;
  deactivationReason: string | null;
  createdAtUtc: string;
  updatedAtUtc: string | null;
  updatedByUserId: string | null;
}

/** Alta/edición. bankAccount vacío al editar: se conserva la registrada. */
export interface UpsertSupplierRequest {
  supplierCode: string;
  legalName: string;
  tradeName: string | null;
  taxId: string;
  isForeign: boolean;
  country: string | null;
  fiscalRegime: string | null;
  postalCode: string | null;
  address: string | null;
  contactName: string | null;
  phone: string | null;
  email: string | null;
  defaultCurrency: CurrencyCode;
  creditDays: number;
  creditLimit: number;
  bankName: string | null;
  bankAccount: string | null;
  category: string | null;
  notes: string | null;
}
