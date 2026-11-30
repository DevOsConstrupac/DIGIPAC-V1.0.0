import { CurrencyPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { toAppError } from '../../core/errors/app-error';
import { FOLIO_PREFIX_PATTERN, WarehouseSummary } from '../../core/models/warehouses.model';
import { Branch, BranchContext, BranchesService, SaveBranchRequest } from '../../core/services/branches';
import { AddressSuggestion, PlacesAutocompleteService } from '../../core/services/places-autocomplete';
import { ToastService } from '../../core/services/toast';
import { WarehousesService } from '../../core/services/warehouses';
import { coordinateProblem } from '../../shared/geo-sanity';
import { LocationPicker, PickedLocation } from '../../shared/location-picker/location-picker';
import { ImportDialog } from '../../shared/import-dialog/import-dialog';

const emptyBranch = (): SaveBranchRequest => ({
  code: '', name: '', address: '', city: null, state: null, postalCode: null, latitude: null, longitude: null,
  invoiceSerie: '', mainWarehouseId: null, createMainWarehouse: true, isActive: true, folioPrefix: '',
});

/** Aplica al formulario la ubicación elegida con el pin (ver BranchesPage.onPicked). */
export function applyPickedLocation(form: SaveBranchRequest, location: PickedLocation): SaveBranchRequest {
  const coordinates = { latitude: location.latitude, longitude: location.longitude };
  if (!location.address) return { ...form, ...coordinates };
  return { ...form, ...coordinates, address: location.address, city: location.city, state: location.state, postalCode: location.postalCode };
}

/** Validación previa en el navegador (la API vuelve a validar todo). */
export function branchProblem(request: SaveBranchRequest): string | null {
  if (request.code.trim().length < 2) return 'La clave debe tener al menos 2 caracteres.';
  if (request.name.trim().length < 3) return 'El nombre debe tener al menos 3 caracteres.';
  if (request.address.trim().length < 5) return 'Captura la dirección de la sucursal.';
  const coordinates = coordinateProblem(request.latitude, request.longitude);
  if (coordinates) {
    return coordinates === 'sin coordenadas'
      ? 'Ubica la sucursal con el buscador o en el mapa (clic o arrastra el pin): sus coordenadas son la base del ruteo.'
      : `Ubica la sucursal en el mapa: ${coordinates}.`;
  }
  if (!/^[A-Za-z0-9-]{1,25}$/.test(request.invoiceSerie.trim())) return 'La serie fiscal admite letras, dígitos y guion (máx. 25).';
  const prefix = request.folioPrefix?.trim() ?? '';
  if (prefix && !FOLIO_PREFIX_PATTERN.test(prefix)) return 'El prefijo de folios debe tener de 2 a 5 letras o dígitos y empezar con letra (p. ej. MER).';
  return null;
}

@Component({
  selector: 'app-branches-page',
  imports: [FormsModule, RouterLink, CurrencyPipe, LocationPicker, ImportDialog],
  template: `
<div class="page">
  <header class="page-header">
    <div>
      <a class="back-link" routerLink="/dashboard">Panel principal</a>
      <p class="eyebrow">Administración</p>
      <h1>Sucursales</h1>
      <p class="page-description">
        Alta y configuración de sucursales (clave, almacén principal, ubicación para ruteo, serie fiscal y estatus) y la
        sucursal de trabajo: al elegir una, Ventas, Caja, Inventario, Logística y los reportes muestran y validan solo esa sucursal.
      </p>
    </div>
    <div class="header-actions">
      <button type="button" class="btn" (click)="importing.set(true)">Carga masiva (Excel)</button>
      <button type="button" class="btn btn--primary" (click)="startCreate()">Nueva sucursal</button>
    </div>
  </header>
  @if (importing()) { <app-import-dialog kind="branches" (imported)="load()" (closed)="importing.set(false)" /> }

  <section class="card context" aria-labelledby="context-title">
    <h2 id="context-title">Sucursal de trabajo</h2>
    @if (context.current(); as current) {
      <p>Operando en <strong>{{ current.code }} · {{ current.name }}</strong>.</p>
      <button type="button" class="btn" (click)="selectContext(null)">Ver todas las sucursales</button>
    } @else {
      <p class="muted">Vista consolidada de todas las sucursales. Elige una para operar dentro de ella.</p>
    }
  </section>

  @if (form; as f) {
    <form class="card branch-form" (ngSubmit)="save()" aria-label="Sucursal">
      <div class="branch-form__head">
        <h2>{{ editingId() === null ? 'Nueva sucursal' : 'Editar sucursal' }}</h2>
        <button type="button" class="btn btn--ghost btn--sm" (click)="close()" aria-label="Cerrar formulario">Cerrar</button>
      </div>
      <div class="grid">
        <label class="field"><span>Clave</span><input name="code" [(ngModel)]="f.code" maxlength="50" required /></label>
        <label class="field field--grow"><span>Nombre</span><input name="name" [(ngModel)]="f.name" maxlength="150" required /></label>
        <label class="field"><span>Serie fiscal</span><input name="serie" [(ngModel)]="f.invoiceSerie" maxlength="25" required placeholder="Ej. NTE" /></label>
        <label class="field" title="Identifica ventas, compras, traspasos y movimientos de la sucursal (MER-VENTA-000123). Vacío: se sugiere a partir de la clave.">
          <span>Prefijo de folios</span><input name="folioPrefix" [(ngModel)]="f.folioPrefix" maxlength="5" placeholder="Ej. MER" class="upper" />
        </label>
      </div>
      <div class="address">
        <label class="field field--grow"><span>Buscar dirección (Google Maps)</span>
          <input name="addressQuery" [ngModel]="addressQuery()" (ngModelChange)="search($event)" autocomplete="off" placeholder="Calle, número, colonia, ciudad" />
        </label>
        @if (suggestions().length > 0) {
          <ul class="suggestions" role="listbox" aria-label="Direcciones sugeridas">
            @for (s of suggestions(); track s.id) {
              <li role="option"><button type="button" (click)="choose(s)"><strong>{{ s.main }}</strong> <small>{{ s.secondary }}</small></button></li>
            }
          </ul>
        }
      </div>
      <div class="grid">
        <label class="field field--grow"><span>Dirección</span><input name="address" [(ngModel)]="f.address" maxlength="500" required /></label>
        <label class="field"><span>Ciudad / municipio</span><input name="city" [(ngModel)]="f.city" maxlength="100" /></label>
        <label class="field"><span>Estado</span><input name="state" [(ngModel)]="f.state" maxlength="100" /></label>
        <label class="field"><span>CP</span><input name="cp" [(ngModel)]="f.postalCode" maxlength="5" inputmode="numeric" /></label>
        <label class="field"><span>Latitud</span><input name="lat" type="number" step="0.00000001" class="num" [(ngModel)]="f.latitude" /></label>
        <label class="field"><span>Longitud</span><input name="lng" type="number" step="0.00000001" class="num" [(ngModel)]="f.longitude" /></label>
      </div>
      <app-location-picker [latitude]="f.latitude" [longitude]="f.longitude" (picked)="onPicked($event)" />
      @if (pickedDetail(); as d) {
        <dl class="picked" aria-label="Datos detectados por Google Maps para el pin">
          <div><dt>Calle y número</dt><dd>{{ d.street ?? '—' }}</dd></div>
          <div><dt>Colonia</dt><dd>{{ d.neighborhood ?? '—' }}</dd></div>
          <div><dt>CP</dt><dd>{{ d.postalCode ?? '—' }}</dd></div>
          <div><dt>Ciudad / municipio</dt><dd>{{ d.city ?? '—' }}</dd></div>
          <div><dt>Estado</dt><dd>{{ d.state ?? '—' }}</dd></div>
          <div><dt>País</dt><dd>{{ d.country ?? '—' }}</dd></div>
          <div><dt>Coordenadas</dt><dd class="mono">{{ d.latitude }}, {{ d.longitude }}</dd></div>
        </dl>
      }
      <div class="grid">
        <label class="field field--grow"><span>Almacén principal</span>
          <select name="main" [(ngModel)]="f.mainWarehouseId">
            <option [ngValue]="null">{{ editingId() === null && f.createMainWarehouse ? 'Crear uno nuevo con la clave «' + (f.code || '…') + '-ALM»' : 'La propia sucursal' }}</option>
            @for (w of warehouses(); track w.id) { <option [ngValue]="w.id">{{ w.code }} · {{ w.name }}</option> }
          </select>
        </label>
        @if (editingId() === null && f.mainWarehouseId === null) {
          <label class="check"><input type="checkbox" name="createMain" [(ngModel)]="f.createMainWarehouse" /> Crear almacén principal</label>
        }
        <label class="check"><input type="checkbox" name="active" [(ngModel)]="f.isActive" /> Activa</label>
      </div>
      @if (error(); as message) { <div class="alert alert--danger" role="alert">{{ message }}</div> }
      <div class="actions">
        <button type="button" class="btn btn--ghost" (click)="close()">Cancelar</button>
        <button type="submit" class="btn btn--primary" [disabled]="busy()">Guardar sucursal</button>
      </div>
    </form>
  }

  <div class="table-wrap">
    <table class="data-table">
      <thead><tr>
        <th scope="col">Sucursal</th><th scope="col">Serie</th><th scope="col">Almacén principal</th><th scope="col" class="num">Usuarios</th>
        <th scope="col" class="num">Ventas de hoy</th><th scope="col">Estatus</th><th scope="col"><span class="sr-only">Acciones</span></th>
      </tr></thead>
      <tbody>
        @for (b of branches(); track b.id) {
          <tr [class.is-selected]="context.current()?.id === b.id">
            <td>{{ b.code }} · {{ b.name }}<small>{{ b.address }}</small></td>
            <td class="mono">{{ b.invoiceSerie ?? '—' }}@if (b.folioPrefix) { <small>Folios {{ b.folioPrefix }}-…</small> }</td>
            <td>{{ b.mainWarehouseName ?? 'La propia sucursal' }}</td>
            <td class="num">{{ b.assignedUsers }}</td>
            <td class="num">{{ b.salesToday | currency: 'MXN' }}</td>
            <td><span class="badge" [class.badge--success]="b.isActive" [class.badge--neutral]="!b.isActive">{{ b.isActive ? 'Activa' : 'Inactiva' }}</span>
              @if (b.openCashCuts > 0) { <small>{{ b.openCashCuts }} corte(s) abierto(s)</small> }</td>
            <td class="row-actions"><div class="cell-actions">
              @if (b.isActive && context.current()?.id !== b.id) {
                <button type="button" class="btn btn--sm" (click)="selectContext(b)">Trabajar aquí</button>
              }
              <button type="button" class="btn btn--ghost btn--sm" (click)="startEdit(b)">Editar</button>
            </div></td>
          </tr>
        } @empty { <tr><td colspan="7" class="empty">Sin sucursales registradas.</td></tr> }
      </tbody>
    </table>
  </div>
</div>`,
  styles: `
    .context, .branch-form { display: grid; gap: 12px; margin-bottom: 18px; }
    .context h2, .branch-form h2 { margin: 0; }
    .branch-form__head { display: flex; align-items: center; justify-content: space-between; gap: 12px; }
    .grid { display: flex; flex-wrap: wrap; gap: 12px; align-items: flex-end; }
    .address { position: relative; }
    .suggestions { position: absolute; z-index: 20; left: 0; right: 0; margin: 4px 0 0; padding: 4px; list-style: none;
      border: 1px solid var(--border-strong); border-radius: var(--radius-md); background: var(--surface-solid); box-shadow: var(--shadow-lg); }
    .suggestions button { width: 100%; padding: 8px; border: 0; background: none; text-align: left; font: inherit; cursor: pointer; }
    .suggestions button:hover { background: var(--surface-3); }
    .picked { display: flex; flex-wrap: wrap; gap: 6px 18px; margin: 0; font-size: var(--text-xs, 0.75rem); }
    .picked dt { color: var(--text-subtle); }
    .picked dd { margin: 0; font-weight: 600; }
    .check { display: inline-flex; align-items: center; gap: 6px; }
    .actions { display: flex; justify-content: flex-end; gap: 8px; }
    td small { display: block; color: var(--text-subtle); }
    .empty { padding: 24px; text-align: center; color: var(--text-subtle); }
  `,
})
export class BranchesPage implements OnInit {
  private readonly service = inject(BranchesService);
  private readonly warehousesService = inject(WarehousesService);
  private readonly places = inject(PlacesAutocompleteService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  readonly context = inject(BranchContext);

  readonly branches = signal<Branch[]>([]);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly editingId = signal<number | null>(null);
  readonly suggestions = signal<AddressSuggestion[]>([]);
  readonly addressQuery = signal('');
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  /** Último punto elegido con el pin y lo que Google detectó en él (calle, colonia, CP, ciudad, estado, país). */
  readonly pickedDetail = signal<PickedLocation | null>(null);
  form: SaveBranchRequest | null = null;
  private searchTimer: ReturnType<typeof setTimeout> | null = null;

  readonly importing = signal(false);

  ngOnInit(): void {
    this.load();
    this.warehousesService.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (items) => this.warehouses.set(items.filter((item) => item.type === 'Warehouse')),
      error: () => this.warehouses.set([]),
    });
  }

  load(): void {
    this.run(this.service.list(), (items) => this.branches.set(items));
  }

  startCreate(): void {
    this.pickedDetail.set(null);
    this.editingId.set(null);
    this.error.set(null);
    this.form = emptyBranch();
  }

  startEdit(branch: Branch): void {
    this.pickedDetail.set(null);
    this.editingId.set(branch.id);
    this.error.set(null);
    this.form = {
      code: branch.code, name: branch.name, address: branch.address, city: branch.city, state: branch.state, postalCode: branch.postalCode,
      latitude: branch.latitude, longitude: branch.longitude, invoiceSerie: branch.invoiceSerie ?? '', mainWarehouseId: branch.mainWarehouseId,
      createMainWarehouse: false, isActive: branch.isActive, folioPrefix: branch.folioPrefix ?? '',
    };
  }

  close(): void {
    this.form = null;
    this.pickedDetail.set(null);
    this.suggestions.set([]);
    this.addressQuery.set('');
  }

  search(value: string): void {
    this.addressQuery.set(value);
    if (this.searchTimer) clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => {
      this.places.suggest(value).then((items) => this.suggestions.set(items)).catch(() => this.suggestions.set([]));
    }, 300);
  }

  async choose(suggestion: AddressSuggestion): Promise<void> {
    if (!this.form) return;
    try {
      const place = await this.places.resolve(suggestion);
      Object.assign(this.form, { address: place.address.slice(0, 500), city: place.city, state: place.state, postalCode: place.postalCode,
        latitude: place.latitude, longitude: place.longitude });
      this.pickedDetail.set(null);
      this.suggestions.set([]);
      this.addressQuery.set('');
    } catch (error) {
      this.toasts.error(toAppError(error).message);
    }
  }

  /**
   * Pin del mapa: siempre actualiza coordenadas. Si Google devolvió la dirección del punto, reemplaza toda la dirección
   * (dirección completa, ciudad, estado y CP) para no mezclar datos del punto anterior; si no, conserva lo capturado.
   */
  onPicked(location: PickedLocation): void {
    if (!this.form) return;
    this.form = applyPickedLocation(this.form, location);
    this.pickedDetail.set(location);
    this.error.set(null);
  }

  save(): void {
    const form = this.form;
    if (!form) return;
    const problem = branchProblem(form);
    if (problem) {
      this.error.set(problem);
      return;
    }

    this.error.set(null);
    const folioPrefix = form.folioPrefix?.trim().toUpperCase() || null;
    this.run(this.service.save({ ...form, code: form.code.trim(), invoiceSerie: form.invoiceSerie.trim(), folioPrefix }, this.editingId()), (saved) => {
      this.toasts.success(`Sucursal ${saved.code} guardada.`);
      this.close();
      this.load();
    });
  }

  selectContext(branch: Branch | null): void {
    this.context.select(branch ? { id: branch.id, code: branch.code, name: branch.name, operatingWarehouseId: branch.mainWarehouseId ?? branch.id, isActive: branch.isActive } : null);
    this.toasts.info(branch ? `Ahora trabajas en ${branch.name}.` : 'Vista consolidada de todas las sucursales.');
  }

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => { this.busy.set(false); next(value); },
      error: (error: unknown) => { this.busy.set(false); const message = toAppError(error).message; this.error.set(message); this.toasts.error(message); },
    });
  }
}
