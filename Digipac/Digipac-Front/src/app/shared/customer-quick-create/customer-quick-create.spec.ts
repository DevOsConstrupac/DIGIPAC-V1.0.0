import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { environment } from '../../../environments/environment';
import { CreateCustomerRequest } from '../../core/services/commercial';
import { CustomerQuickCreate, quickCreateProblem } from './customer-quick-create';

const api = environment.apiBaseUrl;
const base: CreateCustomerRequest = {
  legalName: 'Juan López', customerCode: null, taxId: null, fiscalRegime: null, fiscalPostalCode: null, cfdiUse: null,
  contactName: null, phone: null, email: null, defaultDeliveryAddress: null, defaultSector: null,
};

describe('quickCreateProblem', () => {
  it('only requires the name, and the fiscal profile only when there is an RFC', () => {
    expect(quickCreateProblem(base)).toBeNull();
    expect(quickCreateProblem({ ...base, legalName: 'JL' })).toContain('nombre');
    expect(quickCreateProblem({ ...base, phone: '+52 999 123 4567' })).toBeNull();
    expect(quickCreateProblem({ ...base, phone: '12345' })).toContain('10 dígitos');
    expect(quickCreateProblem({ ...base, taxId: 'XYZ' })).toContain('RFC');
    expect(quickCreateProblem({ ...base, taxId: 'GCE150319AB9' })).toContain('régimen');
    expect(quickCreateProblem({ ...base, taxId: 'GCE150319AB9', fiscalRegime: '601' })).toContain('código postal');
    expect(quickCreateProblem({ ...base, taxId: 'GCE150319AB9', fiscalRegime: '601', fiscalPostalCode: '97000' })).toBeNull();
  });
});

describe('CustomerQuickCreate', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CustomerQuickCreate],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function create() {
    const fixture = TestBed.createComponent(CustomerQuickCreate);
    await fixture.whenStable();
    http.expectOne(`${api}/accounting/catalogs`).flush({
      fiscalRegimes: [{ code: '601', label: 'General de Ley Personas Morales' }],
      cfdiUses: [{ code: 'G03', label: 'Gastos en general' }, { code: 'CP01', label: 'Pagos' }],
    });
    return fixture;
  }

  it('sends only the fiscal data when the customer needs an invoice and emits the created customer', async () => {
    const fixture = await create();
    const dialog = fixture.componentInstance;
    expect(dialog.uses().map((item) => item.code)).toEqual(['G03']);
    const created: unknown[] = [];
    dialog.created.subscribe((customer) => created.push(customer));

    dialog.form.legalName = ' Grupo Constructor Ejemplo ';
    dialog.phone = '999 123 4567';
    dialog.taxId = 'gce150319ab9'; // Ignorado mientras no se marque «Requiere factura».
    dialog.save();
    const plain = http.expectOne(`${api}/customer-directory`);
    expect(plain.request.body).toMatchObject({ legalName: 'Grupo Constructor Ejemplo', phone: '999 123 4567', taxId: null, fiscalRegime: null });
    plain.flush({ id: 9, legalName: 'Grupo Constructor Ejemplo', customerCode: 'CLI-N000009' });
    expect(created).toHaveLength(1);

    dialog.invoice = true;
    dialog.regime = '601';
    dialog.postalCode = '97000';
    dialog.save();
    const fiscal = http.expectOne(`${api}/customer-directory`);
    expect(fiscal.request.body).toMatchObject({ taxId: 'GCE150319AB9', fiscalRegime: '601', fiscalPostalCode: '97000', cfdiUse: 'G03' });
    fiscal.flush({ message: 'Ya existe un cliente activo con el RFC GCE150319AB9 (clave CLI-GCE150319AB9).' }, { status: 409, statusText: 'Conflict' });
    expect(dialog.error()).toBeTruthy();
    expect(dialog.saving()).toBe(false);
  });

  it('does not call the API while the form is incomplete', async () => {
    const fixture = await create();
    const dialog = fixture.componentInstance;
    dialog.form.legalName = 'Cliente X';
    dialog.invoice = true;
    dialog.save();
    expect(dialog.error()).toContain('RFC');
    http.expectNone(`${api}/customer-directory`);
  });
});
