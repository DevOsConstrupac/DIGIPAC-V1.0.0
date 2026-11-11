import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { LucideAngularModule, MapPin, Pencil, Plus, Search, Warehouse, X } from 'lucide-angular';
import { errorMessage, toAppError } from '../../core/errors/app-error';
import {
  SaveWarehouseRequest,
  WAREHOUSE_LIMITS,
  WarehouseDetail,
  WarehouseType,
  warehouseTypeLabels,
} from '../../core/models/warehouses.model';
import { ToastService } from '../../core/services/toast';
import { WarehousesService } from '../../core/services/warehouses';
import { AuditTrailCard } from '../../shared/audit-trail/audit-trail';
import { Spinner } from '../../shared/spinner/spinner';

type StatusFilter = 'all' | 'active' | 'inactive';
type FormField = 'code' | 'name' | 'type' | 'address' | 'description' | 'latitude' | 'longitude';

/** Coordenada opcional: vacío = sin coordenada; si se captura debe estar en rango. */
const coordinate = (limit: number) => [Validators.min(-limit), Validators.max(limit)];

/**
 * Catálogo de almacenes y sucursales: listado administrativo, alta y edición en un modal.
 * La API (`WarehousesController`) es quien valida y protege; aquí se replican sus reglas para dar
 * retroalimentación inmediata, y la ficha que devuelve el servidor actualiza la tabla sin recargar.
 */
@Component({
  selector: 'app-warehouses-page',
  imports: [ReactiveFormsModule, RouterLink, LucideAngularModule, Spinner, AuditTrailCard],
  templateUrl: './warehouses-page.html',
  styleUrl: './warehouses-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:keydown.escape)': 'closeForm()' },
})
export class WarehousesPage {
  private readonly api = inject(WarehousesService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly icons = { MapPin, Pencil, Plus, Search, Warehouse, X };
  protected readonly typeLabels = warehouseTypeLabels;
  protected readonly limits = WAREHOUSE_LIMITS;

  protected readonly warehouses = signal<WarehouseDetail[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);

  protected readonly search = signal('');
  protected readonly statusFilter = signal<StatusFilter>('all');
  protected readonly typeFilter = signal<WarehouseType | 'all'>('all');

  /** Fila recién creada o editada: se resalta un instante para orientar la vista. */
  protected readonly highlightId = signal<number | null>(null);

  // ---------------------------------------------------------------- Modal
  protected readonly formOpen = signal(false);
  /** null = alta; con valor = edición de ese almacén. */
  protected readonly editing = signal<WarehouseDetail | null>(null);
  protected readonly saving = signal(false);
  protected readonly formError = signal<string | null>(null);
  protected readonly submitted = signal(false);

  private readonly firstField = viewChild<ElementRef<HTMLInputElement>>('firstField');
  private returnFocus: HTMLElement | null = null;

  protected readonly form = this.fb.group({
    code: ['', [Validators.required, Validators.minLength(WAREHOUSE_LIMITS.code.min), Validators.maxLength(WAREHOUSE_LIMITS.code.max)]],
    name: ['', [Validators.required, Validators.minLength(WAREHOUSE_LIMITS.name.min), Validators.maxLength(WAREHOUSE_LIMITS.name.max)]],
    type: this.fb.control<WarehouseType>('Warehouse', Validators.required),
    address: ['', [Validators.required, Validators.minLength(WAREHOUSE_LIMITS.address.min), Validators.maxLength(WAREHOUSE_LIMITS.address.max)]],
    description: ['', Validators.maxLength(WAREHOUSE_LIMITS.description.max)],
    latitude: this.fb.control<number | null>(null, coordinate(90)),
    longitude: this.fb.control<number | null>(null, coordinate(180)),
    isActive: true,
  });

  /** Caracteres capturados en la descripción (contador del campo). */
  protected readonly descriptionLength = signal(0);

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
    this.form.reset({ code: '', name: '', type: 'Warehouse', address: '', description: '', latitude: null, longitude: null, isActive: true });
    this.openForm();
  }

  openEdit(item: WarehouseDetail): void {
    this.editing.set(item);
    this.form.reset({
      code: item.code,
      name: item.name,
      type: item.type,
      address: item.address,
      description: item.description ?? '',
      latitude: item.latitude,
      longitude: item.longitude,
      isActive: item.isActive,
    });
    this.openForm();
  }

  closeForm(): void {
    if (!this.formOpen() || this.saving()) return;
    this.formOpen.set(false);
    this.returnFocus?.focus();
    this.returnFocus = null;
  }

  /** ¿Mostrar el error del campo? Solo después de tocarlo o de intentar guardar. */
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
      name: value.name.trim(),
      type: value.type,
      address: value.address.trim(),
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

  private openForm(): void {
    this.submitted.set(false);
    this.formError.set(null);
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

  /** Clave duplicada y errores de validación del servidor se muestran junto al campo. */
  private applyServerError(error: unknown): void {
    const appError = toAppError(error);

    if (appError.code === 'warehouse.duplicate_code') {
      this.form.controls.code.setErrors({ server: appError.message });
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
