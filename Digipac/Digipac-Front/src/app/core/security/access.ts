/**
 * Matriz de acceso del frontend (rutas, menú, tarjetas y botones). Replica AppRoles.cs y AppPolicies.cs;
 * quien protege de verdad es la API. Ver Documentation/MatrizDeRoles.md.
 */
export const ROLES = {
  Administrator: 'Administrator',
  Direction: 'Direction',
  IT: 'IT',
  Logistics: 'Logistics',
  Supervisor: 'Supervisor',
  Sales: 'Sales',
  Inventory: 'Inventory',
  Purchasing: 'Purchasing',
  Warehouse: 'Warehouse',
  Driver: 'Driver',
} as const;

export type AppRole = (typeof ROLES)[keyof typeof ROLES];

export const FULL_CONTROL_ROLES: readonly string[] = [ROLES.IT];

export const READ_ONLY_ROLES: readonly string[] = [ROLES.Administrator, ROLES.Direction];

export const OVERSIGHT_ROLES: readonly string[] = [...FULL_CONTROL_ROLES, ...READ_ONLY_ROLES];

export const ROLE_LABELS: Readonly<Record<string, string>> = {
  Administrator: 'Administrador',
  Direction: 'Dirección',
  IT: 'IT',
  Logistics: 'Logística',
  Supervisor: 'Supervisor',
  Sales: 'Ventas',
  Inventory: 'Inventario',
  Purchasing: 'Compras',
  Warehouse: 'Almacén',
  Driver: 'Chofer',
};

export function roleLabel(role: string | null | undefined): string {
  return role ? ROLE_LABELS[role.trim()] ?? role : '';
}

export const ANY_ROLE = '*';

/** IT, Administración y Dirección se suman siempre, salvo DIRECTION_EXCLUDED_MODULES. */
export const MODULE_ACCESS = {
  sales: [ROLES.Sales],
  salesDashboard: [ROLES.Sales],
  salesHistory: [ROLES.Sales],
  orders: [ROLES.Sales, ROLES.Inventory, ROLES.Logistics, ROLES.Supervisor, ROLES.Driver, ROLES.Warehouse],
  logistics: [ROLES.Logistics, ROLES.Supervisor, ROLES.Inventory, ROLES.Warehouse],
  vehicles: [ROLES.Logistics],
  routes: [ROLES.Logistics, ROLES.Supervisor],
  tracking: [ROLES.Logistics, ROLES.Supervisor, ROLES.Driver],
  loads: [ROLES.Logistics, ROLES.Supervisor, ROLES.Warehouse],
  inventory: [ROLES.Inventory, ROLES.Purchasing, ROLES.Warehouse, ROLES.Sales],
  purchases: [ROLES.Purchasing, ROLES.Inventory, ROLES.Warehouse],
  warehouses: [ROLES.Inventory, ROLES.Logistics],
  users: [],
  priceLists: [ROLES.Sales],
  it: [],
  support: [ANY_ROLE],
} as const satisfies Record<string, readonly string[]>;

export type AppModule = keyof typeof MODULE_ACCESS;

export const DIRECTION_EXCLUDED_MODULES: readonly AppModule[] = ['it', 'users'];

export const INVENTORY_WRITE_ROLES: readonly string[] = FULL_CONTROL_ROLES;

export const BULK_ACTION_ROLES: readonly string[] = FULL_CONTROL_ROLES;

export const PRICE_LIST_WRITE_ROLES: readonly string[] = FULL_CONTROL_ROLES;

export const WAREHOUSE_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Inventory, ROLES.Logistics];

export const VEHICLE_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Logistics];

export const LOAD_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Logistics, ROLES.Supervisor];

export const ROUTE_PLAN_ROLES: readonly string[] = [ROLES.IT, ROLES.Logistics, ROLES.Supervisor];

export const PURCHASE_REQUEST_ROLES: readonly string[] = [ROLES.IT, ROLES.Purchasing, ROLES.Inventory];

export const SALES_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Sales];

export const IT_SUPPORT_MANAGE_ROLES: readonly string[] = FULL_CONTROL_ROLES;

const normalize = (role: string | null | undefined) => (role ?? '').trim().toLowerCase();
const isOneOf = (role: string | null | undefined, roles: readonly string[]) => {
  const current = normalize(role);
  return current !== '' && roles.some((allowed) => normalize(allowed) === current);
};

export function isReadOnlyRole(role: string | null | undefined): boolean {
  return isOneOf(role, READ_ONLY_ROLES);
}

export function hasFullControl(role: string | null | undefined): boolean {
  return isOneOf(role, FULL_CONTROL_ROLES);
}

export function canUseBulkActions(role: string | null | undefined): boolean {
  return isOneOf(role, BULK_ACTION_ROLES);
}

/** IT siempre califica y Administración/Dirección nunca, aunque aparezcan en la lista. */
export function canWrite(role: string | null | undefined, writers: readonly string[]): boolean {
  return !isReadOnlyRole(role) && (hasFullControl(role) || isOneOf(role, writers));
}

export function hasAnyRole(role: string | null | undefined, allowed: readonly string[]): boolean {
  const current = normalize(role);
  if (!current) {
    return false;
  }

  return hasFullControl(current) || allowed.some((candidate) => candidate === ANY_ROLE || normalize(candidate) === current);
}

function oversightFor(module: AppModule): readonly string[] {
  return DIRECTION_EXCLUDED_MODULES.includes(module)
    ? OVERSIGHT_ROLES.filter((role) => role !== ROLES.Direction)
    : OVERSIGHT_ROLES;
}

export function moduleRoles(module: AppModule): readonly string[] {
  return [...oversightFor(module), ...MODULE_ACCESS[module]];
}

export function canAccess(role: string | null | undefined, module: AppModule): boolean {
  return hasAnyRole(role, moduleRoles(module));
}

export function hidesOrderFinancials(role: string | null | undefined): boolean {
  return isOneOf(role, [ROLES.Warehouse, ROLES.Driver]);
}

export function hidesPurchaseCosts(role: string | null | undefined): boolean {
  return isOneOf(role, [ROLES.Warehouse]);
}

export function hidesInventoryCosts(role: string | null | undefined): boolean {
  return isOneOf(role, [ROLES.Sales]);
}
