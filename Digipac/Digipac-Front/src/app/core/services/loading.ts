import { Injectable, computed, signal } from '@angular/core';
import { Observable, defer, finalize } from 'rxjs';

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

  track<T>(source: Observable<T>, label?: string): Observable<T> {
    return defer(() => {
      this.begin(label);
      return source.pipe(finalize(() => this.end()));
    });
  }
}
