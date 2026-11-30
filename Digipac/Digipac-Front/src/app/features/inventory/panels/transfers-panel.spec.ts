import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../../environments/environment';
import { WarehouseTransfer } from '../../../core/models/purchases.model';
import { TransfersPanel } from './transfers-panel';

const api = environment.apiBaseUrl;

const transfer = (overrides: Partial<WarehouseTransfer> = {}): WarehouseTransfer => ({
  id: 5, folio: 'MTZ-TRA-000005', sourceWarehouseId: 1, sourceWarehouseName: 'Matriz Mérida', destinationWarehouseId: 2,
  destinationWarehouseName: 'Sucursal Norte', status: 'InTransit', deliveryOrderId: null, requestedByUserId: 'u1', createdAtUtc: '2026-11-24T15:00:00Z',
  approvedByUserId: 'u2', approvedAtUtc: '2026-11-24T16:00:00Z', receivedByUserId: null, receivedAtUtc: null,
  lines: [{ id: 9, materialId: 3, partNumber: 'CEM-50', description: 'Cemento gris 50 kg', quantity: 20, shippedQuantity: 20, receivedQuantity: null }],
  kind: 'Inventory', shippedAtUtc: '2026-11-24T17:00:00Z', hasDiscrepancies: false, availableActions: ['receive'], findings: [],
  ...overrides,
});

describe('TransfersPanel · traspasos con tránsito y entrada confirmada', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TransfersPanel],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function render(items: WarehouseTransfer[], canOperate = true, canApprove = true) {
    const fixture = TestBed.createComponent(TransfersPanel);
    fixture.componentRef.setInput('canOperate', canOperate);
    fixture.componentRef.setInput('canApprove', canApprove);
    fixture.detectChanges();
    http.expectOne((req) => req.url === `${api}/transfers` && req.method === 'GET').flush(items);
    http.expectOne((req) => req.url === `${api}/warehouses`).flush([
      { id: 1, code: 'MTZ', name: 'Matriz Mérida', address: 'x', type: 'Warehouse', latitude: null, longitude: null, folioPrefix: 'MTZ' },
      { id: 2, code: 'SUC-NTE', name: 'Sucursal Norte', address: 'y', type: 'Branch', latitude: null, longitude: null, folioPrefix: 'NTE' },
    ]);
    fixture.detectChanges();
    return fixture;
  }

  it('lists transfers with their status and the receive action for the destination', () => {
    const fixture = render([transfer()]);
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('MTZ-TRA-000005');
    expect(text).toContain('Matriz Mérida → Sucursal Norte');
    expect(text).toContain('Confirmar entrada');
  });

  it('keeps every row aligned: action buttons live inside .cell-actions, never as direct children of the cell', () => {
    const fixture = render([transfer(), transfer({ id: 6, folio: 'MTZ-TRA-000006', status: 'Requested', availableActions: ['approve', 'cancel'] })]);
    const cells = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('table[aria-label="Traspasos"] > tbody > tr > td.actions'));
    expect(cells.length).toBe(2);
    for (const cell of cells) {
      expect(cell.children.length).toBe(1);
      expect(cell.firstElementChild?.classList.contains('cell-actions')).toBe(true);
      expect(cell.querySelectorAll(':scope > button').length).toBe(0);
    }
  });

  it('requests a merchandise transfer validating the source availability', () => {
    const fixture = render([]);
    const page = fixture.componentInstance;

    page.toggleCreate();
    page.draftSource = 1;
    page.loadOptions();
    http.expectOne((req) => req.url === `${api}/inventory/stocks`).flush([
      { id: 1, warehouseId: 1, materialId: 3, materialDescription: 'Cemento gris 50 kg', unitOfMeasure: 'SACO', quantityOnHand: 50,
        quantityReserved: 10, availableQuantity: 40, averageUnitCost: 100, updatedAtUtc: '2026-11-24T00:00:00Z' },
    ]);
    page.draftDestination = 2;
    page.draftLines = [{ itemId: 3, quantity: 45 }];
    expect(page.draftProblem()).toContain('superan');

    page.draftLines = [{ itemId: 3, quantity: 20 }];
    expect(page.draftProblem()).toBeNull();
    page.create();

    const request = http.expectOne((req) => req.url === `${api}/transfers` && req.method === 'POST');
    expect(request.request.body).toEqual({
      kind: 'Inventory', sourceWarehouseId: 1, destinationWarehouseId: 2, notes: null, lines: [{ materialId: 3, quantity: 20 }],
    });
    request.flush(transfer({ status: 'Requested', availableActions: ['approve', 'cancel'] }));
    http.expectOne((req) => req.url === `${api}/transfers` && req.method === 'GET').flush([]);
  });

  it('confirms the entry with the real quantity and the reason of the difference', () => {
    const fixture = render([transfer()]);
    const page = fixture.componentInstance;

    page.openDetail(transfer(), true);
    http.expectOne(`${api}/transfers/5`).flush(transfer());
    expect(page.receiving()).toBe(true);

    page.arrived[9] = 17;
    page.arrivalNotes[9] = ' 3 sacos rotos ';
    expect(page.pendingDifferences(page.detail()!)).toBe(1);
    page.receive(page.detail()!);

    const request = http.expectOne(`${api}/transfers/5/receive`);
    expect(request.request.body).toEqual({ notes: null, lines: [{ lineId: 9, receivedQuantity: 17, notes: '3 sacos rotos' }] });
    request.flush(transfer({ status: 'Received', hasDiscrepancies: true, availableActions: [] }));
    http.expectOne((req) => req.url === `${api}/transfers` && req.method === 'GET').flush([]);
  });

  it('hides the operation buttons for read-only roles', () => {
    const fixture = render([transfer()], false, false);
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).not.toContain('Nuevo traspaso');
    expect(element.textContent).not.toContain('Confirmar entrada');
    expect(element.textContent).toContain('Detalle');
  });
});
