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
  /** Notas opcionales (horario, referencias de acceso…); máx. 500 caracteres. */
  description: string | null;
  type: WarehouseType;
  latitude: number | null;
  longitude: number | null;
  isActive: boolean;
}

/** Límites de captura: los mismos que valida `SaveWarehouseRequest` en el backend. */
export const WAREHOUSE_LIMITS = {
  code: { min: 2, max: 50 },
  name: { min: 3, max: 150 },
  address: { min: 5, max: 500 },
  description: { max: 500 },
} as const;

/**
 * Ficha administrativa de almacén/sucursal (GET /api/warehouses/admin y /api/warehouses/{id}).
 * POST y PUT devuelven esta misma ficha para actualizar la vista sin recargar.
 */
export interface WarehouseDetail extends WarehouseSummary {
  description: string | null;
  isActive: boolean;
  /** Materiales con existencia > 0 en el almacén. */
  materialsWithStock: number;
  /** Cargas en curso cuyo retorno es este almacén. */
  pendingReturns: number;
}
