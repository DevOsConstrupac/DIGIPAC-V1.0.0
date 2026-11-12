import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ToastrService } from 'ngx-toastr';

export type ToastKind = 'success' | 'error' | 'info' | 'warning';

@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly toastr = inject(ToastrService);
  private readonly router = inject(Router);
  private readonly lastShown = new Map<string, number>();
  private lastSystemAt = 0;

  show(kind: ToastKind, title: string, message: string, link: string | null = null, durationMs = 6000): void {
    // Evita repetir el mismo aviso en ráfaga.
    const key = `${kind}|${title}|${message}`;
    const now = Date.now();
    if ((this.lastShown.get(key) ?? 0) > now - 4000) {
      return;
    }
    this.lastShown.set(key, now);

    const toast = this.toastr.show(message, title, {
      timeOut: durationMs,
      disableTimeOut: durationMs <= 0,
      toastClass: link ? 'ngx-toastr toast--link' : 'ngx-toastr',
    }, `toast-${kind}`);

    // ngx-toastr devuelve null cuando descarta el aviso (límite de avisos abiertos).
    if (link && toast) {
      toast.onTap.subscribe(() => void this.router.navigateByUrl(link));
    }
  }

  success(message: string, title = 'Listo'): void {
    this.show('success', title, message);
  }

  /** Si el interceptor acaba de avisar del mismo fallo, no se repite el aviso. */
  error(message: string, title = 'Algo salió mal'): void {
    if (Date.now() - this.lastSystemAt < 1500) return;
    this.show('error', title, message, null, 9000);
  }

  system(kind: ToastKind, title: string, message: string): void {
    this.lastSystemAt = Date.now();
    this.show(kind, title, message, null, kind === 'error' ? 9000 : 6000);
  }

  warning(message: string, title = 'Atención'): void {
    this.show('warning', title, message, null, 7000);
  }

  info(message: string, title = 'Aviso'): void {
    this.show('info', title, message);
  }
}
