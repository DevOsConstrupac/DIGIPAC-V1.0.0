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
  Accounting: 'Accounting',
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
  Accounting: 'Contabilidad',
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
  /** «Mis insumos»: la API solo muestra los departamentos a cargo del usuario. */
  mySupplies: [ANY_ROLE],
  /** Reloj checador: cada quien ve su jornada; KPIs por área y chequeo completo según TIME_CLOCK_KPI_ROLES / TIME_CLOCK_DETAIL_ROLES. */
  timeClock: [ANY_ROLE],
  accounting: [ROLES.Accounting],
  /** AppPolicies.PayablesRead: Compras consulta lo de su sucursal; Contabilidad y supervisión ven todo. */
  payables: [ROLES.Accounting, ROLES.Purchasing],
  /** Tesorería y gastos: Contabilidad opera; Supervisor entra solo a aprobar gastos (AppPolicies.ExpensesRead). */
  treasury: [ROLES.Accounting, ROLES.Supervisor],
  /** Caja por turno (AppPolicies.CashShiftRead): el cajero ve sus turnos; Supervisión y Contabilidad, todos. */
  cashRegister: [ROLES.Sales, ROLES.Accounting, ROLES.Supervisor],
  /** AppPolicies.SupplierReturnsRead: devoluciones a proveedor y cuarentena. */
  supplierReturns: [ROLES.Purchasing, ROLES.Inventory, ROLES.Warehouse, ROLES.Accounting, ROLES.Supervisor],
  /** AppPolicies.PurchasingReports: tablero y reportes de Compras y Tesorería (gastos y cortes además exigen ExpensesRead). */
  purchasingReports: [ROLES.Accounting, ROLES.Purchasing, ROLES.Supervisor],
  customers: [ROLES.Sales, ROLES.Accounting, ROLES.Logistics, ROLES.Purchasing],
  /** AppPolicies.BranchManagement: solo supervisión (IT, Administración y Dirección). */
  branches: [],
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

/** Alta, edición y baja de proveedores (SuppliersController.Editors). */
export const SUPPLIER_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Purchasing];

/** Ficha del proveedor con crédito y banco enmascarado (SuppliersController.DetailReaders). */
export const SUPPLIER_DETAIL_ROLES: readonly string[] = [...OVERSIGHT_ROLES, ROLES.Purchasing, ROLES.Accounting, ROLES.Inventory];

export const SALES_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Sales];

/** AppPolicies.AccountingWrite: timbrar, cancelar, cerrar cortes y editar perfiles fiscales. */
export const ACCOUNTING_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Accounting];

/** AppPolicies.ReceivablesWrite: registrar abonos en cuentas por cobrar. */
export const RECEIVABLES_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Accounting, ROLES.Sales];

/** AppPolicies.CreditEvaluation: consulta de buró antes de vender a crédito. */
export const CREDIT_EVALUATION_ROLES: readonly string[] = [ROLES.IT, ROLES.Sales, ROLES.Accounting];

/** AppPolicies.MaterialCatalogWrite: alta, edición, importación y baja masiva del catálogo. Existencias siguen en INVENTORY_WRITE_ROLES. */
export const MATERIAL_CATALOG_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Inventory];

/** AppPolicies.CustomersWrite: editar clientes, reclasificar, consultar buró y solicitar línea de crédito. */
export const CUSTOMER_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Sales, ROLES.Accounting];

/** DepartmentsController: alta/edición de departamentos, niveles y revisión manual de insumos. */
export const DEPARTMENT_ADMIN_ROLES: readonly string[] = [ROLES.IT, ROLES.Inventory];

/** DepartmentsController: aprobar, rechazar y surtir solicitudes de insumos desde la existencia general. */
export const SUPPLY_FULFILL_ROLES: readonly string[] = [ROLES.IT, ROLES.Inventory, ROLES.Warehouse];

/** WarehouseTransfersController: solicitar, despachar y confirmar entrada de traspasos. */
export const TRANSFER_OPERATOR_ROLES: readonly string[] = [ROLES.IT, ROLES.Inventory, ROLES.Warehouse];

/** WarehouseTransfersController: aprobar (almacén origen) y cancelar traspasos. */
export const TRANSFER_APPROVER_ROLES: readonly string[] = [ROLES.IT, ROLES.Inventory];

/** AppPolicies.MaterialHoldsWrite: separar, marcar listo para revisión, contar y reubicar apartados físicos. */
export const MATERIAL_HOLD_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Inventory, ROLES.Warehouse];

/** AppPolicies.OfficeSuppliesWrite: entradas, salidas y ajustes de insumos de oficina. */
export const OFFICE_SUPPLY_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Inventory, ROLES.Purchasing];

/** AppPolicies.CreditLineApproval: SOLO Administración y Dirección (no IT); excepción explícita a su modo de solo lectura. */
export const CREDIT_APPROVAL_ROLES: readonly string[] = [ROLES.Administrator, ROLES.Direction];

export function canApproveCredit(role: string | null | undefined): boolean {
  return isOneOf(role, CREDIT_APPROVAL_ROLES);
}

/** AppPolicies.PayablesWrite: registrar y cancelar facturas y pagos a proveedores. */
export const PAYABLES_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Accounting];

/** AppPolicies.PayablesApproval: SOLO Administración y Dirección autorizan o rechazan facturas de excepción. */
export const PAYABLES_APPROVAL_ROLES: readonly string[] = [ROLES.Administrator, ROLES.Direction];

export function canApprovePayables(role: string | null | undefined): boolean {
  return isOneOf(role, PAYABLES_APPROVAL_ROLES);
}

/** AppPolicies.TreasuryRead: cuentas, libro y saldos. */
export const TREASURY_READ_ROLES: readonly string[] = [...OVERSIGHT_ROLES, ROLES.Accounting];

/** AppPolicies.ExpensesRead: gastos y cortes de caja (también en el tablero de Compras y Tesorería). */
export const EXPENSES_READ_ROLES: readonly string[] = [...OVERSIGHT_ROLES, ROLES.Accounting, ROLES.Supervisor];

/** AppPolicies.TimeClockReports: chequeo de jornada completo (detalle por usuario, periodos, sesiones y Excel). */
export const TIME_CLOCK_DETAIL_ROLES: readonly string[] = [ROLES.IT, ROLES.Administrator];

/**
 * KPIs de jornada por área (TimeClockInsightsService): IT, Administración y Dirección (todas las sucursales) y Supervisión
 * (su sucursal). El encargado de un departamento también los ve (solo sus áreas): eso lo decide la API en /time-clock/me.
 */
export const TIME_CLOCK_KPI_ROLES: readonly string[] = [...OVERSIGHT_ROLES, ROLES.Supervisor];

/** UserScope.IsGlobal: estos roles eligen sucursal en los reportes; el resto ve solo la suya. */
export const GLOBAL_SCOPE_ROLES: readonly string[] = [...OVERSIGHT_ROLES, ROLES.Accounting];

/** AppPolicies.TreasuryWrite:cuentas, depósitos/retiros, traspasos, reposiciones y reversas. */
export const TREASURY_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Accounting];

/** AppPolicies.CashShiftOperate: abrir el turno propio, registrar ingresos/retiros y hacer el arqueo. */
export const CASH_OPERATE_ROLES: readonly string[] = [ROLES.IT, ROLES.Sales, ROLES.Accounting, ROLES.Supervisor];

/** CashShiftService.Supervisors: ven los totales en vivo de cualquier turno y aprueban diferencias (no las propias). */
export const CASH_SUPERVISOR_ROLES: readonly string[] = [ROLES.Supervisor, ROLES.Administrator, ROLES.Direction, ROLES.IT];

/** AppPolicies.SupplierReturnsWrite: capturar devoluciones a proveedor. */
export const SUPPLIER_RETURN_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Purchasing, ROLES.Inventory, ROLES.Warehouse];

/** AppPolicies.QuarantineWrite: revisar lo que está en cuarentena. */
export const QUARANTINE_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Inventory, ROLES.Warehouse];

/** AppPolicies.ExpensesWrite: capturar, enviar, pagar y cancelar gastos (aprobar lo decide la API por monto y departamento). */
export const EXPENSE_WRITE_ROLES: readonly string[] = [ROLES.IT, ROLES.Accounting];

/** AppPolicies.SalesReturns: devoluciones con nota de crédito y reembolso. */
export const SALES_RETURN_ROLES: readonly string[] = [ROLES.IT, ROLES.Sales, ROLES.Accounting];

/** AppPolicies.BranchManagement: crear y configurar sucursales (excepción explícita al solo lectura de Administración y Dirección). */
export const BRANCH_MANAGEMENT_ROLES: readonly string[] = OVERSIGHT_ROLES;

export const IT_SUPPORT_MANAGE_ROLES: readonly string[] = FULL_CONTROL_ROLES;

const normalize = (role: string | null | undefined) => (role ?? '').trim().toLowerCase();
export const isOneOf = (role: string | null | undefined, roles: readonly string[]) => {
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
