import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../../environments/environment';
import { AuditOrder } from '../../../core/services/audits';
import { AuditOrdersPanel } from './audit-orders-panel';

const orders = `${environment.apiBaseUrl}/inventory/audit-orders`;
const findings = `${environment.apiBaseUrl}/inventory/findings`;

const order = (overrides: Partial<AuditOrder> = {}): AuditOrder => ({
  id: 4, folio: 'MTZ-AUD-000004', warehouseId: 1, warehouseName: 'Matriz Mérida', type: 'Cycle', typeLabel: 'Conteo cíclico', title: 'Cementos',
  materialGroup: 'Cementos', scheduledDate: '2026-11-25T00:00:00', auditorUserId: null, auditorUsername: null, status: 'Counting', statusLabel: 'En conteo',
  notes: null, createdByUserId: 'u1', createdAtUtc: '2026-11-24T00:00:00Z', startedAtUtc: '2026-11-25T14:00:00Z', submittedAtUtc: null, closedAtUtc: null,
  closedByUserId: null, adjustmentsApplied: false, closingNotes: null, cancellationReason: null, totalLines: 2, countedLines: 0, linesWithDifference: 0,
  linesWithFindingText: 0, isOverdue: false, blindCount: true, availableActions: ['count', 'submit', 'cancel'],
  lines: [
    { id: 11, materialId: 3, officeSupplyId: null, departmentId: null, departmentName: null, itemKey: 'CEM-50', description: 'Cemento gris', unitOfMeasure: 'SACO',
      systemQuantity: null, countedQuantity: null, difference: null, findingText: null, countedByUserId: null, countedAtUtc: null, findingId: null, findingFolio: null, adjustedQuantity: null },
    { id: 12, materialId: 4, officeSupplyId: null, departmentId: null, departmentName: null, itemKey: 'CEM-25', description: 'Cemento blanco', unitOfMeasure: 'SACO',
      systemQuantity: null, countedQuantity: null, difference: null, findingText: null, countedByUserId: null, countedAtUtc: null, findingId: null, findingFolio: null, adjustedQuantity: null },
  ],
  ...overrides,
});

describe('AuditOrdersPanel · conteo ciego con hallazgos', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AuditOrdersPanel],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function render(canPlan: boolean, canCount: boolean) {
    const fixture = TestBed.createComponent(AuditOrdersPanel);
    fixture.componentRef.setInput('canPlan', canPlan);
    fixture.componentRef.setInput('canCount', canCount);
    fixture.detectChanges();
    http.expectOne((req) => req.url === orders).flush([order()]);
    http.expectOne((req) => req.url === findings).flush({ from: '2026-08-27', to: '2026-11-25', total: 0, open: 0, rows: [], items: [] });
    fixture.detectChanges();
    return fixture;
  }

  it('hides the system quantity while counting and sends only changed lines with their finding text', () => {
    const fixture = render(true, true);
    const page = fixture.componentInstance;
    page.open(order());
    http.expectOne(`${orders}/4`).flush(order());
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('conteo ciego');
    expect(text).not.toContain('Sistema');

    page.drafts[11] = { counted: 47, text: ' 3 sacos rotos ' };
    page.saveCounts(page.selected()!);
    const request = http.expectOne(`${orders}/4/counts`);
    expect(request.request.body).toEqual({ lines: [{ lineId: 11, countedQuantity: 47, findingText: ' 3 sacos rotos ' }] });
    request.flush(order());
    http.expectOne((req) => req.url === orders && req.method === 'GET').flush([order()]);
  });

  it('shows no planning or counting actions for read-only roles', () => {
    const fixture = render(false, false);
    const page = fixture.componentInstance;
    page.open(order());
    http.expectOne(`${orders}/4`).flush(order());
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).not.toContain('Programar auditoría');
    expect(element.textContent).not.toContain('Guardar conteo');
    expect(element.querySelector('textarea')).toBeNull();
  });
});
