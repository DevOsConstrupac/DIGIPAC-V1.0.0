import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { environment } from '../../../environments/environment';
import { ImportReport, validateImportFile } from '../../core/models/imports.model';
import { ImportDialog } from './import-dialog';

const report = (overrides: Partial<ImportReport> = {}): ImportReport => ({
  kind: 'materials', fileName: 'catalogo.csv', dryRun: false, applied: true, totalRows: 2, created: 1, updated: 1,
  unchanged: 0, errorCount: 0, errors: [], recognizedColumns: ['Clave'], ...overrides,
});

describe('validateImportFile', () => {
  it('accepts .xlsx and .csv up to 10 MB', () => {
    expect(validateImportFile({ name: 'Catalogo.XLSX', size: 2048 })).toBeNull();
    expect(validateImportFile({ name: 'precios.csv', size: 10 })).toBeNull();
  });

  it('rejects other formats, empty and oversized files', () => {
    expect(validateImportFile({ name: 'catalogo.xls', size: 10 })).toContain('Formato no válido');
    expect(validateImportFile({ name: 'catalogo.pdf', size: 10 })).toContain('Formato no válido');
    expect(validateImportFile({ name: 'vacio.csv', size: 0 })).toContain('vacío');
    expect(validateImportFile({ name: 'grande.xlsx', size: 10_000_001 })).toContain('10 MB');
    expect(validateImportFile(null)).toContain('Selecciona');
  });
});

describe('ImportDialog', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function create() {
    const fixture = TestBed.createComponent(ImportDialog);
    fixture.componentRef.setInput('kind', 'materials');
    await fixture.whenStable();
    return fixture;
  }

  it('blocks an invalid file before calling the API', async () => {
    const fixture = await create();
    fixture.componentInstance.select(new File(['x'], 'catalogo.xls'));
    await fixture.whenStable();

    expect(fixture.componentInstance.canSend()).toBe(false);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Formato no válido');
    fixture.componentInstance.send(false);
    http.expectNone(() => true);
  });

  it('validates with dryRun and shows the per-row error report', async () => {
    const fixture = await create();
    fixture.componentInstance.select(new File(['Clave\nX'], 'catalogo.csv'));
    fixture.componentInstance.send(true);

    const request = http.expectOne((req) => req.url === `${environment.apiBaseUrl}/imports/materials`);
    expect(request.request.params.get('dryRun')).toBe('true');
    expect(request.request.body instanceof FormData).toBe(true);
    request.flush(report({
      dryRun: true, applied: false, errorCount: 1,
      errors: [{ row: 3, column: 'Costo', message: "'abc' no es un número válido." }],
    }));
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('1 error(es)');
    expect(text).toContain("'abc' no es un número válido.");
  });

  it('emits imported only when the import was applied', async () => {
    const fixture = await create();
    const emitted: ImportReport[] = [];
    fixture.componentInstance.imported.subscribe((value) => emitted.push(value));

    fixture.componentInstance.select(new File(['Clave\nX'], 'catalogo.xlsx'));
    fixture.componentInstance.send(false);
    http.expectOne((req) => req.params.get('dryRun') === 'false').flush(report());
    await fixture.whenStable();

    expect(emitted.length).toBe(1);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Importación aplicada');
  });
});
