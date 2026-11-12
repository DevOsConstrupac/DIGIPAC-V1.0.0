/** Debe coincidir con AuditTrailController.ReadersByEntity. */
export type AuditEntityType =
  | 'Warehouse'
  | 'Material'
  | 'PriceList'
  | 'Customer'
  | 'Supplier'
  | 'Vehicle'
  | 'DeliveryOrder'
  | 'Load'
  | 'PurchaseOrder';

export type AuditAction = 'Create' | 'Update' | 'Delete';

export interface AuditActor {
  atUtc: string;
  username: string | null;
  role: string | null;
}

export interface AuditTrailEvent extends AuditActor {
  action: AuditAction | string;
  fields: string[];
}

export interface AuditTrail {
  entityType: AuditEntityType;
  entityKey: string;
  created: AuditActor | null;
  lastChange: AuditActor | null;
  totalChanges: number;
  recent: AuditTrailEvent[];
}
