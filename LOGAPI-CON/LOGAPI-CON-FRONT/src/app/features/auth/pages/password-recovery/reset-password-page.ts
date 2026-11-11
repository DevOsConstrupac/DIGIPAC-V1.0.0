import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { toAppError } from '../../../../core/errors/app-error';
import { PASSWORD_MAX_LENGTH, PASSWORD_MIN_LENGTH } from '../../../../core/models/auth.models';
import { Auth } from '../../../../core/services/auth';

type ResetState = 'checking' | 'invalid' | 'form' | 'done';

/** Lee el token del fragmento `#token=` (nunca viaja al servidor web). */
export function readResetToken(fragment: string | null): string | null {
  if (!fragment) {
    return null;
  }

  const value = new URLSearchParams(fragment).get('token')?.trim();
  return value && value.length >= 20 ? value : null;
}

export interface PasswordRule {
  label: string;
  ok: boolean;
}

/** Mismas reglas que valida el backend; se muestran en vivo mientras se escribe. */
export function passwordRules(password: string, confirm: string, username: string | null): PasswordRule[] {
  const user = (username ?? '').trim().toLowerCase();
  return [
    {
      label: `Entre ${PASSWORD_MIN_LENGTH} y ${PASSWORD_MAX_LENGTH} caracteres`,
      ok: password.length >= PASSWORD_MIN_LENGTH && password.length <= PASSWORD_MAX_LENGTH,
    },
    { label: 'Combina letras y números', ok: /\p{L}/u.test(password) && /\d/.test(password) },
    { label: 'No contiene tu nombre de usuario', ok: password.length > 0 && (!user || !password.toLowerCase().includes(user)) },
    { label: 'Las dos contraseñas coinciden', ok: password.length > 0 && password === confirm },
  ];
}

@Component({
  selector: 'app-reset-password-page',
  imports: [FormsModule, RouterLink],
  templateUrl: './reset-password-page.html',
  styleUrl: './password-recovery.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ResetPasswordPage implements OnInit {
  private readonly auth = inject(Auth);
  private readonly route = inject(ActivatedRoute);
  private token: string | null = null;

  readonly state = signal<ResetState>('checking');
  readonly username = signal<string | null>(null);
  readonly error = signal<string | null>(null);
  readonly saving = signal(false);
  readonly showPassword = signal(false);
  readonly password = signal('');
  readonly confirm = signal('');

  readonly rules = computed(() => passwordRules(this.password(), this.confirm(), this.username()));
  readonly valid = computed(() => this.rules().every((rule) => rule.ok));

  ngOnInit(): void {
    const fragment = this.route.snapshot.fragment;
    this.token = readResetToken(fragment);

    if (fragment && typeof history !== 'undefined') {
      history.replaceState(history.state, '', location.pathname); // el token no queda en la barra ni en el historial
    }

    if (!this.token) {
      this.fail('El enlace está incompleto. Ábrelo de nuevo desde tu correo o solicita uno nuevo.');
      return;
    }

    this.auth.validatePasswordReset(this.token).subscribe({
      next: (info) => {
        this.username.set(info.username);
        this.state.set('form');
      },
      error: (error: unknown) => this.fail(toAppError(error).message),
    });
  }

  submit(): void {
    if (!this.token || !this.valid() || this.saving()) {
      return;
    }

    this.error.set(null);
    this.saving.set(true);
    this.auth
      .confirmPasswordReset(this.token, this.password())
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.token = null;
          this.password.set('');
          this.confirm.set('');
          this.state.set('done');
        },
        error: (error: unknown) => {
          const appError = toAppError(error);
          if (appError.code === 'auth.reset_invalid_token') {
            this.fail(appError.message);
          } else {
            this.error.set(appError.message);
          }
        },
      });
  }

  private fail(message: string): void {
    this.error.set(message);
    this.state.set('invalid');
  }
}
