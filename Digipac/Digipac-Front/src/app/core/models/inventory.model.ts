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
  isObsolete: boolean;
  obsoletedAtUtc: string | null;
  obsoleteReason: string | null;
}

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
  /** Despachado hacia este almacén y aún sin confirmar (no se vende). */
  quantityInTransit?: number;
}

export type InventoryStatus = 'BelowMinimum' | 'NearMinimum' | 'AboveMaximum' | 'Healthy';

export interface MaterialImportResult {
  message: string;
  updated: number;
  stocks: number;
  ignored: number;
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
