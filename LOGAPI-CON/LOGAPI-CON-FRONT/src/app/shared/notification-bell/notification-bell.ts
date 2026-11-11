import { Component, ElementRef, HostListener, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Bell, LucideAngularModule } from 'lucide-angular';
import { AppNotification } from '../../core/models/notifications.model';
import { NotificationsService } from '../../core/services/notifications';
import { timeAgo } from '../time-ago';

@Component({
  selector: 'app-notification-bell',
  imports: [LucideAngularModule],
  templateUrl: './notification-bell.html',
  styleUrl: './notification-bell.scss',
})
export class NotificationBell {
  private readonly host = inject(ElementRef<HTMLElement>);
  private readonly router = inject(Router);
  readonly notifications = inject(NotificationsService);
  readonly icons = { Bell };

  readonly open = signal(false);
  readonly badge = computed(() => {
    const count = this.notifications.unreadCount();
    return count > 99 ? '99+' : String(count);
  });
  readonly ariaLabel = computed(() => {
    const count = this.notifications.unreadCount();
    return count === 0 ? 'Notificaciones, sin pendientes' : `Notificaciones, ${count} sin leer`;
  });
  readonly realtimeLabel = computed(() => {
    switch (this.notifications.realtimeState()) {
      case 'connected':
        return 'En vivo';
      case 'connecting':
      case 'reconnecting':
        return 'Reconectando…';
      default:
        return 'Sin conexión en vivo';
    }
  });

  readonly timeAgo = timeAgo;

  toggle(): void {
    const next = !this.open();
    this.open.set(next);
    if (next) {
      void this.notifications.refresh();
    }
  }

  async select(notification: AppNotification): Promise<void> {
    this.open.set(false);
    await this.notifications.markRead(notification);
    if (notification.link) {
      await this.router.navigateByUrl(notification.link);
    }
  }

  markAll(): void {
    void this.notifications.markAllRead();
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node)) {
      this.open.set(false);
    }
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.open.set(false);
  }
}
