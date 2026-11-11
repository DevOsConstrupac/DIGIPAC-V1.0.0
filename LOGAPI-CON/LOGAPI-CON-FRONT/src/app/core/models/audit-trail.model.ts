/** Entidades con trazabilidad visible (deben coincidir con AuditTrailController.ReadersByEntity). */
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
  /** Nombres de los campos cambiados (la API nunca envía los valores). */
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
