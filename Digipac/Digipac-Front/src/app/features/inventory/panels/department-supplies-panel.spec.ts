import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../../environments/environment';
import { Department, DepartmentSupply, DepartmentSupplyRow } from '../../../core/services/departments';
import { DepartmentSuppliesPanel } from './department-supplies-panel';

const api = `${environment.apiBaseUrl}/departments`;

const department: Department = {
  id: 3, code: 'REC', name: 'Recepción', warehouseId: 7, warehouseName: 'Construpac Oficinas', managerUserId: 'u-9', managerUsername: 'Recepcion',
  isActive: true, trackedSupplies: 2, missingSupplies: 1, lowSupplies: 1, openRequests: 0,
};

const row = (overrides: Partial<DepartmentSupplyRow> = {}): DepartmentSupplyRow => ({
  officeSupplyId: 1, code: 'PAP-500', name: 'Hojas carta', category: 'Papelería', unitOfMeasure: 'PAQ', quantity: 1, minimumQuantity: 2,
  reorderPoint: 4, targetQuantity: 6, location: null, status: 'Missing', statusLabel: 'Hace falta', suggestedQuantity: 5, generalAvailable: 10,
  pendingInRequests: 0, ...overrides,
});

const supply = (rows: DepartmentSupplyRow[]): DepartmentSupply => ({ department, rows });

describe('DepartmentSuppliesPanel · insumos por departamento', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DepartmentSuppliesPanel],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function render(rows: DepartmentSupplyRow[], options: { admin?: boolean; fulfill?: boolean; username?: string | null } = {}) {
    const fixture = TestBed.createComponent(DepartmentSuppliesPanel);
    fixture.componentRef.setInput('canAdmin', options.admin ?? false);
    fixture.componentRef.setInput('canFulfill', options.fulfill ?? false);
    fixture.componentRef.setInput('currentUsername', options.username ?? null);
    fixture.detectChanges();
    http.expectOne((req) => req.url === api && req.method === 'GET').flush([department]);
    http.expectOne((req) => req.url === `${environment.apiBaseUrl}/office-supplies`).flush([]);
    http.expectOne(`${api}/3/supplies`).flush(supply(rows));
    http.expectOne((req) => req.url === `${api}/requests`).flush([]);
    fixture.detectChanges();
    return fixture;
  }

  it('opens the only department with its status per supply', () => {
    const fixture = render([row(), row({ officeSupplyId: 2, code: 'MA-15', name: 'Marcadores', quantity: 3, status: 'Low', statusLabel: 'Por agotarse', suggestedQuantity: 3 })]);
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Hace falta');
    expect(text).toContain('Por agotarse');
    expect(text).toContain('Pedir resurtido sugerido (2)');
  });

  it('registers consumption of the department', () => {
    const fixture = render([row({ quantity: 5, status: 'Ok', statusLabel: 'Suficiente', suggestedQuantity: 0 })], { username: 'recepcion' });
    const page = fixture.componentInstance;
    expect(page.isManager()).toBe(true);

    page.consumption[1] = 2;
    page.consume(page.stock()!.rows[0]);
    const request = http.expectOne(`${api}/3/supplies/consume`);
    expect(request.request.body).toEqual({ officeSupplyId: 1, quantity: 2, notes: null });
    request.flush(supply([row({ quantity: 3, status: 'Low', statusLabel: 'Por agotarse' })]));
    expect(page.stock()!.rows[0].quantity).toBe(3);
  });

  it('requests only what is not already pending', () => {
    const fixture = render([row({ suggestedQuantity: 5, pendingInRequests: 2 }), row({ officeSupplyId: 2, suggestedQuantity: 3, pendingInRequests: 3 })]);
    const page = fixture.componentInstance;

    expect(page.suggestedLines(page.stock()!.rows)).toEqual([{ officeSupplyId: 1, quantity: 3 }]);
    page.requestSuggested(page.stock()!.rows);
    const request = http.expectOne((req) => req.url === `${api}/requests` && req.method === 'POST');
    expect(request.request.body).toEqual({ departmentId: 3, lines: [{ officeSupplyId: 1, quantity: 3 }], notes: null });
    request.flush({ id: 8, folio: 'OFC-RSI-000008', lines: [], availableActions: [] });
    http.expectOne(`${api}/3/supplies`).flush(supply([]));
    http.expectOne((req) => req.url === `${api}/requests` && req.method === 'GET').flush([]);
  });

  it('hides department administration for roles that cannot manage it', () => {
    const fixture = render([row()]);
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).not.toContain('Nuevo departamento');
    expect(text).not.toContain('Revisar faltantes ahora');
    expect(fixture.componentInstance.isManager()).toBe(false);
  });
});
