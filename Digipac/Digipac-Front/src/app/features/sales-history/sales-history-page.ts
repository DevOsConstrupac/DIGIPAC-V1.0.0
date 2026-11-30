import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Subject, catchError, of, switchMap } from 'rxjs';
import { OrdersService } from '../../core/services/orders';
import { DeliveryOrder, PagedOrdersResponse, orderStatusLabels } from '../../core/models/orders.model';

/** Zoneless: con propiedades planas la vista no se repinta al llegar la respuesta. */
@Component({
  selector: 'app-sales-history-page',
  imports: [DatePipe, DecimalPipe, FormsModule, RouterLink],
  templateUrl: './sales-history-page.html',
  styleUrl: './sales-history-page.scss',
})
export class SalesHistoryPage implements OnInit {
  private readonly service = inject(OrdersService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly requests = new Subject<{ page: number; search: string }>();

  /** Dentro de la pestaña «Historial» de Ventas: sin encabezado propio. */
  readonly embedded = input(false);

  search = '';

  readonly orders = signal<DeliveryOrder[]>([]);
  readonly page = signal(1);
  readonly totalPages = signal(1);
  readonly totalItems = signal(0);
  readonly loading = signal(false);
  readonly error = signal('');

  private readonly labels = orderStatusLabels;

  ngOnInit(): void {
    this.requests
      .pipe(
        // El error se atrapa por petición: un fallo no corta el flujo y "Actualizar" sigue funcionando.
        switchMap(({ page, search }) =>
          this.service.getHistory(page, search).pipe(catchError(() => of(null))),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((response) => {
        if (response) {
          this.apply(response);
        } else {
          this.loading.set(false);
          this.error.set('No fue posible cargar el historial de ventas.');
        }
      });

    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set('');
    this.requests.next({ page: this.page(), search: this.search.trim() });
  }

  searchNow(): void {
    this.page.set(1);
    this.load();
  }

  go(delta: number): void {
    const next = this.page() + delta;
    if (next >= 1 && next <= this.totalPages()) {
      this.page.set(next);
      this.load();
    }
  }

  status(order: DeliveryOrder): string {
    return this.labels[order.status] ?? `Estado ${order.status}`;
  }

  private apply(response: PagedOrdersResponse): void {
    this.orders.set(response.items);
    this.page.set(response.page);
    this.totalPages.set(Math.max(1, response.totalPages));
    this.totalItems.set(response.totalItems);
    this.loading.set(false);
  }
}
