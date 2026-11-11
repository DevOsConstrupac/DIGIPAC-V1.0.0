/**
 * Matriz de acceso por rol: fuente única del frontend para rutas (roleGuard), tarjetas del panel,
 * enlaces y botones. Replica `Security/AppPolicies.cs` del backend, que es quien realmente protege la API.
 *
 * Administración, Dirección (Owner = Dueño/Gerente) e IT tienen acceso completo a todos los módulos.
 */
export const ROLES = {
  Administrator: 'Administrator',
  Owner: 'Owner',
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

/** Acceso completo a módulos, configuración y tableros gerenciales. */
export const FULL_ACCESS_ROLES: readonly string[] = [ROLES.Administrator, ROLES.Owner, ROLES.IT];

/** Etiquetas en español para mostrar el rol (nunca el identificador interno). */
export const ROLE_LABELS: Readonly<Record<string, string>> = {
  Administrator: 'Administrador',
  Owner: 'Dirección',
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

/** Cualquier rol autenticado. */
export const ANY_ROLE = '*';

/**
 * Roles operativos de cada módulo (los de acceso completo se suman siempre).
 * - Ventas: exclusivamente su módulo y flujos (captura, dashboard, historial y sus tareas en Órdenes).
 * - Supervisor: flujo de supervisión (Órdenes, Cargas, Rutas, Seguimiento) y tablero logístico.
 */
export const MODULE_ACCESS = {
  sales: [ROLES.Sales],
  salesDashboard: [ROLES.Sales],
  salesHistory: [ROLES.Sales],
  orders: [ROLES.Sales, ROLES.Inventory, ROLES.Logistics, ROLES.Supervisor, ROLES.Driver],
  logistics: [ROLES.Logistics, ROLES.Supervisor, ROLES.Inventory, ROLES.Warehouse],
  vehicles: [ROLES.Logistics],
  routes: [ROLES.Logistics, ROLES.Supervisor],
  tracking: [ROLES.Logistics, ROLES.Supervisor, ROLES.Driver],
  loads: [ROLES.Logistics, ROLES.Supervisor],
  inventory: [ROLES.Inventory, ROLES.Purchasing, ROLES.Warehouse],
  purchases: [ROLES.Purchasing, ROLES.Inventory, ROLES.Warehouse],
  /** Catálogo de almacenes y sucursales: mismos roles que `WarehousesController.Editors`. */
  warehouses: [ROLES.Inventory, ROLES.Logistics],
  users: [],
  priceLists: [],
  it: [],
  support: [ANY_ROLE],
} as const satisfies Record<string, readonly string[]>;

export type AppModule = keyof typeof MODULE_ACCESS;

/** Alta, edición, baja, cargas masivas y ajustes de inventario (igual que la política InventoryWrite). */
export const INVENTORY_WRITE_ROLES: readonly string[] = FULL_ACCESS_ROLES;

/** Acciones en masa del panel de órdenes (igual que la política WorkflowBulkActions): solo acceso completo. */
export const BULK_ACTION_ROLES: readonly string[] = FULL_ACCESS_ROLES;

const normalize = (role: string | null | undefined) => (role ?? '').trim().toLowerCase();

/** Estricto: solo Administración, Dirección e IT; ningún comodín ni rol operativo califica. */
export function canUseBulkActions(role: string | null | undefined): boolean {
  const current = normalize(role);
  return current !== '' && BULK_ACTION_ROLES.some((allowed) => normalize(allowed) === current);
}

/** ¿El rol está en la lista? Los roles de acceso completo y el comodín `*` siempre califican. */
export function hasAnyRole(role: string | null | undefined, allowed: readonly string[]): boolean {
  const current = normalize(role);
  if (!current) {
    return false;
  }

  return (
    FULL_ACCESS_ROLES.some((full) => normalize(full) === current) ||
    allowed.some((candidate) => candidate === ANY_ROLE || normalize(candidate) === current)
  );
}

/** Roles efectivos de un módulo: los operativos más los de acceso completo. */
export function moduleRoles(module: AppModule): readonly string[] {
  return [...FULL_ACCESS_ROLES, ...MODULE_ACCESS[module]];
}

export function canAccess(role: string | null | undefined, module: AppModule): boolean {
  return hasAnyRole(role, MODULE_ACCESS[module]);
}
