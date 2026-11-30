export type WarehouseType = 'Warehouse' | 'Branch';

export const warehouseTypeLabels: Record<WarehouseType, string> = {
  Warehouse: 'Almacén',
  Branch: 'Sucursal',
};

export interface WarehouseSummary {
  id: number;
  code: string;
  name: string;
  address: string;
  type: WarehouseType;
  latitude: number | null;
  longitude: number | null;
  /** Prefijo de folios del almacén: MER-VENTA-000123. */
  folioPrefix?: string | null;
}

export interface SaveWarehouseRequest {
  code: string;
  /** Vacío: se conserva el actual o se sugiere uno a partir de la clave. */
  folioPrefix: string | null;
  name: string;
  address: string;
  city: string | null;
  state: string | null;
  postalCode: string | null;
  description: string | null;
  type: WarehouseType;
  latitude: number | null;
  longitude: number | null;
  isActive: boolean;
}

/** Mismos límites que SaveWarehouseRequest en el backend. */
export const WAREHOUSE_LIMITS = {
  code: { min: 2, max: 50 },
  name: { min: 3, max: 150 },
  address: { min: 5, max: 500 },
  description: { max: 500 },
  city: { max: 100 },
  state: { max: 100 },
} as const;

export interface WarehouseDetail extends WarehouseSummary {
  city: string | null;
  state: string | null;
  postalCode: string | null;
  description: string | null;
  isActive: boolean;
  materialsWithStock: number;
  pendingReturns: number;
}

/** Mismo patrón que Folios.PrefixPattern en la API (se captura sin importar mayúsculas). */
export const FOLIO_PREFIX_PATTERN = /^[A-Za-z][A-Za-z0-9]{1,4}$/;

export interface FolioPrefixSuggestion {
  code: string;
  folioPrefix: string;
  example: string;
}
