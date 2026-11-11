import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { WarehouseSummary } from '../models/warehouses.model';
import { WarehousesService } from './warehouses';

export interface ReturnDestinationRequest {
  title: string;
  description: string;
  warehouses: WarehouseSummary[];
  loading: boolean;
  error: string | null;
}

/**
 * Solicita al usuario la sucursal o almacén de retorno OBLIGATORIO antes de crear una ruta o carga.
 * El diálogo vive en el shell de la app (ReturnDestinationDialog), así cualquier pantalla de ruteo
 * queda cubierta aunque no tenga su propio selector.
 */
@Injectable({ providedIn: 'root' })
export class ReturnDestinationPrompt {
  private readonly warehousesApi = inject(WarehousesService);
  private resolver: ((warehouseId: number | null) => void) | null = null;

  readonly request = signal<ReturnDestinationRequest | null>(null);

  ask(title: string, description: string): Observable<number> {
    return new Observable<number>((subscriber) => {
      // Si ya hay un diálogo abierto, se cancela el anterior.
      this.resolver?.(null);

      this.request.set({ title, description, warehouses: [], loading: true, error: null });

      this.resolver = (warehouseId) => {
        this.resolver = null;
        this.request.set(null);

        if (warehouseId === null) {
          subscriber.error(
            new HttpErrorResponse({
              status: 400,
              url: `${environment.apiBaseUrl}/client/return-destination`,
              error: {
                message: 'Debes seleccionar la sucursal o almacén al que regresará la unidad.',
                errorCode: 'route.return_destination_required',
              },
            }),
          );
          return;
        }

        subscriber.next(warehouseId);
        subscriber.complete();
      };

      const loading = this.warehousesApi.getAll().subscribe({
        next: (warehouses) =>
          this.request.update((current) =>
            current
              ? {
                  ...current,
                  warehouses,
                  loading: false,
                  error:
                    warehouses.length === 0
                      ? 'No hay sucursales ni almacenes activos. Da de alta uno antes de rutear.'
                      : null,
                }
              : current,
          ),
        error: () =>
          this.request.update((current) =>
            current ? { ...current, loading: false, error: 'No fue posible cargar las sucursales y almacenes.' } : current,
          ),
      });

      // Si quien llamó cancela la suscripción, se cierra el diálogo.
      return () => {
        loading.unsubscribe();
        if (this.resolver) {
          this.resolver = null;
          this.request.set(null);
        }
      };
    });
  }

  confirm(warehouseId: number): void {
    this.resolver?.(warehouseId);
  }

  cancel(): void {
    this.resolver?.(null);
  }
}
