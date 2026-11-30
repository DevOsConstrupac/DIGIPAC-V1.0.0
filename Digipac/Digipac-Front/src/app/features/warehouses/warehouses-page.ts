import { Auth } from '../../core/services/auth';
import { WAREHOUSE_WRITE_ROLES, canWrite } from '../../core/security/access';
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { LocateFixed, LucideAngularModule, MapPin, Pencil, Plus, Search, Warehouse, X } from 'lucide-angular';
import { errorMessage, toAppError } from '../../core/errors/app-error';
import {
  SaveWarehouseRequest,
  FOLIO_PREFIX_PATTERN,
  WAREHOUSE_LIMITS,
  WarehouseDetail,
  WarehouseType,
  warehouseTypeLabels,
} from '../../core/models/warehouses.model';
import { AddressSuggestion, PlacesAutocompleteService } from '../../core/services/places-autocomplete';
import { ToastService } from '../../core/services/toast';
import { WarehousesService } from '../../core/services/warehouses';
import { AuditTrailCard } from '../../shared/audit-trail/audit-trail';
import { Spinner } from '../../shared/spinner/spinner';

type StatusFilter = 'all' | 'active' | 'inactive';
type FormField = 'code' | 'folioPrefix' | 'name' | 'type' | 'address' | 'city' | 'state' | 'postalCode' | 'description' | 'latitude' | 'longitude';

const coordinate = (limit: number) => [Validators.min(-limit), Validators.max(limit)];

@Component({
  selector: 'app-warehouses-page',
  imports: [ReactiveFormsModule, RouterLink, LucideAngularModule, Spinner, AuditTrailCard],
  templateUrl: './warehouses-page.html',
  styleUrl: './warehouses-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:keydown.escape)': 'closeForm()' },
})
export class WarehousesPage {
  readonly canWrite = canWrite(inject(Auth).getRole(), WAREHOUSE_WRITE_ROLES);

  private readonly api = inject(WarehousesService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);

  private readonly places = inject(PlacesAutocompleteService);

  protected readonly icons = { LocateFixed, MapPin, Pencil, Plus, Search, Warehouse, X };
  protected readonly typeLabels = warehouseTypeLabels;
  protected readonly limits = WAREHOUSE_LIMITS;

  protected readonly warehouses = signal<WarehouseDetail[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);

  protected readonly search = signal('');
  protected readonly statusFilter = signal<StatusFilter>('all');
  protected readonly typeFilter = signal<WarehouseType | 'all'>('all');

  protected readonly highlightId = signal<number | null>(null);

  // ---- Modal
  protected readonly formOpen = signal(false);
  /** null = alta; con valor, edición. */
  protected readonly editing = signal<WarehouseDetail | null>(null);
  protected readonly saving = signal(false);
  protected readonly formError = signal<string | null>(null);
  protected readonly submitted = signal(false);

  private readonly firstField = viewChild<ElementRef<HTMLInputElement>>('firstField');
  private returnFocus: HTMLElement | null = null;

  protected readonly form = this.fb.group({
    code: ['', [Validators.required, Validators.minLength(WAREHOUSE_LIMITS.code.min), Validators.maxLength(WAREHOUSE_LIMITS.code.max)]],
    folioPrefix: ['', Validators.pattern(FOLIO_PREFIX_PATTERN)],
    name: ['', [Validators.required, Validators.minLength(WAREHOUSE_LIMITS.name.min), Validators.maxLength(WAREHOUSE_LIMITS.name.max)]],
    type: this.fb.control<WarehouseType>('Warehouse', Validators.required),
    address: ['', [Validators.required, Validators.minLength(WAREHOUSE_LIMITS.address.min), Validators.maxLength(WAREHOUSE_LIMITS.address.max)]],
    city: ['', Validators.maxLength(WAREHOUSE_LIMITS.city.max)],
    state: ['', Validators.maxLength(WAREHOUSE_LIMITS.state.max)],
    postalCode: ['', Validators.pattern(/^\d{5}$/)],
    description: ['', Validators.maxLength(WAREHOUSE_LIMITS.description.max)],
    latitude: this.fb.control<number | null>(null, coordinate(90)),
    longitude: this.fb.control<number | null>(null, coordinate(180)),
    isActive: true,
  });

  protected readonly descriptionLength = signal(0);

  // ---- Autocompletado de dirección (Google)
  protected readonly addressQuery = signal('');
  protected readonly suggestions = signal<AddressSuggestion[]>([]);
  protected readonly activeSuggestion = signal(-1);
  protected readonly searchingAddress = signal(false);
  protected readonly resolvingAddress = signal(false);
  protected readonly geoNotice = signal<string | null>(null);
  protected readonly geoVerified = signal(false);
  private suggestTimer: ReturnType<typeof setTimeout> | null = null;
  /** Descarta respuestas viejas si el usuario siguió escribiendo. */
  private suggestRequest = 0;

  protected readonly filtered = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    const type = this.typeFilter();

    return this.warehouses().filter((item) =>
      (status === 'all' || item.isActive === (status === 'active')) &&
      (type === 'all' || item.type === type) &&
      (!term || [item.code, item.name, item.address, item.description ?? ''].some((text) => text.toLowerCase().includes(term))),
    );
  });

  protected readonly stats = computed(() => {
    const list = this.warehouses();
    return {
      total: list.length,
      active: list.filter((item) => item.isActive).length,
      warehouses: list.filter((item) => item.type === 'Warehouse').length,
      branches: list.filter((item) => item.type === 'Branch').length,
    };
  });

  constructor() {
    this.form.controls.description.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => this.descriptionLength.set(value.length));
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.api.getAdminList().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => {
        this.warehouses.set(list);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loadError.set(errorMessage(error));
        this.loading.set(false);
      },
    });
  }

  openCreate(): void {
    this.editing.set(null);
    this.form.reset({
      code: '', folioPrefix: '', name: '', type: 'Warehouse', address: '', city: '', state: '', postalCode: '',
      description: '', latitude: null, longitude: null, isActive: true,
    });
    this.openForm();
  }

  openEdit(item: WarehouseDetail): void {
    this.editing.set(item);
    this.form.reset({
      code: item.code,
      folioPrefix: item.folioPrefix ?? '',
      name: item.name,
      type: item.type,
      address: item.address,
      city: item.city ?? '',
      state: item.state ?? '',
      postalCode: item.postalCode ?? '',
      description: item.description ?? '',
      latitude: item.latitude,
      longitude: item.longitude,
      isActive: item.isActive,
    });
    this.openForm();
  }

  /** Al salir de la clave sin prefijo capturado, propone uno libre (el usuario lo confirma o lo cambia). */
  protected suggestPrefix(): void {
    const code = this.form.controls.code.value.trim();
    const prefix = this.form.controls.folioPrefix;
    if (code.length < WAREHOUSE_LIMITS.code.min || prefix.value.trim()) return;

    this.api.suggestPrefix(code, this.editing()?.id ?? null)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (suggestion) => {
          if (!prefix.value.trim()) prefix.setValue(suggestion.folioPrefix);
        },
        error: () => { /* sin sugerencia: la API asigna una al guardar */ },
      });
  }

  /** Ejemplo del folio de venta con el prefijo capturado. */
  protected folioExample(): string {
    const prefix = this.form.controls.folioPrefix.value.trim().toUpperCase();
    return FOLIO_PREFIX_PATTERN.test(prefix) ? `${prefix}-VENTA-000123` : 'MER-VENTA-000123';
  }

  closeForm(): void {
    // Escape con la lista de sugerencias abierta solo cierra la lista.
    if (this.suggestions().length) {
      this.clearSuggestions();
      return;
    }
    if (!this.formOpen() || this.saving()) return;
    this.formOpen.set(false);
    this.returnFocus?.focus();
    this.returnFocus = null;
  }

  protected invalid(field: FormField): boolean {
    const control = this.form.controls[field];
    return control.invalid && (control.touched || this.submitted());
  }

  protected fieldMessage(field: FormField): string {
    const errors = this.form.controls[field].errors ?? {};
    if (errors['required']) return 'Este campo es obligatorio.';
    if (errors['minlength']) return `Mínimo ${errors['minlength'].requiredLength} caracteres.`;
    if (errors['maxlength']) return `Máximo ${errors['maxlength'].requiredLength} caracteres.`;
    if (errors['min'] || errors['max']) return field === 'latitude' ? 'Entre -90 y 90.' : 'Entre -180 y 180.';
    if (errors['pattern']) {
      return field === 'folioPrefix'
        ? 'De 2 a 5 letras o dígitos, empezando con letra (p. ej. MER).'
        : 'El código postal debe tener 5 dígitos.';
    }
    if (errors['server']) return errors['server'];
    return 'Valor no válido.';
  }

  save(): void {
    this.submitted.set(true);
    this.formError.set(null);

    const { latitude, longitude } = this.form.getRawValue();
    if ((latitude === null) !== (longitude === null)) {
      this.formError.set('Captura latitud y longitud juntas, o deja ambas vacías.');
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const request: SaveWarehouseRequest = {
      code: value.code.trim().toUpperCase(),
      folioPrefix: value.folioPrefix.trim().toUpperCase() || null,
      name: value.name.trim(),
      type: value.type,
      address: value.address.trim(),
      city: value.city.trim() || null,
      state: value.state.trim() || null,
      postalCode: value.postalCode.trim() || null,
      description: value.description.trim() || null,
      latitude: value.latitude,
      longitude: value.longitude,
      // El alta siempre nace activa; la baja se hace al editar.
      isActive: this.editing() ? value.isActive : true,
    };

    const current = this.editing();
    const call = current ? this.api.update(current.id, request) : this.api.create(request);

    this.saving.set(true);
    call.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (saved) => {
        this.warehouses.update((list) =>
          current ? list.map((item) => (item.id === saved.id ? saved : item)) : [saved, ...list],
        );
        this.saving.set(false);
        this.flash(saved.id);
        this.closeForm();
        this.toasts.success(current
          ? `${this.typeLabels[saved.type]} ${saved.name} actualizado.`
          : `${this.typeLabels[saved.type]} ${saved.name} registrado con la clave ${saved.code}.`);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.applyServerError(error);
      },
    });
  }

  // ---- Autocompletado
  /** Debounce de 300 ms antes de consultar a Google. */
  protected onAddressSearch(value: string): void {
    this.addressQuery.set(value);
    this.geoNotice.set(null);
    if (this.suggestTimer) clearTimeout(this.suggestTimer);

    if (value.trim().length < 3) {
      this.clearSuggestions();
      return;
    }

    this.suggestTimer = setTimeout(() => void this.fetchSuggestions(value), 300);
  }

  protected onAddressKeydown(event: KeyboardEvent): void {
    const list = this.suggestions();
    if (!list.length) return;

    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      const step = event.key === 'ArrowDown' ? 1 : -1;
      this.activeSuggestion.update((index) => (index + step + list.length) % list.length);
    } else if (event.key === 'Enter') {
      event.preventDefault();
      const chosen = list[Math.max(this.activeSuggestion(), 0)];
      void this.chooseSuggestion(chosen);
    }
  }

  protected async chooseSuggestion(suggestion: AddressSuggestion): Promise<void> {
    this.clearSuggestions();
    this.resolvingAddress.set(true);
    try {
      const place = await this.places.resolve(suggestion);
      this.form.patchValue({
        address: place.address.slice(0, WAREHOUSE_LIMITS.address.max),
        city: place.city ?? '',
        state: place.state ?? '',
        postalCode: place.postalCode ?? '',
        latitude: place.latitude,
        longitude: place.longitude,
      });
      for (const field of ['address', 'city', 'state', 'postalCode', 'latitude', 'longitude'] as const) {
        this.form.controls[field].markAsDirty();
        this.form.controls[field].markAsTouched();
      }
      this.addressQuery.set('');
      this.geoVerified.set(true);
      this.geoNotice.set(null);
    } catch (error: unknown) {
      this.geoNotice.set(error instanceof Error ? error.message : 'No se pudo obtener la ubicación.');
    } finally {
      this.resolvingAddress.set(false);
    }
  }

  private async fetchSuggestions(value: string): Promise<void> {
    const request = ++this.suggestRequest;
    this.searchingAddress.set(true);
    try {
      const list = await this.places.suggest(value);
      if (request !== this.suggestRequest) return;
      this.suggestions.set(list);
      this.activeSuggestion.set(list.length ? 0 : -1);
      if (!list.length) this.geoNotice.set('Sin coincidencias. Revisa la dirección o captúrala manualmente.');
    } catch {
      if (request !== this.suggestRequest) return;
      this.clearSuggestions();
      this.geoNotice.set('El autocompletado de Google no está disponible; captura la dirección manualmente.');
    } finally {
      if (request === this.suggestRequest) this.searchingAddress.set(false);
    }
  }

  protected clearSuggestions(): void {
    this.suggestRequest++;
    this.suggestions.set([]);
    this.activeSuggestion.set(-1);
    this.searchingAddress.set(false);
  }

  private openForm(): void {
    this.submitted.set(false);
    this.formError.set(null);
    this.addressQuery.set('');
    this.clearSuggestions();
    this.geoNotice.set(null);
    this.geoVerified.set(false);
    this.descriptionLength.set(this.form.controls.description.value.length);
    this.returnFocus = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    this.formOpen.set(true);
    // El campo se monta en el siguiente ciclo: se enfoca después del render.
    setTimeout(() => this.firstField()?.nativeElement.focus());
  }

  private flash(id: number): void {
    this.highlightId.set(id);
    setTimeout(() => {
      if (this.highlightId() === id) this.highlightId.set(null);
    }, 2400);
  }

  private applyServerError(error: unknown): void {
    const appError = toAppError(error);

    if (appError.code === 'warehouse.duplicate_code') {
      this.form.controls.code.setErrors({ server: appError.message });
      return;
    }

    if (appError.code === 'warehouse.duplicate_prefix' || appError.code === 'warehouse.invalid_prefix') {
      this.form.controls.folioPrefix.setErrors({ server: appError.message });
      return;
    }

    let mapped = false;
    for (const [key, messages] of Object.entries(appError.fieldErrors)) {
      const field = (key.charAt(0).toLowerCase() + key.slice(1)) as FormField;
      const control = this.form.controls[field];
      if (control && messages[0]) {
        control.setErrors({ server: messages[0] });
        mapped = true;
      }
    }

    if (!mapped) this.formError.set(errorMessage(error));
  }
}
