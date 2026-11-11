import { HttpClient, HttpParams } from '@angular/common/http';
import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { Observable, Subject, firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AppNotification, NotificationListResponse } from '../models/notifications.model';
import { VehiclePosition } from '../models/telemetry.model';
import { RealtimeHub } from './realtime-hub';
import { Auth } from './auth';
import { ToastService } from './toast';
import { ErrorReporter } from './error-reporter';

export type RealtimeState = 'disconnected' | 'connecting' | 'connected' | 'reconnecting';

/**
 * Notificaciones del usuario: historial vía REST y avisos en tiempo real vía SignalR.
 * Un único servicio para toda la app (campanita, panel de órdenes, toasts).
 */
@Injectable({ providedIn: 'root' })
export class NotificationsService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(Auth);
  private readonly toasts = inject(ToastService);
  private readonly reporter = inject(ErrorReporter);
  private readonly endpoint = `${environment.apiBaseUrl}/notifications`;
  private readonly hubUrl = `${environment.apiBaseUrl.replace(/\/api\/?$/, '')}/hubs/notifications`;

  private connection: RealtimeHub | null = null;
  private readonly incoming = new Subject<AppNotification>();
  private readonly positions = new Subject<VehiclePosition>();

  readonly items = signal<AppNotification[]>([]);
  readonly unreadCount = signal(0);
  readonly loading = signal(false);
  readonly realtimeState = signal<RealtimeState>('disconnected');
  readonly hasUnread = computed(() => this.unreadCount() > 0);

  /** Emite cada aviso que llega en tiempo real (el panel de órdenes lo usa para refrescarse). */
  readonly incoming$: Observable<AppNotification> = this.incoming.asObservable();

  /** Posiciones GPS en tiempo real (evento `vehiclePosition`; solo roles de seguimiento y el chofer de la carga). */
  readonly vehiclePositions$: Observable<VehiclePosition> = this.positions.asObservable();

  constructor() {
    inject(DestroyRef).onDestroy(() => void this.disconnect());
  }

  /** Inicia (o reutiliza) la conexión y carga el historial. Idempotente. */
  async start(): Promise<void> {
    if (!this.auth.isAuthenticated()) {
      return;
    }

    void this.refresh();

    if (this.connection) {
      return;
    }

    this.connection = new RealtimeHub({
      url: this.hubUrl,
      // Se lee en cada (re)conexión para usar siempre el token vigente.
      accessTokenFactory: () => this.auth.getToken(),
      retryDelaysMs: [0, 2000, 5000, 10000, 30000, 60000],
      onStateChange: (state) => {
        if (state === 'reconnecting' && this.realtimeState() === 'connected') {
          this.reporter.report({ source: 'Realtime', location: 'SignalR /hubs/notifications', message: 'Se perdió la conexión en tiempo real; reconectando.' });
        }
        this.realtimeState.set(state);
      },
      onReconnected: () => void this.refresh(),
    });

    this.connection.on('notification', (notification) => this.onIncoming(notification as AppNotification));
    this.connection.on('vehiclePosition', (position) => this.positions.next(position as VehiclePosition));
    this.connection.start();
  }

  async disconnect(): Promise<void> {
    const connection = this.connection;
    this.connection = null;
    this.realtimeState.set('disconnected');
    this.items.set([]);
    this.unreadCount.set(0);

    connection?.stop();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);

    try {
      const params = new HttpParams().set('take', '30');
      const response = await firstValueFrom(this.http.get<NotificationListResponse>(this.endpoint, { params }));
      this.items.set(response.items);
      this.unreadCount.set(response.unreadCount);
    } catch {
      // El interceptor ya informó el error de red/servidor.
    } finally {
      this.loading.set(false);
    }
  }

  /**
   * Abrir o leer una notificación la retira de la bandeja activa (el servidor la marca como leída y
   * ya no la devuelve). Si la petición falla, la notificación vuelve a su lugar.
   */
  async markRead(notification: AppNotification): Promise<void> {
    const snapshot = this.removeLocal((item) => item.id === notification.id);

    if (notification.isRead) {
      return;
    }

    try {
      await firstValueFrom(this.http.post(`${this.endpoint}/${notification.id}/read`, {}));
    } catch {
      this.restore(snapshot);
    }
  }

  /** El usuario abrió la entidad (p. ej. el pedido): sus avisos sobre ella salen de la bandeja. */
  async dismissEntity(entityType: string, entityId: number): Promise<void> {
    const snapshot = this.removeLocal((item) => item.entityType === entityType && item.entityId === entityId);

    try {
      const params = new HttpParams().set('entityType', entityType).set('entityId', String(entityId));
      await firstValueFrom(this.http.post(`${this.endpoint}/dismiss`, {}, { params }));
    } catch {
      this.restore(snapshot);
    }
  }

  /** Limpia la bandeja: todo queda leído y deja de mostrarse. */
  async markAllRead(): Promise<void> {
    const previous = this.items();
    const previousCount = this.unreadCount();
    this.items.set([]);
    this.unreadCount.set(0);

    try {
      await firstValueFrom(this.http.post(`${this.endpoint}/read-all`, {}));
    } catch {
      this.items.set(previous);
      this.unreadCount.set(previousCount);
    }
  }

  private onIncoming(notification: AppNotification): void {
    this.items.update((current) => [notification, ...current.filter((item) => item.id !== notification.id)].slice(0, 50));

    if (!notification.isRead) {
      this.unreadCount.update((count) => count + 1);
    }

    this.toasts.show('info', notification.title, notification.message, notification.link);
    this.incoming.next(notification);
  }

  private removeLocal(match: (item: AppNotification) => boolean): { items: AppNotification[]; unread: number } {
    const snapshot = { items: this.items(), unread: this.unreadCount() };
    const removed = snapshot.items.filter(match);
    if (removed.length > 0) {
      this.items.set(snapshot.items.filter((item) => !match(item)));
      this.unreadCount.set(Math.max(0, snapshot.unread - removed.filter((item) => !item.isRead).length));
    }
    return snapshot;
  }

  private restore(snapshot: { items: AppNotification[]; unread: number }): void {
    this.items.set(snapshot.items);
    this.unreadCount.set(snapshot.unread);
  }
}
