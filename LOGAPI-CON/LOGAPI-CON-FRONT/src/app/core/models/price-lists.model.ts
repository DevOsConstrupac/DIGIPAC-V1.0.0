/** Partida de lista de precios. `minQuantity` permite escalas por volumen. */
export interface SavePriceListItemRequest {
  materialId: number;
  unitPrice: number;
  minQuantity: number;
}

/**
 * Alta/edición de lista de precios. Almacén y cliente son opcionales (null = aplica a todos).
 * Una temporada (p. ej. "El Buen Fin") requiere `validFrom` y `validTo` (fechas yyyy-MM-dd).
 */
export interface SavePriceListRequest {
  code: string;
  name: string;
  description: string | null;
  currency: string;
  warehouseId: number | null;
  customerId: number | null;
  seasonName: string | null;
  validFrom: string | null;
  validTo: string | null;
  /** 0–1000; desempata listas igual de específicas. */
  priority: number;
  isActive: boolean;
  /** Obligatorio al editar (concurrencia optimista). */
  rowVersion: string | null;
  items: SavePriceListItemRequest[];
}

export interface PriceListItem {
  id: number;
  materialId: number;
  materialSourceKey: string;
  materialDescription: string;
  unitOfMeasure: string;
  unitPrice: number;
  minQuantity: number;
  suggestedPrice: number;
}

export interface PriceListSummary {
  id: number;
  code: string;
  name: string;
  currency: string;
  warehouseId: number | null;
  warehouseName: string | null;
  customerId: number | null;
  customerName: string | null;
  seasonName: string | null;
  validFrom: string | null;
  validTo: string | null;
  priority: number;
  isActive: boolean;
  isCurrentlyValid: boolean;
  itemsCount: number;
}

export interface PriceListDetail {
  summary: PriceListSummary;
  description: string | null;
  rowVersion: string;
  createdAtUtc: string;
  updatedAtUtc: string;
  items: PriceListItem[];
}

export type PriceSource = 'PriceList' | 'MaterialSuggestedPrice';

export interface PriceQuote {
  materialId: number;
  materialDescription: string;
  quantity: number;
  unitPrice: number;
  basePrice: number;
  discountPercent: number;
  subtotal: number;
  currency: string;
  source: PriceSource;
  priceListId: number | null;
  priceListName: string | null;
  seasonName: string | null;
  explanation: string;
}

export interface PriceListFilter {
  search?: string;
  warehouseId?: number | null;
  customerId?: number | null;
  includeInactive?: boolean;
}

export interface PriceQuoteRequest {
  materialId: number;
  quantity: number;
  warehouseId?: number | null;
  customerId?: number | null;
  /** yyyy-MM-dd; por defecto el día de negocio actual. */
  date?: string | null;
}
