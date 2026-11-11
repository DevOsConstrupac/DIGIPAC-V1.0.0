import { CommonModule } from '@angular/common';
import { ToastService } from '../../../../core/services/toast';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectorRef, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { errorMessage } from '../../../../core/errors/app-error';
import { CreateVehicleRequest, UpdateVehicleRequest, Vehicle } from '../../../../core/models/vehicles.model';
import { Auth } from '../../../../core/services/auth';
import { VehiclesService } from '../../../../core/services/vehicles';

/** Roles con permiso de editar unidades (mismo criterio que PUT /api/Vehicles/{id}). */
const VEHICLE_MANAGER_ROLES = ['Administrator', 'IT', 'Owner', 'Logistics'];

/** Mínimo de caracteres del motivo de alta/baja (mismo que el backend). */
export const STATUS_REASON_MIN_LENGTH = 5;

@Component({
  selector: 'app-vehicles-page',
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './vehicles-page.html',
  styleUrl: './vehicles-page.scss',
})
export class VehiclesPage implements OnInit {
  private readonly vehiclesService = inject(VehiclesService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly toasts = inject(ToastService);

  /** Solo los roles que el backend autoriza ven los controles de alta/baja. */
  readonly canManage = VEHICLE_MANAGER_ROLES.some(
    (role) => role.toLowerCase() === (inject(Auth).getRole() ?? '').trim().toLowerCase(),
  );
  readonly reasonMinLength = STATUS_REASON_MIN_LENGTH;

  vehicles: Vehicle[] = [];

  name = '';
  capacity: number | null = null;
  brand = '';
  model = '';
  licensePlate = '';
  isAvailable = true;

  isLoading = false;
  isCreating = false;
  errorMessage = '';

  // ---------------------------------------------------------------- Alta / baja administrativa
  /** Unidad cuyo alta/baja se está confirmando (null = panel cerrado). */
  readonly statusTarget = signal<Vehicle | null>(null);
  readonly statusReason = signal('');
  readonly statusSaving = signal(false);
  readonly statusError = signal<string | null>(null);

  /** Edición en línea del equipo GPS de una unidad. */
  readonly gpsEditId = signal<number | null>(null);
  readonly gpsDraft = signal('');
  readonly gpsSaving = signal(false);
  readonly gpsError = signal<string | null>(null);

  ngOnInit(): void {
    this.loadVehicles();
  }

  loadVehicles(): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.vehiclesService.getAll().subscribe({
      next: (vehicles) => {
        this.vehicles = vehicles;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: (error: unknown) => {
        this.isLoading = false;
        this.errorMessage = this.getErrorMessage(error, 'No fue posible cargar los vehículos.');
        this.cdr.detectChanges();
      },
    });
  }

  createVehicle(): void {
    this.errorMessage = '';

    const request: CreateVehicleRequest = {
      name: this.name.trim(),
      capacity: this.capacity ?? 0,
      brand: this.brand.trim(),
      model: this.model.trim(),
      licensePlate: this.licensePlate.trim(),
      isAvailable: this.isAvailable,
    };

    if (
      request.name.length < 3 ||
      request.capacity <= 0 ||
      request.brand.length === 0 ||
      request.model.length === 0 ||
      request.licensePlate.length === 0
    ) {
      this.errorMessage = 'Completa correctamente todos los campos.';
      return;
    }

    this.isCreating = true;

    this.vehiclesService.create(request).subscribe({
      next: (vehicle) => {
        this.vehicles = [...this.vehicles, vehicle];
        this.resetForm();
        this.isCreating = false;
        this.toasts.success(`Vehículo ${vehicle.name} creado correctamente.`);
        this.cdr.detectChanges();
      },
      error: (error: unknown) => {
        this.isCreating = false;
        this.toasts.error(this.getErrorMessage(error, 'No fue posible crear el vehículo.'));
        this.cdr.detectChanges();
      },
    });
  }

  /** Estado operativo legible: la baja administrativa tiene prioridad sobre la disponibilidad. */
  statusLabel(vehicle: Vehicle): string {
    if (!vehicle.isActive) return 'Dada de baja';
    if (vehicle.currentLoadId) return `En carga #${vehicle.currentLoadId}`;
    return vehicle.isAvailable ? 'Disponible' : 'No disponible';
  }

  /** No se permite dar de baja una unidad con carga activa (regla del backend). */
  canDeactivate(vehicle: Vehicle): boolean {
    return vehicle.isActive && !vehicle.currentLoadId;
  }

  openStatusChange(vehicle: Vehicle): void {
    this.statusTarget.set(vehicle);
    this.statusReason.set('');
    this.statusError.set(null);
  }

  cancelStatusChange(): void {
    this.statusTarget.set(null);
    this.statusReason.set('');
    this.statusError.set(null);
  }

  confirmStatusChange(): void {
    const vehicle = this.statusTarget();
    if (!vehicle) return;

    const reason = this.statusReason().trim();
    const activate = !vehicle.isActive;

    if (reason.length < STATUS_REASON_MIN_LENGTH) {
      this.statusError.set(`Indica el motivo (mínimo ${STATUS_REASON_MIN_LENGTH} caracteres).`);
      return;
    }

    if (!activate && vehicle.currentLoadId) {
      this.statusError.set(
        `La unidad tiene la carga #${vehicle.currentLoadId} activa. Registra primero su retorno.`,
      );
      return;
    }

    // Se reenvían los datos actuales: solo cambia el alta/baja.
    const request: UpdateVehicleRequest = {
      name: vehicle.name,
      capacity: vehicle.capacity,
      brand: vehicle.brand,
      model: vehicle.model,
      licensePlate: vehicle.licensePlate,
      isAvailable: vehicle.isAvailable,
      isActive: activate,
      reason,
    };

    this.statusSaving.set(true);
    this.statusError.set(null);

    this.vehiclesService.update(vehicle.id, request).subscribe({
      next: (updated) => {
        this.vehicles = this.vehicles.map((item) => (item.id === updated.id ? updated : item));
        this.statusSaving.set(false);
        this.statusTarget.set(null);
        this.statusReason.set('');
        this.toasts.success(activate
          ? `Unidad ${updated.name} reactivada.`
          : `Unidad ${updated.name} dada de baja; ya no se le asignarán cargas.`);
        this.cdr.detectChanges();
      },
      error: (error: unknown) => {
        this.statusSaving.set(false);
        this.statusError.set(this.getErrorMessage(error, 'No fue posible cambiar el estatus de la unidad.'));
      },
    });
  }

  startGpsEdit(vehicle: Vehicle): void {
    this.gpsEditId.set(vehicle.id);
    this.gpsDraft.set(vehicle.gpsDeviceId ?? '');
    this.gpsError.set(null);
  }

  cancelGpsEdit(): void {
    this.gpsEditId.set(null);
    this.gpsError.set(null);
  }

  saveGpsDevice(vehicle: Vehicle): void {
    const deviceId = this.gpsDraft().trim();

    if (deviceId.length > 100) {
      this.gpsError.set('El identificador del equipo admite hasta 100 caracteres.');
      return;
    }

    // Se reenvían los datos actuales: solo cambia el equipo GPS ('' = quitar).
    const request: UpdateVehicleRequest = {
      name: vehicle.name,
      capacity: vehicle.capacity,
      brand: vehicle.brand,
      model: vehicle.model,
      licensePlate: vehicle.licensePlate,
      isAvailable: vehicle.isAvailable,
      gpsDeviceId: deviceId,
      reason: deviceId ? `Asignación de equipo GPS ${deviceId}` : 'Retiro del equipo GPS de la unidad',
    };

    this.gpsSaving.set(true);
    this.gpsError.set(null);

    this.vehiclesService.update(vehicle.id, request).subscribe({
      next: (updated) => {
        this.vehicles = this.vehicles.map((item) => (item.id === updated.id ? updated : item));
        this.gpsSaving.set(false);
        this.gpsEditId.set(null);
        this.toasts.success(deviceId
          ? `Equipo GPS ${deviceId} asignado a ${updated.name}.`
          : `Se quitó el equipo GPS de ${updated.name}.`);
        this.cdr.detectChanges();
      },
      error: (error: unknown) => {
        this.gpsSaving.set(false);
        this.gpsError.set(this.getErrorMessage(error, 'No fue posible guardar el equipo GPS.'));
      },
    });
  }

  private resetForm(): void {
    this.name = '';
    this.capacity = null;
    this.brand = '';
    this.model = '';
    this.licensePlate = '';
    this.isAvailable = true;
  }

  /** Mensaje del ProblemDetails de la API (incluye folio de rastreo en errores de servidor). */
  private getErrorMessage(error: unknown, fallback: string): string {
    return error instanceof HttpErrorResponse ? errorMessage(error) : fallback;
  }
}
