import { Component, DestroyRef, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { toAppError } from '../../core/errors/app-error';
import { IMPORT_ACCEPTED_EXTENSIONS, IMPORT_TEMPLATE_NAMES, ImportKind, ImportReport, validateImportFile } from '../../core/models/imports.model';
import { ImportsService } from '../../core/services/imports';

const HINTS: Record<ImportKind, { title: string; columns: string; rules: string }> = {
  materials: {
    title: 'Carga masiva del catálogo de materiales',
    columns: 'Clave (obligatoria), Descripcion, Grupo, Unidad, NumeroParte, Marca, CodigoBarras, Moneda, Costo, PrecioSugerido, IVA, ClaveSAT, PesoKg, Minimo, PuntoReposicion, Maximo, Comprable, Vendible, Servicio.',
    rules: 'Las claves nuevas se dan de alta (requieren Descripcion, Grupo y Unidad); las existentes se actualizan solo en las columnas con valor.',
  },
  'price-lists': {
    title: 'Carga masiva de listas de precios',
    columns: 'ListaClave, ClaveMaterial y Precio (obligatorias); ListaNombre, Moneda y CantidadMinima (escala por volumen, 1 por defecto).',
    rules: 'Cada fila es una escala: mismo material con distinta CantidadMinima. Las listas nuevas requieren ListaNombre; las partidas no incluidas se conservan.',
  },
  customers: {
    title: 'Registrar clientes existentes',
    columns: 'RazonSocial (obligatoria); Clave, RFC, RegimenFiscal, CPFiscal, UsoCFDI, Contacto, Telefono, Correo, DireccionEntrega, Sector, Frecuente, IngresoMensual, LimiteCredito, DiasCredito.',
    rules: 'Cada cliente se busca por Clave, RFC y nombre: reimportar no duplica y las columnas vacías no borran datos. Con RFC se exigen RegimenFiscal y CPFiscal. Las líneas de crédito quedan pendientes de autorización de Dirección.',
  },
  branches: {
    title: 'Carga masiva de sucursales y almacenes',
    columns: 'Clave y Nombre (obligatorias); Tipo, Prefijo, Direccion, Ciudad, Estado, CP, Latitud, Longitud, SerieFiscal, AlmacenPrincipal, Activo.',
    rules: 'Cada fila se busca por Clave: las nuevas se dan de alta (dirección; coordenadas si es sucursal) y las existentes se actualizan solo en las columnas con valor. Prefijo y serie deben ser únicos; el almacén principal puede venir en el mismo archivo.',
  },
  stock: {
    title: 'Cargar inventario de otras sucursales (conteo)',
    columns: 'Almacen (prefijo o clave), Clave y Cantidad (obligatorias); Tipo (Material/Insumo), Departamento (insumos), CostoUnitario, Notas.',
    rules: 'La Cantidad es el saldo contado: solo se ajusta la diferencia contra el sistema, en el kárdex (folio CARGA-INV-…) o en la existencia de insumos. No se permite quedar debajo de lo apartado ni cargar sucursales ajenas.',
  },
};

@Component({
  selector: 'app-import-dialog',
  template: `
    <div class="import-backdrop" (click)="close()"></div>
    <section class="import-dialog" role="dialog" aria-modal="true" aria-labelledby="import-title" (keydown.escape)="close()">
      <header class="import-dialog__header">
        <h2 id="import-title">{{ hint().title }}</h2>
        <button type="button" class="btn btn--ghost btn--sm" (click)="close()" aria-label="Cerrar">✕</button>
      </header>

      <p class="import-dialog__hint"><strong>Columnas:</strong> {{ hint().columns }}</p>
      <p class="import-dialog__hint">{{ hint().rules }} Si alguna fila tiene errores no se guarda nada.</p>

      <label class="import-drop" [class.import-drop--over]="dragOver()"
        (dragover)="$event.preventDefault(); dragOver.set(true)" (dragleave)="dragOver.set(false)" (drop)="onDrop($event)">
        <input type="file" [accept]="accept" (change)="onPick($event)" [disabled]="busy() !== null" />
        @if (file(); as selected) {
          <strong>{{ selected.name }}</strong>
          <span>{{ (selected.size / 1024).toFixed(1) }} KB · haz clic para cambiarlo</span>
        } @else {
          <strong>Arrastra aquí tu archivo o haz clic para elegirlo</strong>
          <span>Formatos: .xlsx o .csv · máximo 10 MB · hasta 5,000 filas</span>
        }
      </label>

      @if (fileError(); as message) {
        <div class="alert alert--danger" role="alert">{{ message }}</div>
      }
      @if (requestError(); as message) {
        <div class="alert alert--danger" role="alert">{{ message }}</div>
      }

      @if (report(); as r) {
        <div class="alert" [class.alert--success]="r.errorCount === 0" [class.alert--danger]="r.errorCount > 0" role="status">
          @if (r.errorCount > 0) {
            <strong>{{ r.errorCount }} error(es) en {{ r.totalRows }} filas.</strong> No se guardó ningún cambio; corrige el archivo y vuelve a intentarlo.
          } @else if (r.applied) {
            <strong>Importación aplicada.</strong> {{ r.created }} nuevos · {{ r.updated }} actualizados · {{ r.unchanged }} sin cambios.
          } @else {
            <strong>Archivo válido.</strong> Se aplicarían {{ r.created }} altas y {{ r.updated }} actualizaciones ({{ r.unchanged }} sin cambios).
          }
        </div>

        @if (r.errors.length > 0) {
          <div class="table-wrap import-errors">
            <table class="data-table">
              <thead><tr><th scope="col">Fila</th><th scope="col">Columna</th><th scope="col">Detalle</th></tr></thead>
              <tbody>
                @for (error of r.errors; track $index) {
                  <tr><td>{{ error.row }}</td><td>{{ error.column ?? '—' }}</td><td>{{ error.message }}</td></tr>
                }
              </tbody>
            </table>
          </div>
          @if (r.errorCount > r.errors.length) {
            <p class="import-dialog__hint">Se muestran los primeros {{ r.errors.length }} de {{ r.errorCount }} errores.</p>
          }
        }
      }

      <footer class="import-dialog__actions">
        <button type="button" class="btn btn--ghost" (click)="downloadTemplate()" [disabled]="busy() !== null">Descargar plantilla</button>
        <span class="import-dialog__spacer"></span>
        <button type="button" class="btn" (click)="send(true)" [disabled]="!canSend()">{{ busy() === 'validate' ? 'Validando…' : 'Validar' }}</button>
        <button type="button" class="btn btn--primary" (click)="send(false)" [disabled]="!canSend()">{{ busy() === 'import' ? 'Importando…' : 'Importar' }}</button>
      </footer>
    </section>
  `,
  styles: `
    .import-backdrop { position: fixed; inset: 0; z-index: var(--z-overlay); background: var(--overlay); }
    .import-dialog {
      position: fixed; top: 50%; left: 50%; z-index: var(--z-modal); transform: translate(-50%, -50%);
      display: grid; gap: 12px; width: min(720px, calc(100vw - 32px)); max-height: calc(100vh - 48px);
      overflow: auto; padding: 24px; border: 1px solid var(--glass-border); border-radius: var(--radius-lg);
      color: var(--text); background: var(--surface-overlay); box-shadow: var(--elevation-3);
    }
    .import-dialog__header { display: flex; align-items: center; justify-content: space-between; gap: 12px; }
    .import-dialog__header h2 { margin: 0; font-size: 1.1rem; }
    .import-dialog__hint { margin: 0; font-size: 0.85rem; color: var(--text-subtle); }
    .import-drop {
      position: relative; display: grid; gap: 4px; place-items: center; padding: 24px 16px; text-align: center;
      border: 2px dashed var(--border-strong); border-radius: var(--radius-md); background: var(--surface-2); cursor: pointer;
    }
    .import-drop span { font-size: 0.8rem; color: var(--text-subtle); }
    .import-drop input { position: absolute; inset: 0; opacity: 0; cursor: pointer; }
    .import-drop--over, .import-drop:focus-within { border-color: var(--focus); background: var(--accent-bg); }
    .import-errors { max-height: 260px; overflow: auto; }
    .import-dialog__actions { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; }
    .import-dialog__spacer { flex: 1; }
  `,
})
export class ImportDialog {
  private readonly imports = inject(ImportsService);
  private readonly destroyRef = inject(DestroyRef);

  readonly kind = input.required<ImportKind>();
  readonly imported = output<ImportReport>();
  readonly closed = output<void>();

  readonly accept = IMPORT_ACCEPTED_EXTENSIONS.join(',');
  readonly file = signal<File | null>(null);
  readonly fileError = signal<string | null>(null);
  readonly requestError = signal<string | null>(null);
  readonly report = signal<ImportReport | null>(null);
  readonly busy = signal<'validate' | 'import' | null>(null);
  readonly dragOver = signal(false);

  readonly hint = computed(() => HINTS[this.kind()]);
  readonly canSend = computed(() => this.file() !== null && this.fileError() === null && this.busy() === null);

  onPick(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.select(input.files?.[0] ?? null);
    input.value = '';
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    this.dragOver.set(false);
    this.select(event.dataTransfer?.files?.[0] ?? null);
  }

  select(file: File | null): void {
    this.file.set(file);
    this.report.set(null);
    this.requestError.set(null);
    this.fileError.set(file ? validateImportFile(file) : null);
  }

  send(dryRun: boolean): void {
    const file = this.file();
    if (!file || !this.canSend()) return;

    this.busy.set(dryRun ? 'validate' : 'import');
    this.requestError.set(null);
    this.imports.upload(this.kind(), file, dryRun).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (report) => {
        this.busy.set(null);
        this.report.set(report);
        if (report.applied) this.imported.emit(report);
      },
      error: (error: unknown) => {
        this.busy.set(null);
        this.requestError.set(toAppError(error).message);
      },
    });
  }

  downloadTemplate(): void {
    this.imports.template(this.kind()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = IMPORT_TEMPLATE_NAMES[this.kind()];
        link.click();
        URL.revokeObjectURL(url);
      },
      error: (error: unknown) => this.requestError.set(toAppError(error).message),
    });
  }

  close(): void {
    if (this.busy() === null) this.closed.emit();
  }
}
