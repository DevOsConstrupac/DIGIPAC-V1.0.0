import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { AppNotification } from '../models/notifications.model';
import { NotificationsService } from '../services/notifications';
import { AppModule, INVENTORY_WRITE_ROLES, canAccess, canUseBulkActions, hasAnyRole, roleLabel } from './access';

describe('canUseBulkActions', () => {
  it('only allows Administrator, Owner and IT', () => {
    expect(['Administrator', 'Owner', 'IT', ' it '].every(canUseBulkActions)).toBe(true);
    expect(['Sales', 'Inventory', 'Logistics', 'Supervisor', 'Driver', 'Purchasing', 'Warehouse', '*', '', null, undefined].some(canUseBulkActions)).toBe(false);
  });
});

const all = (role: string, modules: AppModule[]) => modules.every((module) => canAccess(role, module));
const none = (role: string, modules: AppModule[]) => !modules.some((module) => canAccess(role, module));

describe('Matriz de acceso por rol', () => {
  it('Ventas solo entra a su módulo y a sus tareas', () => {
    expect(all('Sales', ['sales', 'salesDashboard', 'salesHistory', 'orders', 'support'])).toBe(true);
    expect(none('Sales', ['inventory', 'logistics', 'routes', 'tracking', 'vehicles', 'users', 'it', 'priceLists'])).toBe(true);
  });

  it('Supervisor ve supervisión y tableros logísticos, no ventas ni inventario', () => {
    expect(all('Supervisor', ['orders', 'logistics', 'loads', 'routes', 'tracking'])).toBe(true);
    expect(none('Supervisor', ['sales', 'salesHistory', 'inventory', 'vehicles', 'users'])).toBe(true);
  });

  it('Administración, Dirección e IT tienen acceso completo', () => {
    for (const role of ['Administrator', 'Owner', 'IT']) {
      expect(all(role, ['sales', 'inventory', 'users', 'it', 'priceLists', 'logistics'])).toBe(true);
    }
  });

  it('inventario: solo Administración, Dirección e IT escriben', () => {
    expect(hasAnyRole('Inventory', INVENTORY_WRITE_ROLES)).toBe(false);
    expect(hasAnyRole('Warehouse', INVENTORY_WRITE_ROLES)).toBe(false);
    expect(hasAnyRole(' owner ', INVENTORY_WRITE_ROLES)).toBe(true);
    expect(hasAnyRole(null, INVENTORY_WRITE_ROLES)).toBe(false);
  });

  it('muestra el rol en español', () => {
    expect(roleLabel('Warehouse')).toBe('Almacén');
    expect(roleLabel('Owner')).toBe('Dirección');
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
