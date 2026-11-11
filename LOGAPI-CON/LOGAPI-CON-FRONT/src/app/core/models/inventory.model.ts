export interface Material {
  id: number;
  sourceKey: string;
  partNumber: string;
  barcode: string | null;
  group: string;
  brand: string | null;
  description: string;
  unitOfMeasure: string;
  currency: string;
  unitCost: number;
  suggestedPrice: number;
  taxRate: number;
  satCode: string | null;
  weightKg: number | null;
  isActive: boolean;
  isService: boolean;
  isFinishedProduct: boolean;
  isPurchasable: boolean;
  isSellable: boolean;
  isInventoryTracked: boolean;
  minimumStock: number;
  reorderPoint: number;
  maximumStock: number;
  /** Descontinuado: oculto de ventas y compras; conserva existencias e historial. */
  isObsolete: boolean;
  obsoletedAtUtc: string | null;
  obsoleteReason: string | null;
}

/** Filtro del catálogo: `Current` (sin obsoletos, por defecto), `Obsolete` o `All`. */
export type MaterialCatalogStatus = 'Current' | 'Obsolete' | 'All';

export type InventoryMovementType = 'AdjustmentIncrease' | 'AdjustmentDecrease';

export interface MaterialUpdateRequest {
  sourceKey: string;
  partNumber: string;
  barcode: string | null;
  group: string;
  brand: string | null;
  description: string;
  unitOfMeasure: string;
  currency: string;
  unitCost: number;
  suggestedPrice: number;
  taxRate: number;
  satCode: string | null;
  weightKg: number | null;
  isActive: boolean;
  isService: boolean;
  isFinishedProduct: boolean;
  isPurchasable: boolean;
  isSellable: boolean;
  isInventoryTracked: boolean;
  minimumStock: number;
  reorderPoint: number;
  maximumStock: number;
}

export interface WarehouseStock {
  id: number;
  warehouseId: number;
  materialId: number;
  materialDescription: string;
  unitOfMeasure: string;
  quantityOnHand: number;
  quantityReserved: number;
  availableQuantity: number;
  averageUnitCost: number;
  updatedAtUtc: string;
}

export type InventoryStatus = 'BelowMinimum' | 'NearMinimum' | 'AboveMaximum' | 'Healthy';

/** Respuesta de POST /api/materials/import. */
export interface MaterialImportResult {
  message: string;
  updated: number;
  stocks: number;
  ignored: number;
  /** Filas no aplicadas y su motivo (máximo 100). */
  warnings: string[];
}

export interface InventoryDashboardMaterial {
  materialId: number;
  sourceKey: string;
  description: string;
  unitOfMeasure: string;
  availableQuantity: number;
  quantityOnHand: number;
  quantityReserved: number;
  minimumStock: number;
  reorderPoint: number;
  maximumStock: number;
  averageUnitCost: number;
  inventoryValue: number;
  status: InventoryStatus;
}

export interface InventoryDashboard {
  materials: InventoryDashboardMaterial[];
  totalMaterials: number;
  belowMinimum: number;
  nearMinimum: number;
  aboveMaximum: number;
  totalInventoryValue: number;
}
