import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../../../environments/environment';
import { Material } from '../../../../core/models/inventory.model';
import { ACCORDION_CLOSE_MS, InventoryPage } from './inventory-page';

const api = environment.apiBaseUrl;
const emptyDashboard = { materials: [], totalMaterials: 0, belowMinimum: 0, nearMinimum: 0, aboveMaximum: 0, totalInventoryValue: 0 };

const material = (id: number): Material => ({
  id, sourceKey: `MAT-${String(id).padStart(4, '0')}`, partNumber: '', barcode: null, group: 'G', brand: null,
  description: `Material ${id}`, unitOfMeasure: 'PZA', currency: 'MXN', unitCost: 10, suggestedPrice: 20, taxRate: 16,
  satCode: null, weightKg: 1, isActive: true, isService: false, isFinishedProduct: false, isPurchasable: true, isSellable: true,
  isInventoryTracked: true, minimumStock: 0, reorderPoint: 0, maximumStock: 0, isObsolete: false, obsoletedAtUtc: null, obsoleteReason: null,
});

describe('InventoryPage · catálogo paginado con ficha en acordeón', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [InventoryPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function flushLoad(materials: Material[]): void {
    http.expectOne((req) => req.url === `${api}/materials`).flush(materials);
    http.expectOne((req) => req.url === `${api}/inventory/stocks`).flush([]);
    http.expectOne((req) => req.url === `${api}/inventory/dashboard`).flush(emptyDashboard);
  }

  async function create(count: number) {
    const fixture = TestBed.createComponent(InventoryPage);
    await fixture.whenStable();
    flushLoad(Array.from({ length: count }, (_, index) => material(index + 1)));
    fixture.componentInstance.activeTab = 'catalog';
    fixture.changeDetectorRef.markForCheck();
    await fixture.whenStable();
    return fixture;
  }

  const rows = (host: HTMLElement) => host.querySelectorAll('tbody tr.selectable-row');

  it('renders only 50 rows of a large catalog and pages through it', async () => {
    const fixture = await create(1200);
    const host = fixture.nativeElement as HTMLElement;
    expect(rows(host).length).toBe(50);
    expect(host.textContent).toContain('1–50 de 1,200');

    fixture.componentInstance.catalogPage.set(24);
    await fixture.whenStable();
    expect(rows(host)[0].textContent).toContain('MAT-1151');
  });

  it('expands the detail in place, right below the clicked row, and collapses it', async () => {
    const fixture = await create(80);
    const host = fixture.nativeElement as HTMLElement;
    const third = rows(host)[2] as HTMLTableRowElement;

    third.click();
    await fixture.whenStable();

    const detailRow = third.nextElementSibling as HTMLElement;
    expect(detailRow.classList).toContain('detail-row');
    expect(detailRow.querySelector('.accordion')?.textContent).toContain('Material 3');
    expect(third.getAttribute('aria-expanded')).toBe('true');
    expect(host.querySelectorAll('.material-detail').length).toBe(1); // ya no hay ficha arriba de la tabla

    third.click(); // cerrar: anima y luego retira la ficha
    await fixture.whenStable();
    expect(host.querySelector('.accordion--closing')).not.toBeNull();
    await new Promise((resolve) => setTimeout(resolve, ACCORDION_CLOSE_MS + 20));
    await fixture.whenStable();
    expect(host.querySelector('.detail-row')).toBeNull();
    expect(third.getAttribute('aria-expanded')).toBe('false');
  });

  it('opens the detail from the keyboard and switches rows without stacking fichas', async () => {
    const fixture = await create(10);
    const host = fixture.nativeElement as HTMLElement;
    const [first, second] = Array.from(rows(host)) as HTMLElement[];

    first.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
    await fixture.whenStable();
    expect(first.nextElementSibling?.classList).toContain('detail-row');

    second.click();
    await fixture.whenStable();
    expect(host.querySelectorAll('.detail-row').length).toBe(1);
    expect(second.nextElementSibling?.classList).toContain('detail-row');
  });

  it('returns to the first page when the filters change', async () => {
    const fixture = await create(200);
    fixture.componentInstance.catalogPage.set(3);
    fixture.componentInstance.applyFilters();
    expect(fixture.componentInstance.catalogPage()).toBe(1);
    flushLoad([]);
  });
});
