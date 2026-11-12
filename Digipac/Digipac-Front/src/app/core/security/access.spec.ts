import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { AppNotification } from '../models/notifications.model';
import { NotificationsService } from '../services/notifications';
import {
  AppModule,
  DIRECTION_EXCLUDED_MODULES,
  INVENTORY_WRITE_ROLES,
  IT_SUPPORT_MANAGE_ROLES,
  LOAD_WRITE_ROLES,
  MODULE_ACCESS,
  PRICE_LIST_WRITE_ROLES,
  PURCHASE_REQUEST_ROLES,
  canAccess,
  canUseBulkActions,
  canWrite,
  hasAnyRole,
  hidesInventoryCosts,
  hidesOrderFinancials,
  hidesPurchaseCosts,
  isReadOnlyRole,
  moduleRoles,
  roleLabel,
} from './access';

describe('canUseBulkActions', () => {
  it('solo IT (control total) usa acciones en masa', () => {
    expect(['IT', ' it '].every(canUseBulkActions)).toBe(true);
    expect(['Administrator', 'Direction', 'Sales', 'Inventory', 'Logistics', 'Supervisor', 'Driver', 'Purchasing', 'Warehouse', '*', '', null, undefined]
      .some(canUseBulkActions)).toBe(false);
  });
});

const all = (role: string, modules: AppModule[]) => modules.every((module) => canAccess(role, module));
const none = (role: string, modules: AppModule[]) => !modules.some((module) => canAccess(role, module));
const EVERY_MODULE = Object.keys(MODULE_ACCESS) as AppModule[];
const OPERATIONAL_AND_COMMERCIAL = EVERY_MODULE.filter((module) => !DIRECTION_EXCLUDED_MODULES.includes(module));

describe('Gobernanza de roles (4 niveles)', () => {
  it('IT: control total en absolutamente todos los módulos, con escritura', () => {
    expect(all('IT', EVERY_MODULE)).toBe(true);
    for (const writers of [INVENTORY_WRITE_ROLES, PRICE_LIST_WRITE_ROLES, LOAD_WRITE_ROLES, PURCHASE_REQUEST_ROLES, IT_SUPPORT_MANAGE_ROLES]) {
      expect(canWrite('IT', writers)).toBe(true);
    }
    expect(isReadOnlyRole('IT')).toBe(false);
  });

  it('Administración: ve todo (también Usuarios e IT) pero no escribe en nada', () => {
    expect(all('Administrator', EVERY_MODULE)).toBe(true);
    expect(isReadOnlyRole('Administrator')).toBe(true);
    for (const writers of [INVENTORY_WRITE_ROLES, PRICE_LIST_WRITE_ROLES, LOAD_WRITE_ROLES, PURCHASE_REQUEST_ROLES, IT_SUPPORT_MANAGE_ROLES, ['Administrator']]) {
      expect(canWrite('Administrator', writers)).toBe(false);
    }
  });

  it('Dirección: ve lo operativo y comercial, sin IT ni Usuarios y sin escribir', () => {
    expect(all('Direction', OPERATIONAL_AND_COMMERCIAL)).toBe(true);
    expect(none('Direction', ['it', 'users'])).toBe(true);
    expect(moduleRoles('it')).not.toContain('Direction');
    expect(moduleRoles('users')).not.toContain('Direction');
    expect(isReadOnlyRole(' direction ')).toBe(true);
    expect(canWrite('Direction', ['Direction'])).toBe(false);
  });

  it('Almacén: Órdenes y Cargas para surtido/carga, Compras solo recepción y sin costos', () => {
    expect(all('Warehouse', ['orders', 'loads', 'purchases', 'inventory'])).toBe(true);
    expect(canWrite('Warehouse', LOAD_WRITE_ROLES)).toBe(false);
    expect(canWrite('Warehouse', PURCHASE_REQUEST_ROLES)).toBe(false);
    expect(hidesPurchaseCosts('Warehouse')).toBe(true);
    expect(hidesOrderFinancials('Warehouse')).toBe(true);
    expect(none('Warehouse', ['sales', 'priceLists', 'users', 'it'])).toBe(true);
  });

  it('Ventas: Listas de precios e Inventario en solo lectura, sin costos', () => {
    expect(all('Sales', ['sales', 'salesDashboard', 'salesHistory', 'orders', 'support', 'priceLists', 'inventory'])).toBe(true);
    expect(none('Sales', ['logistics', 'routes', 'tracking', 'vehicles', 'users', 'it', 'purchases'])).toBe(true);
    expect(canWrite('Sales', PRICE_LIST_WRITE_ROLES)).toBe(false);
    expect(canWrite('Sales', INVENTORY_WRITE_ROLES)).toBe(false);
    expect(hidesInventoryCosts('Sales')).toBe(true);
  });

  it('Chofer: sus órdenes y seguimiento, sin importes', () => {
    expect(all('Driver', ['orders', 'tracking', 'support'])).toBe(true);
    expect(none('Driver', ['sales', 'loads', 'inventory', 'purchases', 'priceLists'])).toBe(true);
    expect(hidesOrderFinancials('Driver')).toBe(true);
  });

  it('Supervisor ve supervisión y tableros logísticos, no ventas ni inventario', () => {
    expect(all('Supervisor', ['orders', 'logistics', 'loads', 'routes', 'tracking'])).toBe(true);
    expect(none('Supervisor', ['sales', 'salesHistory', 'inventory', 'vehicles', 'users'])).toBe(true);
  });

  it('inventario: solo IT escribe', () => {
    expect(canWrite('Inventory', INVENTORY_WRITE_ROLES)).toBe(false);
    expect(canWrite('Warehouse', INVENTORY_WRITE_ROLES)).toBe(false);
    expect(canWrite(' it ', INVENTORY_WRITE_ROLES)).toBe(true);
    expect(canWrite(null, INVENTORY_WRITE_ROLES)).toBe(false);
    expect(hasAnyRole(null, INVENTORY_WRITE_ROLES)).toBe(false);
  });

  it('muestra el rol en español', () => {
    expect(roleLabel('Warehouse')).toBe('Almacén');
    expect(roleLabel('Direction')).toBe('Dirección');
  });
});

describe('Bandeja de notificaciones', () => {
  const api = `${environment.apiBaseUrl}/notifications`;
  const note = (id: number, entityId: number): AppNotification => ({
    id, title: `Pedido #${entityId}`, message: 'Tarea nueva', link: `/orders/${entityId}`, module: 'Orders',
    entityType: 'DeliveryOrder', entityId, department: 'Logistics', departmentLabel: 'Logística',
    isRead: false, isCompleted: false, createdAtUtc: '2026-11-09T18:00:00Z',
  });

  let service: NotificationsService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr()] });
    service = TestBed.inject(NotificationsService);
    http = TestBed.inject(HttpTestingController);
    service.items.set([note(1, 10), note(2, 10), note(3, 11)]);
    service.unreadCount.set(3);
  });

  afterEach(() => http.verify());

  it('abrir una notificación la retira de la bandeja', async () => {
    const done = service.markRead(service.items()[2]);
    http.expectOne(`${api}/3/read`).flush(null);
    await done;
    expect(service.items().map((item) => item.id)).toEqual([1, 2]);
    expect(service.unreadCount()).toBe(2);
  });

  it('si el servidor falla, la notificación vuelve', async () => {
    const done = service.markRead(service.items()[0]);
    http.expectOne(`${api}/1/read`).flush(null, { status: 500, statusText: 'Error' });
    await done;
    expect(service.items().length).toBe(3);
    expect(service.unreadCount()).toBe(3);
  });

  it('abrir el pedido descarta todos sus avisos', async () => {
    const done = service.dismissEntity('DeliveryOrder', 10);
    const request = http.expectOne((req) => req.url === `${api}/dismiss`);
    expect(request.request.params.get('entityId')).toBe('10');
    request.flush({ dismissed: 2 });
    await done;
    expect(service.items().map((item) => item.id)).toEqual([3]);
    expect(service.unreadCount()).toBe(1);
  });
});
