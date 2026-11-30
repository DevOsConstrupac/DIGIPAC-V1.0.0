import { Routes } from '@angular/router';
import { roleGuard } from './core/guards/role.guard';
import { authGuard } from './core/guards/guard';
import { moduleRoles } from './core/security/access';

// Los roles de cada ruta salen de core/security/access.ts.

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'login',
  },
  {
    path: 'login',
    title: 'Iniciar sesión',
    loadComponent: () =>
      import('./features/auth/pages/login-page/login-page').then(
        (component) => component.LoginPage,
      ),
  },
  {
    path: 'forgot-password',
    title: 'Recuperar contraseña',
    loadComponent: () =>
      import('./features/auth/pages/password-recovery/forgot-password-page').then((component) => component.ForgotPasswordPage),
  },
  {
    path: 'reset-password',
    title: 'Nueva contraseña',
    loadComponent: () =>
      import('./features/auth/pages/password-recovery/reset-password-page').then((component) => component.ResetPasswordPage),
  },
  {
    path: 'dashboard',
    title: 'Panel principal',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/dashboard/dashboard').then((component) => component.Dashboard),
  },
  {
    path: 'logistics',
    title: 'Tablero logístico',
    canActivate: [roleGuard(moduleRoles('logistics'))],
    loadComponent: () =>
      import('./features/logistics/logistics-board-page').then((component) => component.LogisticsBoardPage),
  },
  {
    path: 'my-supplies',
    title: 'Mis insumos',
    canActivate: [authGuard],
    loadComponent: () => import('./features/my-supplies/my-supplies-page').then((component) => component.MySuppliesPage),
  },
  {
    path: 'support',
    title: 'Soporte técnico',
    canActivate: [authGuard],
    loadComponent: () => import('./features/support/support-page').then((component) => component.SupportPage),
  },
  {
    path: 'sales',
    title: 'Ventas',
    canActivate: [roleGuard(moduleRoles('sales'))],
    loadComponent: () =>
      import('./features/sales/pages/sales-page/sales-page').then(
        (component) => component.SalesPage,
      ),
  },
  {
    path: 'sales-dashboard',
    title: 'Dashboard de ventas',
    canActivate: [roleGuard(moduleRoles('salesDashboard'))],
    loadComponent: () =>
      import('./features/sales-dashboard/sales-dashboard-page').then((component) => component.SalesDashboardPage),
  },
  {
    path: 'orders',
    title: 'Órdenes',
    canActivate: [roleGuard(moduleRoles('orders'))],
    loadComponent: () =>
      import('./features/orders-panel/orders-panel-page').then((component) => component.OrdersPanelPage),
  },
  {
    path: 'orders/:id',
    title: 'Detalle de orden',
    canActivate: [roleGuard(moduleRoles('orders'))],
    loadComponent: () =>
      import('./features/orders-panel/order-workspace-page').then((component) => component.OrderWorkspacePage),
  },
  {
    path: 'pending-orders',
    title: 'Órdenes pendientes',
    pathMatch: 'full',
    redirectTo: 'orders',
  },
  {
    path: 'sales-history',
    pathMatch: 'full',
    redirectTo: '/sales?tab=history',
  },
  {
    path: 'branches',
    title: 'Sucursales',
    canActivate: [roleGuard(moduleRoles('branches'))],
    loadComponent: () => import('./features/branches/branches-page').then((component) => component.BranchesPage),
  },
  {
    path: 'customers',
    title: 'Clientes',
    canActivate: [roleGuard(moduleRoles('customers'))],
    loadComponent: () => import('./features/customers/customers-page').then((component) => component.CustomersPage),
  },
  {
    path: 'accounting',
    title: 'Contabilidad',
    canActivate: [roleGuard(moduleRoles('accounting'))],
    loadComponent: () =>
      import('./features/accounting/accounting-page').then((component) => component.AccountingPage),
  },
  {
    path: 'payables',
    title: 'Cuentas por pagar',
    canActivate: [roleGuard(moduleRoles('payables'))],
    loadComponent: () =>
      import('./features/payables/payables-page').then((component) => component.PayablesPage),
  },
  {
    path: 'treasury',
    title: 'Tesorería y gastos',
    canActivate: [roleGuard(moduleRoles('treasury'))],
    loadComponent: () =>
      import('./features/treasury/treasury-page').then((component) => component.TreasuryPage),
  },
  {
    path: 'cash-register',
    title: 'Caja por turno',
    canActivate: [roleGuard(moduleRoles('cashRegister'))],
    loadComponent: () =>
      import('./features/cash-register/cash-register-page').then((component) => component.CashRegisterPage),
  },
  {
    path: 'supplier-returns',
    title: 'Devoluciones y cuarentena',
    canActivate: [roleGuard(moduleRoles('supplierReturns'))],
    loadComponent: () =>
      import('./features/supplier-returns/supplier-returns-page').then((component) => component.SupplierReturnsPage),
  },
  {
    path: 'purchasing-reports',
    title: 'Tablero de Compras y Tesorería',
    canActivate: [roleGuard(moduleRoles('purchasingReports'))],
    loadComponent: () =>
      import('./features/purchasing-reports/purchasing-reports-page').then((component) => component.PurchasingReportsPage),
  },
  {
    path: 'time-clock',
    title: 'Reloj checador',
    canActivate: [roleGuard(moduleRoles('timeClock'))],
    loadComponent: () => import('./features/time-clock/time-clock-page').then((component) => component.TimeClockPage),
  },
  {
    path: 'inventory',
    title: 'Inventario',
    canActivate: [roleGuard(moduleRoles('inventory'))],
    loadComponent: () =>
      import('./features/inventory/pages/inventory-page/inventory-page').then(
        (component) => component.InventoryPage,
      ),
  },
  {
    path: 'purchases',
    title: 'Compras',
    canActivate: [roleGuard(moduleRoles('purchases'))],
    loadComponent: () =>
      import('./features/purchases/pages/purchases-page/purchases-page').then(
        (component) => component.PurchasesPage,
      ),
  },
  {
    path: 'routes',
    title: 'Rutas',
    canActivate: [roleGuard(moduleRoles('routes'))],
    loadComponent: () =>
      import('./features/routes/pages/routes-page/routes-page').then(
        (component) => component.RoutesPage,
      ),
  },
  {
    path: 'users',
    title: 'Usuarios',
    canActivate: [roleGuard(moduleRoles('users'))],
    loadComponent: () =>
      import('./features/users/pages/users-page/users-page').then(
        (component) => component.UsersPage,
      ),
  },
  {
    path: 'price-lists',
    title: 'Listas de precios',
    canActivate: [roleGuard(moduleRoles('priceLists'))],
    loadComponent: () =>
      import('./features/price-lists/price-lists-page').then((component) => component.PriceListsPage),
  },
  {
    path: 'vehicles',
    title: 'Vehículos',
    canActivate: [roleGuard(moduleRoles('vehicles'))],
    loadComponent: () =>
      import('./features/vehicles/pages/vehicles-page/vehicles-page').then(
        (component) => component.VehiclesPage,
      ),
  },
  {
    path: 'warehouses',
    title: 'Almacenes y sucursales',
    canActivate: [roleGuard(moduleRoles('warehouses'))],
    loadComponent: () =>
      import('./features/warehouses/warehouses-page').then((component) => component.WarehousesPage),
  },
  {
    path: 'tracking',
    title: 'Seguimiento',
    canActivate: [roleGuard(moduleRoles('tracking'))],
    loadComponent: () =>
      import('./features/tracking/pages/tracking-page/tracking-page').then(
        (component) => component.TrackingPage,
      ),
  },
  {
    path: 'loads',
    title: 'Cargas',
    canActivate: [roleGuard(moduleRoles('loads'))],
    loadComponent: () =>
      import('./features/loads/pages/loads-page/loads-page').then(
        (component) => component.LoadsPage,
      ),
  },
  {
    path: 'it',
    title: 'IT y mesa de ayuda',
    canActivate: [roleGuard(moduleRoles('it'))],
    loadComponent: () => import('./features/it/it-page').then((component) => component.ItPage),
  },
  {
    path: '**',
    redirectTo: 'login',
  },
];
