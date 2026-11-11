import { Injectable, computed, signal } from '@angular/core';
import { Observable, defer, finalize } from 'rxjs';

/**
 * Estado de carga global (bloqueante). Cuenta operaciones en curso: el indicador global se muestra
 * mientras haya al menos una. Úsalo solo para operaciones que el usuario debe esperar (navegación a un
 * módulo, acciones en masa); las cargas de una sección usan `<app-spinner>` local o `.skeleton`.
 */
@Injectable({ providedIn: 'root' })
export class LoadingService {
  private readonly pending = signal(0);
  private readonly message = signal<string | null>(null);

  readonly active = computed(() => this.pending() > 0);
  readonly label = computed(() => this.message() ?? 'Cargando…');

  begin(label?: string): void {
    if (label) this.message.set(label);
    this.pending.update((count) => count + 1);
  }

  end(): void {
    this.pending.update((count) => Math.max(0, count - 1));
    if (this.pending() === 0) this.message.set(null);
  }

  /** Envuelve un observable: muestra el indicador al suscribirse y lo retira al completar, fallar o cancelar. */
  track<T>(source: Observable<T>, label?: string): Observable<T> {
    return defer(() => {
      this.begin(label);
      return source.pipe(finalize(() => this.end()));
    });
  }
}
