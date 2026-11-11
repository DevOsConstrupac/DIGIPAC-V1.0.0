import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { toAppError } from '../../../../core/errors/app-error';
import { Auth } from '../../../../core/services/auth';

/** Paso 1: el usuario escribe su usuario o correo; la respuesta es la misma exista o no la cuenta. */
@Component({
  selector: 'app-forgot-password-page',
  imports: [FormsModule, RouterLink],
  templateUrl: './forgot-password-page.html',
  styleUrl: './password-recovery.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ForgotPasswordPage {
  private readonly auth = inject(Auth);

  identifier = '';
  readonly sending = signal(false);
  readonly error = signal<string | null>(null);
  readonly accepted = signal<string | null>(null);

  submit(): void {
    const identifier = this.identifier.trim();
    if (this.sending()) {
      return;
    }

    if (identifier.length < 3) {
      this.error.set('Escribe tu usuario o el correo registrado en tu cuenta.');
      return;
    }

    this.error.set(null);
    this.sending.set(true);
    this.auth
      .requestPasswordReset(identifier)
      .pipe(finalize(() => this.sending.set(false)))
      .subscribe({
        next: (response) => this.accepted.set(response.message),
        error: (error: unknown) => {
          const appError = toAppError(error);
          this.error.set(
            appError.status === 429
              ? 'Hiciste varias solicitudes seguidas. Espera unos minutos e inténtalo de nuevo.'
              : appError.message,
          );
        },
      });
  }

  again(): void {
    this.accepted.set(null);
    this.identifier = '';
  }
}
