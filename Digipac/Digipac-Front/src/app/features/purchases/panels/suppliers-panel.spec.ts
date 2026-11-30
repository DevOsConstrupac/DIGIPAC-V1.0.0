import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../../environments/environment';
import { SupplierDetail } from '../../../core/models/suppliers.model';
import { Auth } from '../../../core/services/auth';
import { SuppliersPanel, isValidClabe } from './suppliers-panel';

const api = environment.apiBaseUrl;

const DETAIL: SupplierDetail = {
  id: 4, supplierCode: 'PRV-004', legalName: 'Cementos del Golfo', tradeName: null, taxId: 'CGO010101AB1', isForeign: false,
  country: 'MX', fiscalRegime: '601', postalCode: '97000', address: null, contactName: 'Ana', phone: '', email: '',
  defaultCurrency: 'MXN', creditDays: 30, creditLimit: 250000, bankName: 'Banamex', maskedBankAccount: '**************9719',
  category: null, notes: null, isActive: true, deactivationReason: null, createdAtUtc: '2026-11-25T10:00:00', updatedAtUtc: null,
  updatedByUserId: null,
};

describe('SuppliersPanel', () => {
  let http: HttpTestingController;

  async function create(role = 'Purchasing') {
    await TestBed.configureTestingModule({
      imports: [SuppliersPanel],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideToastr(), { provide: Auth, useValue: { getRole: () => role } }],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(SuppliersPanel);
    await fixture.whenStable();
    http.expectOne((req) => req.url === `${api}/suppliers`).flush([
      { id: 4, supplierCode: 'PRV-004', legalName: 'Cementos del Golfo', taxId: 'CGO010101AB1', contactName: '', phone: '', email: '', isActive: true },
    ]);
    return fixture;
  }

  afterEach(() => http?.verify());

  it('validates the CLABE check digit like the API', () => {
    expect(isValidClabe('032180000118359719')).toBe(true);
    expect(isValidClabe('032180000118359718')).toBe(false);
    expect(isValidClabe('12345')).toBe(false);
  });

  it('blocks an invalid RFC or CLABE and sends a normalized request when valid', async () => {
    const fixture = await create();
    const panel = fixture.componentInstance;
    expect(panel.canEdit).toBe(true);

    panel.startCreate();
    panel.patch({ supplierCode: 'PRV-010', legalName: 'Aceros del Sur', taxId: 'MALO' });
    panel.save();
    http.expectNone(`${api}/suppliers`);

    panel.patch({ taxId: 'ASU010101AB1', bankAccount: '032180000118359718' });
    panel.save();
    http.expectNone(`${api}/suppliers`);

    panel.patch({ bankAccount: '0321 8000 0118 3597 19', creditDays: 15, email: ' compras@aceros.mx ' });
    panel.save();
    const request = http.expectOne((req) => req.method === 'POST' && req.url === `${api}/suppliers`);
    expect(request.request.body).toEqual(expect.objectContaining({
      supplierCode: 'PRV-010', taxId: 'ASU010101AB1', country: 'MX', bankAccount: '032180000118359719', creditDays: 15,
      email: 'compras@aceros.mx', defaultCurrency: 'MXN', isForeign: false,
    }));
    request.flush({ ...DETAIL, id: 10, supplierCode: 'PRV-010', legalName: 'Aceros del Sur' });
    http.expectOne((req) => req.url === `${api}/suppliers`).flush([]);
    expect(panel.selectedId()).toBe(10);
  });

  it('opens the masked detail and requires a reason to deactivate', async () => {
    const fixture = await create();
    const panel = fixture.componentInstance;

    panel.open(panel.suppliers()[0]);
    http.expectOne(`${api}/suppliers/4`).flush(DETAIL);
    await fixture.whenStable();
    expect(panel.form().bankAccount).toBe(''); // nunca se precarga la cuenta completa
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('**************9719');

    panel.deactivateReason.set('no');
    panel.confirmDeactivate();
    http.expectNone(`${api}/suppliers/4/deactivate`);

    panel.deactivateReason.set('Ya no surte la zona');
    panel.confirmDeactivate();
    const deactivate = http.expectOne(`${api}/suppliers/4/deactivate`);
    expect(deactivate.request.body).toEqual({ reason: 'Ya no surte la zona' });
    deactivate.flush({ ...DETAIL, isActive: false, deactivationReason: 'Ya no surte la zona' });
    http.expectOne((req) => req.url === `${api}/suppliers`).flush([]);
    expect(panel.detail()?.isActive).toBe(false);
  });

  it('is read-only for roles that cannot edit', async () => {
    const fixture = await create('Direction');
    const panel = fixture.componentInstance;
    expect(panel.canEdit).toBe(false);
    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('Nuevo proveedor');
  });
});
