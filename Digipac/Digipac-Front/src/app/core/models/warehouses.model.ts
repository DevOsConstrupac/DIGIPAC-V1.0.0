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
}

export interface SaveWarehouseRequest {
  code: string;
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
