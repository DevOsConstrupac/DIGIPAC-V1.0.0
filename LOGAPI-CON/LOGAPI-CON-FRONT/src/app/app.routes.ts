import { Routes } from '@angular/router';
import { roleGuard } from './core/guards/role.guard';
import { authGuard } from './core/guards/guard';
import { moduleRoles } from './core/security/access';

// Cada ruta toma sus roles de la matriz única `core/security/access.ts` (espejo de AppPolicies.cs).

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'login',
  },
  {
    path: 'login',
    loadComponent: () =>
      import('./features/auth/pages/login-page/login-page').then(
        (component) => component.LoginPage,
      ),
  },
  {
    // Recuperación de contraseña (pública). El login no se modifica: el acceso a esta pantalla
    // vive en la capa de la app (ForgotPasswordLink) y no dentro de los archivos del login.
    path: 'forgot-password',
    loadComponent: () =>
      import('./features/auth/pages/password-recovery/forgot-password-page').then((component) => component.ForgotPasswordPage),
  },
  {
    path: 'reset-password',
    loadComponent: () =>
      import('./features/auth/pages/password-recovery/reset-password-page').then((component) => component.ResetPasswordPage),
  },
  {
    path: 'dashboard',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/dashboard/dashboard').then((component) => component.Dashboard),
  },
  {
    // Tablero logístico con chips de estado (mismos roles que GET /api/Orders/logistics-board).
    path: 'logistics',
    canActivate: [roleGuard(moduleRoles('logistics'))],
    loadComponent: () =>
      import('./features/logistics/logistics-board-page').then((component) => component.LogisticsBoardPage),
  },
  {
    // Mesa de ayuda para todos: cualquier usuario autenticado levanta tickets y sigue los suyos.
    path: 'support',
    canActivate: [authGuard],
    loadComponent: () => import('./features/support/support-page').then((component) => component.SupportPage),
  },
  {
    path: 'sales',
    canActivate: [roleGuard(moduleRoles('sales'))],
    loadComponent: () =>
      import('./features/sales/pages/sales-page/sales-page').then(
        (component) => component.SalesPage,
      ),
  },
  {
    // Analítica de ventas (BI): mismos roles que la API de Ventas.
    path: 'sales-dashboard',
    canActivate: [roleGuard(moduleRoles('salesDashboard'))],
    loadComponent: () =>
      import('./features/sales-dashboard/sales-dashboard-page').then((component) => component.SalesDashboardPage),
  },
  {
    // Panel de órdenes por departamento (antes "pending-orders").
    path: 'orders',
    canActivate: [roleGuard(moduleRoles('orders'))],
    loadComponent: () =>
      import('./features/orders-panel/orders-panel-page').then((component) => component.OrdersPanelPage),
  },
  {
    // Interfaz de trabajo del departamento sobre un pedido.
    path: 'orders/:id',
    canActivate: [roleGuard(moduleRoles('orders'))],
    loadComponent: () =>
      import('./features/orders-panel/order-workspace-page').then((component) => component.OrderWorkspacePage),
  },
  {
    path: 'pending-orders',
    pathMatch: 'full',
    redirectTo: 'orders',
  },
  {
    path: 'sales-history',
    canActivate: [roleGuard(moduleRoles('salesHistory'))],
    loadComponent: () =>
      import('./features/sales-history/sales-history-page').then(
        (component) => component.SalesHistoryPage,
      ),
  },
  {
    path: 'inventory',
    canActivate: [roleGuard(moduleRoles('inventory'))],
    loadComponent: () =>
      import('./features/inventory/pages/inventory-page/inventory-page').then(
        (component) => component.InventoryPage,
      ),
  },
  {
    path: 'purchases',
    canActivate: [roleGuard(moduleRoles('purchases'))],
    loadComponent: () =>
      import('./features/purchases/pages/purchases-page/purchases-page').then(
        (component) => component.PurchasesPage,
      ),
  },
  {
    path: 'routes',
    canActivate: [roleGuard(moduleRoles('routes'))],
    loadComponent: () =>
      import('./features/routes/pages/routes-page/routes-page').then(
        (component) => component.RoutesPage,
      ),
  },
  {
    path: 'users',
    canActivate: [roleGuard(moduleRoles('users'))],
    loadComponent: () =>
      import('./features/users/pages/users-page/users-page').then(
        (component) => component.UsersPage,
      ),
  },
  {
    // Listas de precios: exclusivo de Administrador, Dueño e IT (la API aplica la misma restricción).
    path: 'price-lists',
    canActivate: [roleGuard(moduleRoles('priceLists'))],
    loadComponent: () =>
      import('./features/price-lists/price-lists-page').then((component) => component.PriceListsPage),
  },
  {
    path: 'vehicles',
    canActivate: [roleGuard(moduleRoles('vehicles'))],
    loadComponent: () =>
      import('./features/vehicles/pages/vehicles-page/vehicles-page').then(
        (component) => component.VehiclesPage,
      ),
  },
  {
    // Catálogo de almacenes y sucursales (mismos roles que POST/PUT /api/warehouses).
    path: 'warehouses',
    canActivate: [roleGuard(moduleRoles('warehouses'))],
    loadComponent: () =>
      import('./features/warehouses/warehouses-page').then((component) => component.WarehousesPage),
  },
  {
    path: 'tracking',
    canActivate: [roleGuard(moduleRoles('tracking'))],
    loadComponent: () =>
      import('./features/tracking/pages/tracking-page/tracking-page').then(
        (component) => component.TrackingPage,
      ),
  },
  {
    path: 'loads',
    canActivate: [roleGuard(moduleRoles('loads'))],
    loadComponent: () =>
      import('./features/loads/pages/loads-page/loads-page').then(
        (component) => component.LoadsPage,
      ),
  },
  {
    // Mesa de ayuda (Kanban) y Health Dashboard: exclusivo de Administración e IT
    // (la API aplica la misma restricción con la política ItSupport).
    path: 'it',
    canActivate: [roleGuard(moduleRoles('it'))],
    loadComponent: () => import('./features/it/it-page').then((component) => component.ItPage),
  },
  {
    path: '**',
    redirectTo: 'login',
  },
];
