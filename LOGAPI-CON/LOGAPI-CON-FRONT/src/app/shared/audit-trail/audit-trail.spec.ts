import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { AuditTrail } from '../../core/models/audit-trail.model';
import { AuditTrailCard, fieldLabel } from './audit-trail';

const endpoint = `${environment.apiBaseUrl}/audit/trail`;

describe('AuditTrailCard', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AuditTrailCard],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function render(key: number) {
    const fixture = TestBed.createComponent(AuditTrailCard);
    fixture.componentRef.setInput('entityType', 'Warehouse');
    fixture.componentRef.setInput('entityKey', key);
    fixture.detectChanges();
    return fixture;
  }

  it('shows who created and who last changed the record, with role and changed fields', () => {
    const fixture = render(7);
    const request = http.expectOne((req) => req.url === endpoint);
    expect(request.request.params.get('entityType')).toBe('Warehouse');
    expect(request.request.params.get('entityKey')).toBe('7');

    const trail: AuditTrail = {
      entityType: 'Warehouse', entityKey: '7', totalChanges: 2,
      created: { atUtc: '2026-11-01T15:00:00', username: 'ana.lopez', role: 'Inventory' },
      lastChange: { atUtc: '2026-11-09T18:30:00', username: 'carlos', role: 'Logistics' },
      recent: [
        { atUtc: '2026-11-09T18:30:00', username: 'carlos', role: 'Logistics', action: 'Update', fields: ['Name', 'Address'] },
        { atUtc: '2026-11-01T15:00:00', username: 'ana.lopez', role: 'Inventory', action: 'Create', fields: ['Code'] },
      ],
    };
    request.flush(trail);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('ana.lopez');
    expect(text).toContain('Inventario');
    expect(text).toContain('carlos');
    expect(text).toContain('Logística');
    expect(text).toContain('Modificó');
    expect(text).toContain('Nombre, Dirección');
    expect((fixture.nativeElement as HTMLElement).querySelector('.actor__avatar')?.textContent?.trim()).toBe('AL');
  });

  it('explains records that predate the audit log', () => {
    const fixture = render(3);
    http.expectOne((req) => req.url === endpoint).flush({
      entityType: 'Warehouse', entityKey: '3', totalChanges: 0, created: null, lastChange: null, recent: [],
    } satisfies AuditTrail);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('anterior a la auditoría');
  });

  it('reports a forbidden role without breaking the host screen', () => {
    const fixture = render(3);
    http.expectOne((req) => req.url === endpoint).flush({}, { status: 403, statusText: 'Forbidden' });
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Tu rol no tiene acceso');
  });

  it('labels known fields in Spanish and splits unknown CamelCase names', () => {
    expect(fieldLabel('IsActive')).toBe('Estatus');
    expect(fieldLabel('ReturnWarehouseId')).toBe('Return Warehouse');
  });
});
