import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

/**
 * Acceso a "¿Olvidaste tu contraseña?" en la pantalla de inicio de sesión.
 * Lo pinta la capa de la app (app.html) solo en /login: así los archivos del login
 * (HTML, estilos y lógica) se mantienen idénticos byte por byte.
 */
@Component({
  selector: 'app-forgot-password-link',
  imports: [RouterLink],
  template: `<a class="forgot" routerLink="/forgot-password">¿Olvidaste tu contraseña?</a>`,
  styles: `
    :host {
      position: fixed;
      left: 50%;
      bottom: max(20px, env(safe-area-inset-bottom));
      z-index: 20;
      transform: translateX(-50%);
    }

    .forgot {
      display: inline-flex;
      align-items: center;
      min-height: 40px;
      padding: 0 18px;
      border: 1px solid rgba(255, 255, 255, 0.28);
      border-radius: 999px;
      color: #ffffff;
      background: rgba(10, 14, 26, 0.72);
      -webkit-backdrop-filter: blur(10px);
      backdrop-filter: blur(10px);
      box-shadow: 0 10px 30px rgba(0, 0, 0, 0.35);
      font: 600 14px/1 'Montserrat', 'Inter', system-ui, sans-serif;
      text-decoration: none;
      white-space: nowrap;
      transition: background-color 200ms ease, border-color 200ms ease;
    }

    .forgot:hover {
      border-color: rgba(255, 255, 255, 0.5);
      background: rgba(10, 14, 26, 0.88);
    }

    .forgot:focus-visible {
      outline: 2px solid #ffffff;
      outline-offset: 3px;
    }
  `,
})
export class ForgotPasswordLink {}
