import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Auth } from './core/services/auth';
import { NotificationsService } from './core/services/notifications';
import { NotificationBell } from './shared/notification-bell/notification-bell';
import { ReturnDestinationDialog } from './shared/return-destination-dialog/return-destination-dialog';
import { ThemeService } from './core/services/theme';
import { ClipboardList, House, LifeBuoy, LucideAngularModule, Moon, Sun } from 'lucide-angular';
import { canAccess, isReadOnlyRole, roleLabel } from './core/security/access';
import { ForgotPasswordLink } from './features/auth/pages/password-recovery/forgot-password-link';
import { GlobalLoader } from './shared/spinner/global-loader';
import { SessionKeeper } from './core/services/session-keeper';
import { SessionWarningBanner } from './shared/session-warning/session-warning';
import { WorkClockBadge } from './shared/work-clock/work-clock';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, LucideAngularModule, NotificationBell, ReturnDestinationDialog, ForgotPasswordLink, GlobalLoader, SessionWarningBanner, WorkClockBadge],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  private readonly auth = inject(Auth);
  private readonly notifications = inject(NotificationsService);
  /** Renovación silenciosa, aviso previo al vencimiento y latidos del reloj checador. */
  private readonly sessionKeeper = inject(SessionKeeper);
  /** Se inyecta al arrancar para aplicar el tema guardado antes del primer pintado. */
  readonly theme = inject(ThemeService);
  readonly icons = { ClipboardList, House, LifeBuoy, Moon, Sun };

  readonly showTopBar = signal(false);
  readonly username = signal<string | null>(null);
  readonly role = signal<string | null>(null);
  readonly onLogin = signal(false);
  readonly canSeeOrders = computed(() => canAccess(this.role(), 'orders'));
  readonly readOnly = computed(() => isReadOnlyRole(this.role()));
  readonly roleLabel = roleLabel;
  readonly warehouseName = signal<string | null>(null);
  readonly unassigned = signal(false);
  private scopeLoadedFor: string | null = null;

  constructor() {
    inject(Router)
      .events.pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe((event) => {
        const authenticated = this.auth.isAuthenticated();
        const onLogin = event.urlAfterRedirects.startsWith('/login');
        this.showTopBar.set(authenticated && !onLogin);
        this.onLogin.set(onLogin);
        document.documentElement.toggleAttribute('data-login', onLogin);

        if (authenticated) {
          this.sessionKeeper.start();
          const session = this.auth.getSession();
          this.username.set(session?.username ?? null);
          this.role.set(session?.role ?? null);
          void this.notifications.start();
          this.loadScope(session?.username ?? null);
        } else {
          this.sessionKeeper.stop();
          this.scopeLoadedFor = null;
          this.unassigned.set(false);
          this.warehouseName.set(null);
          void this.notifications.disconnect();
        }
      });
  }

  private loadScope(username: string | null): void {
    if (!username || this.scopeLoadedFor === username) {
      return;
    }

    this.scopeLoadedFor = username;
    this.auth.me().subscribe({
      next: (me) => {
        this.warehouseName.set(me.warehouseName);
        this.unassigned.set(me.isUnassigned);
      },
      error: () => {
        this.scopeLoadedFor = null;
      },
    });
  }
}
