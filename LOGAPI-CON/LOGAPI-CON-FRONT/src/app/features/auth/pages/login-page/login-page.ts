import { Component, inject, ChangeDetectorRef } from '@angular/core'; // <--- 1. Importa ChangeDetectorRef
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { PublicOrdersService } from '../../../../core/services/public-orders';
import { PublicOrderStatus, paymentStatusLabels } from '../../../../core/models/sales.model';
import { orderStatusLabels } from '../../../../core/models/orders.model';
import { toAppError } from '../../../../core/errors/app-error';
import { OrderStatus } from '../../../../core/models/order-status';
import { Auth } from '../../../../core/services/auth';
import { HttpErrorResponse } from '@angular/common/http';
import { finalize } from 'rxjs';
import { CommonModule, DecimalPipe } from '@angular/common';

@Component({
  selector: 'app-login-page',
  imports: [CommonModule, FormsModule, DecimalPipe],
  templateUrl: './login-page.html',
  styleUrl: './login-page.scss',
})
export class LoginPage {
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);
  /** Consulta pública (sin sesión): celular + número de pedido/folio. */
  private readonly publicOrders = inject(PublicOrdersService);
  private readonly cdr = inject(ChangeDetectorRef); // <--- 2. Inyecta ChangeDetectorRef aquí

  activeLogin: 'user' | 'client' | null = null;

  // Variables de Login de Personal
  username = '';
  password = '';

  // Variables de Consulta de Clientes
  clientOrderNumberInput = '';
  clientPhoneInput = '';
  showClientCard = false;
  consultedOrder: PublicOrderStatus | null = null;

  isLoading = false;
  errorMessage = '';

  readonly statusLabels = orderStatusLabels;
  readonly paymentStatusLabels = paymentStatusLabels;

  openLogin(): void {
    this.activeLogin = 'user';
    this.errorMessage = '';
  }

  closeLogin(): void {
    this.activeLogin = null;
    this.errorMessage = '';
    this.password = '';
  }

  openClientLogin(): void {
    this.activeLogin = 'client';
    this.errorMessage = '';
  }

  closeClientLogin(): void {
    this.activeLogin = null;
    this.errorMessage = '';
    this.clientOrderNumberInput = '';
    this.clientPhoneInput = '';
    this.showClientCard = false;
    this.consultedOrder = null;
  }

  login(): void {
    this.errorMessage = '';

    if (!this.username.trim() || !this.password) {
      this.errorMessage = 'Ingresa tu usuario y contraseña.';
      return;
    }

    this.isLoading = true;

    this.auth
      .login({
        username: this.username.trim(),
        password: this.password,
      })
      .pipe(finalize(() => {
        // Zoneless: la respuesta HTTP no dispara la detección de cambios; sin esto el mensaje de
        // «Usuario o contraseña incorrectos» y el botón en carga no se repintaban hasta otro clic.
        this.isLoading = false;
        this.cdr.markForCheck();
      }))
      .subscribe({
        next: () => {
          this.password = '';
          void this.router.navigateByUrl('/dashboard');
        },
        error: (error: unknown) => {
          this.password = '';

          if (error instanceof HttpErrorResponse && error.status === 401) {
            this.errorMessage = 'Usuario o contraseña incorrectos.';
            return;
          }

          if (error instanceof HttpErrorResponse && error.status === 0) {
            this.errorMessage = 'No fue posible conectarse con la API.';
            return;
          }

          this.errorMessage = 'Ocurrió un error al iniciar sesión.';
        },
      });
  }

  /** Consulta pública: el cliente se identifica con su celular (registrado al vender) y su número de pedido o folio. */
  clientOrder(): void {
    this.errorMessage = '';
    this.consultedOrder = null;
    this.showClientCard = false;

    const phoneDigits = this.clientPhoneInput.replace(/\D/g, '');
    if (phoneDigits.length < 10) {
      this.errorMessage = 'Ingresa tu número de celular a 10 dígitos.';
      return;
    }

    if (!this.clientOrderNumberInput.trim()) {
      this.errorMessage = 'Debe ingresar un número de pedido o folio.';
      return;
    }

    this.isLoading = true;

    this.publicOrders.lookup(this.clientPhoneInput.trim(), this.clientOrderNumberInput.trim())
      .pipe(finalize(() => {
        this.isLoading = false;
        this.cdr.detectChanges(); // la app es zoneless: se refresca explícitamente
      }))
      .subscribe({
        next: (foundOrder) => {
          this.consultedOrder = foundOrder;
          this.showClientCard = true;
          this.cdr.detectChanges();
        },
        error: (error: unknown) => {
          const appError = toAppError(error);
          if (appError.status === 0) {
            this.errorMessage = 'No fue posible conectarse con la API.';
          } else if (appError.status === 429) {
            this.errorMessage = 'Demasiadas consultas. Espera un minuto e inténtalo de nuevo.';
          } else if (appError.status === 404 || appError.status === 400) {
            this.errorMessage = appError.message;
          } else {
            this.errorMessage = 'Ocurrió un error al consultar el pedido.';
          }
          this.cdr.detectChanges();
        }
      });
  }

  // Métodos de apoyo visual para la tarjeta del cliente
  getStatusLabel(status: number): string {
    return this.statusLabels[status] ?? `Estado ${status}`;
  }

  /**
   * Etapa visible para el cliente: 1 Registrado, 2 En ruta, 3 Entregado, 0 cancelado/especial.
   * Antes se comparaba `status >= 7`, que con la numeración actual marcaba como avanzados
   * pedidos que seguían en validación (estatus 14–20).
   */
  trackingPhase(status: number): number {
    switch (status) {
      case OrderStatus.Delivered:
      case OrderStatus.Finished:
        return 3;
      case OrderStatus.InTransit:
      case OrderStatus.ClientValidated:
      case OrderStatus.PartiallyDelivered:
        return 2;
      case OrderStatus.Cancelled:
      case OrderStatus.Special:
        return 0;
      default:
        return 1;
    }
  }

  getProgressPercentage(status: number): number {
    return [0, 10, 50, 100][this.trackingPhase(status)];
  }

  // Método para cerrar y limpiar la tarjeta modal del cliente
  resetClientSearch(): void {
    this.consultedOrder = null;
    this.showClientCard = false;
    this.clientOrderNumberInput = '';
    this.cdr.detectChanges();
  }
}
