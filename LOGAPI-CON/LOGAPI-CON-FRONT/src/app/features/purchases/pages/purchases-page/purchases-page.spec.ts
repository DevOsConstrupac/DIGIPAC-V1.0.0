import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../../../environments/environment';
import { PurchaseDashboard, PurchaseOrder } from '../../../../core/models/purchases.model';
import { PurchasesPage } from './purchases-page';

const api = environment.apiBaseUrl;

const DASHBOARD: PurchaseDashboard = {
  totalOrders: 2, pendingOrders: 1, activeOrders: 0, receivedOrders: 0, cancelledOrders: 0,
  totalCommittedAmount: 1500, catalogMaterials: 30, recentOrders: [], requestOrders: 1,
};

function order(overrides: Partial<PurchaseOrder> = {}): PurchaseOrder {
  return {
    id: 7, folio: 'SOL-000007', supplierId: null, supplierName: null, destinationWarehouseId: 1, destinationWarehouseName: 'Matriz',
    status: 'Draft', deliveryOrderId: null, totalAmount: 1000, createdByUserId: 'u1', createdAtUtc: '2026-11-08T10:00:00',
    approvedByUserId: null, approvedAtUtc: null, notes: 'Reposición', requestFolio: null, convertedAtUtc: null, cancelledAtUtc: null,
    cancellationReason: null, availableActions: ['linkSupplier', 'convert', 'cancel'],
    lines: [{ id: 70, lineNumber: 1, materialId: 3, partNumber: 'CEM-50', description: 'Cemento gris', quantity: 10, receivedQuantity: 0, pendingQuantity: 10, unitCost: 100, totalCost: 1000 }],
    ...overrides,
  };
}

describe('PurchasesPage', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PurchasesPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function createLoaded(orders: PurchaseOrder[]) {
    const fixture = TestBed.createComponent(PurchasesPage);
    await fixture.whenStable();
    http.expectOne(`${api}/purchases/dashboard`).flush(DASHBOARD);
    http.expectOne((req) => req.url === `${api}/purchases`).flush(orders);
    http.expectOne((req) => req.url === `${api}/suppliers`).flush([{ id: 4, supplierCode: 'P4', legalName: 'Cementos del Golfo', taxId: '', contactName: '', phone: '', email: '', isActive: true }]);
    http.expectOne((req) => req.url === `${api}/warehouses`).flush([]);
    return fixture;
  }

  it('renders data as soon as the API answers, without any user interaction (zoneless regression)', async () => {
    const fixture = await createLoaded([order()]);

    // Sin detectChanges manual ni clics: los signals programan el repintado.
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('SOL-000007');
    expect(text).toContain('Por definir');
    expect(text).toContain('Solicitud');
  });

  it('links a supplier and converts the request into a purchase order', async () => {
    const fixture = await createLoaded([order()]);
    const page = fixture.componentInstance;
    page.select(page.orders()[0]);

    page.supplierChoice.set(4);
    page.linkSupplier();
    const link = http.expectOne(`${api}/purchases/7/supplier`);
    expect(link.request.body).toEqual({ supplierId: 4 });
    link.flush(order({ supplierId: 4, supplierName: 'Cementos del Golfo' }));
    http.expectOne(`${api}/purchases/dashboard`).flush(DASHBOARD);
    http.expectOne((req) => req.url === `${api}/purchases`).flush([order({ supplierId: 4, supplierName: 'Cementos del Golfo' })]);

    page.convert();
    http.expectOne(`${api}/purchases/7/convert`).flush(order({
      folio: 'OC-000007', requestFolio: 'SOL-000007', status: 'PendingApproval', supplierId: 4, supplierName: 'Cementos del Golfo',
      availableActions: ['linkSupplier', 'approve', 'cancel'],
    }));
    http.expectOne(`${api}/purchases/dashboard`).flush(DASHBOARD);
    http.expectOne((req) => req.url === `${api}/purchases`).flush([]);
    await fixture.whenStable();

    expect(page.selected()?.folio).toBe('OC-000007');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Aprobar');
  });

  it('sends a partial receipt only for lines with quantity and blocks over-receipts', async () => {
    const approved = order({
      folio: 'OC-000008', id: 8, status: 'Approved', supplierId: 4, supplierName: 'Cementos del Golfo', availableActions: ['receive', 'cancel'],
      lines: [
        { id: 80, lineNumber: 1, materialId: 3, partNumber: 'CEM-50', description: 'Cemento', quantity: 10, receivedQuantity: 0, pendingQuantity: 10, unitCost: 100, totalCost: 1000 },
        { id: 81, lineNumber: 2, materialId: 5, partNumber: 'VAR-38', description: 'Varilla', quantity: 5, receivedQuantity: 0, pendingQuantity: 5, unitCost: 90, totalCost: 450 },
      ],
    });
    const fixture = await createLoaded([approved]);
    const page = fixture.componentInstance;
    page.select(approved);

    page.setReceiveQuantity(80, 11);
    page.receive();
    http.expectNone(`${api}/purchases/8/receive`); // excede lo pendiente

    page.setReceiveQuantity(80, 4);
    page.setReceiveQuantity(81, 0);
    page.receive();
    const receipt = http.expectOne(`${api}/purchases/8/receive`);
    expect(receipt.request.body).toEqual({ lines: [{ lineId: 80, quantity: 4 }] });
    receipt.flush({ ...approved, status: 'PartiallyReceived', availableActions: ['receive'] });
    http.expectOne(`${api}/purchases/dashboard`).flush(DASHBOARD);
    http.expectOne((req) => req.url === `${api}/purchases`).flush([]);

    expect(page.selected()?.status).toBe('PartiallyReceived');
  });

  it('requires a reason before cancelling', async () => {
    const fixture = await createLoaded([order()]);
    const page = fixture.componentInstance;
    page.select(page.orders()[0]);

    page.beginCancel();
    page.cancelReason.set('no');
    page.confirmCancel();
    http.expectNone(`${api}/purchases/7/cancel`);

    page.cancelReason.set('Se compró por otro canal');
    page.confirmCancel();
    const cancel = http.expectOne(`${api}/purchases/7/cancel`);
    expect(cancel.request.body).toEqual({ reason: 'Se compró por otro canal' });
    cancel.flush(order({ status: 'Cancelled', availableActions: [], cancellationReason: 'Se compró por otro canal' }));
    http.expectOne(`${api}/purchases/dashboard`).flush(DASHBOARD);
    http.expectOne((req) => req.url === `${api}/purchases`).flush([]);
  });
});
