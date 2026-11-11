import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ToastrService } from 'ngx-toastr';

export type ToastKind = 'success' | 'error' | 'info' | 'warning';

/**
 * Avisos efímeros globales (errores de red/servidor, confirmaciones, notificaciones entrantes).
 * Fachada sobre ngx-toastr: el resto de la app no depende de la librería y conserva esta API.
 * La apariencia (modo claro/oscuro) está en `styles.scss` (sección «Notificaciones flotantes»).
 */
@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly toastr = inject(ToastrService);
  private readonly router = inject(Router);
  private readonly lastShown = new Map<string, number>();
  /** Momento del último aviso transversal (sin conexión, 429, 5xx) emitido por el interceptor. */
  private lastSystemAt = 0;

  show(kind: ToastKind, title: string, message: string, link: string | null = null, durationMs = 6000): void {
    // Evita repetir el mismo aviso en ráfaga (p. ej. varias peticiones fallando a la vez).
    const key = `${kind}|${title}|${message}`;
    const now = Date.now();
    if ((this.lastShown.get(key) ?? 0) > now - 4000) {
      return;
    }
    this.lastShown.set(key, now);

    const toast = this.toastr.show(message, title, {
      timeOut: durationMs,
      disableTimeOut: durationMs <= 0,
      // Con enlace, el clic lleva al detalle; sin enlace, solo cierra el aviso.
      toastClass: link ? 'ngx-toastr toast--link' : 'ngx-toastr',
    }, `toast-${kind}`);

    // ngx-toastr devuelve null cuando descarta el aviso (p. ej. por el límite de avisos abiertos).
    if (link && toast) {
      toast.onTap.subscribe(() => void this.router.navigateByUrl(link));
    }
  }

  success(message: string, title = 'Listo'): void {
    this.show('success', title, message);
  }

  /**
   * Error de una acción de pantalla. Si el interceptor acaba de avisar del mismo fallo (sin
   * conexión o error del servidor), no se repite un segundo aviso.
   */
  error(message: string, title = 'Algo salió mal'): void {
    if (Date.now() - this.lastSystemAt < 1500) return;
    this.show('error', title, message, null, 9000);
  }

  /** Aviso transversal del interceptor HTTP (red, límite de peticiones, servidor). */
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
