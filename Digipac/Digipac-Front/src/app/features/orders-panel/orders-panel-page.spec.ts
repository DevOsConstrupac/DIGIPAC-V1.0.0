import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { WorkflowInboxItem, WorkflowInboxResponse } from '../../core/models/workflow.model';
import { OrdersPanelPage } from './orders-panel-page';

const inboxUrl = `${environment.apiBaseUrl}/workflow/inbox`;
const optionsUrl = `${environment.apiBaseUrl}/workflow/orders/bulk/options`;
const transitionUrl = `${environment.apiBaseUrl}/workflow/orders/bulk/transition`;

const item = (orderId: number, overrides: Partial<WorkflowInboxItem> = {}): WorkflowInboxItem => ({
  orderId, externalFolio: null, customer: `Cliente ${orderId}`, deliveryAddress: 'Calle 60', sector: 'Centro', weight: 100,
  status: 1, statusLabel: 'Creado', department: 'Sales', departmentLabel: 'Ventas', taskTitle: 'Validar pedido de venta',
  assignedToUserId: null, assignedToUsername: null, stageEnteredAtUtc: '2026-11-08T15:00:00Z', scheduledDate: null,
  isPriority: false, priorityLevel: 0, canAct: true, isMine: false, ...overrides,
});

const inbox = (items: WorkflowInboxItem[]): WorkflowInboxResponse => ({
  items, page: 1, pageSize: 25, totalItems: items.length, totalPages: 1,
  departments: [{ department: 'Sales', label: 'Ventas', count: items.length }],
  pendingReturns: [], isSupervisory: true, myDepartment: null,
});

const wait = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms));

describe('OrdersPanelPage · acciones en masa', () => {
  let http: HttpTestingController;

  function signInAs(role: string): void {
    sessionStorage.setItem('digipac_session', JSON.stringify({ username: 'usuario', role, expiresAtUtc: '2099-01-01T00:00:00Z' }));
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [OrdersPanelPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    sessionStorage.clear();
  });

  async function create(items: WorkflowInboxItem[]) {
    const fixture = TestBed.createComponent(OrdersPanelPage);
    fixture.detectChanges();
    http.expectOne((req) => req.url === inboxUrl).flush(inbox(items));
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  }

  it('shows selection checkboxes and moves the selected orders in one transactional request (IT)', async () => {
    signInAs('IT');
    const fixture = await create([item(1), item(2), item(3)]);
    const page = fixture.componentInstance;
    const host = fixture.nativeElement as HTMLElement;

    expect(host.querySelectorAll('td.issues__check input[type="checkbox"]').length).toBe(3);
    expect(host.querySelector('.bulk-bar')).toBeNull();

    page.toggleSelected(page.items()[0], true);
    page.toggleSelected(page.items()[2], true);
    fixture.detectChanges();
    expect(host.querySelector('.bulk-bar')).not.toBeNull();

    await wait(300);
    const options = http.expectOne(optionsUrl);
    expect(options.request.body).toEqual({ orderIds: [1, 3] });
    options.flush({
      ordersCount: 2,
      options: [{ status: 17, statusLabel: 'Pendiente de validación por inventario', kind: 'Advance', requiresReason: false, style: 'primary' }],
    });

    page.setBulkTarget(17);
    page.requestBulkApply();
    expect(page.bulkConfirming()).toBe(true);
    page.confirmBulkApply();

    const transition = http.expectOne(transitionUrl);
    expect(transition.request.method).toBe('POST');
    expect(transition.request.body).toEqual({ orderIds: [1, 3], targetStatus: 17, reason: null });
    transition.flush({ updated: 2, items: [] });

    // Tras aplicar: selección limpia y bandeja recargada.
    http.expectOne((req) => req.url === inboxUrl).flush(inbox([item(2)]));
    expect(page.selectedCount()).toBe(0);
    await wait(300);
  });

  it('blocks applying a target that requires a reason until one is typed', async () => {
    signInAs('IT'); // acciones en masa: solo IT
    const fixture = await create([item(1)]);
    const page = fixture.componentInstance;

    page.toggleSelected(page.items()[0], true);
    await wait(300);
    http.expectOne(optionsUrl).flush({
      ordersCount: 1,
      options: [{ status: 11, statusLabel: 'Cancelado', kind: 'Cancel', requiresReason: true, style: 'danger' }],
    });

    page.setBulkTarget(11);
    expect(page.bulkCanApply()).toBe(false);
    page.bulkReason.set('Cliente canceló');
    expect(page.bulkCanApply()).toBe(true);
  });

  it('never renders selection or the bulk bar for operational roles', async () => {
    signInAs('Sales');
    const fixture = await create([item(1), item(2)]);
    const page = fixture.componentInstance;
    const host = fixture.nativeElement as HTMLElement;

    expect(page.canBulk()).toBe(false);
    expect(host.querySelector('.issues__check')).toBeNull();

    page.toggleSelected(page.items()[0], true);
    fixture.detectChanges();
    expect(page.selectedCount()).toBe(0);
    expect(host.querySelector('.bulk-bar')).toBeNull();
  });
});
