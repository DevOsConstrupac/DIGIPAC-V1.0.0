import { canAccess } from '../../core/security/access';
import { Auth } from '../../core/services/auth';
import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Subject, catchError, debounceTime, merge, of, switchMap, timer } from 'rxjs';
import { toAppError } from '../../core/errors/app-error';
import {
  LOGISTICS_CHIPS,
  LOGISTICS_GROUPS,
  LogisticsBoardCounts,
  LogisticsBoardResponse,
  LogisticsGroup,
  filterBoard,
} from '../../core/models/logistics.model';
import { orderStatusLabel } from '../../core/models/order-status';
import { NotificationsService } from '../../core/services/notifications';
import { OrdersService } from '../../core/services/orders';
import { DEFAULT_PAGE_SIZE, Pager, paginate } from '../../shared/pager/pager';
import { timeAgo } from '../../shared/time-ago';

/** Cada cuánto se refresca solo (además de los eventos en tiempo real). */
export const BOARD_REFRESH_MS = 60_000;

const COUNT_KEYS: Record<LogisticsGroup, keyof LogisticsBoardCounts> = {
  PendingRouting: 'pendingRouting',
  InTransit: 'inTransit',
  Delivered: 'delivered',
  Incident: 'incident',
};

/**
 * Tablero logístico con filtros de estado semánticos: Pendientes de ruteo (ámbar), En ruta (azul),
 * Entregados (esmeralda) e Incidencias/retrasos (coral). Los chips admiten selección múltiple y filtran al
 * instante en el navegador; los datos se refrescan solos con cada notificación del flujo y cada minuto.
 */
@Component({
  selector: 'app-logistics-board-page',
  imports: [DatePipe, DecimalPipe, RouterLink, Pager],
  templateUrl: './logistics-board-page.html',
  styleUrl: './logistics-board-page.scss',
})
export class LogisticsBoardPage implements OnInit {
  /** Almacén ve el tablero pero no tiene bandeja de Órdenes: el folio no es enlace para ese rol. */
  readonly canOpenOrders = canAccess(inject(Auth).getRole(), 'orders');
  private readonly orders = inject(OrdersService);
  private readonly notifications = inject(NotificationsService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh$ = new Subject<void>();

  readonly groups = LOGISTICS_GROUPS;
  readonly chips = LOGISTICS_CHIPS;
  readonly periods = [1, 7, 30] as const;
  readonly statusLabel = orderStatusLabel;
  readonly timeAgo = timeAgo;

  readonly board = signal<LogisticsBoardResponse | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly lastUpdated = signal<Date | null>(null);

  readonly selected = signal<ReadonlySet<LogisticsGroup>>(new Set());
  readonly text = signal('');
  readonly deliveredDays = signal(7);
  readonly page = signal(1);
  readonly pageSize = signal(DEFAULT_PAGE_SIZE);

  readonly filtered = computed(() => filterBoard(this.board()?.items ?? [], this.selected(), this.text()));
  readonly visible = computed(() => paginate(this.filtered(), this.page(), this.pageSize()));

  constructor() {
    // Cualquier cambio de filtro regresa a la primera página.
    effect(() => {
      this.selected();
      this.text();
      this.page.set(1);
    });
  }

  ngOnInit(): void {
    merge(
      this.refresh$,
      timer(BOARD_REFRESH_MS, BOARD_REFRESH_MS),
      // Una tarea nueva del flujo (ruteo, salida, entrega) suele mover pedidos entre chips.
      this.notifications.incoming$.pipe(debounceTime(800)),
    )
      .pipe(
        switchMap(() =>
          this.orders.getLogisticsBoard(this.deliveredDays()).pipe(
            catchError((error: unknown) => {
              this.error.set(toAppError(error).message);
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((board) => {
        this.loading.set(false);
        if (!board) return;
        this.error.set(null);
        this.board.set(board);
        this.lastUpdated.set(new Date());
      });

    this.reload();
  }

  reload(): void {
    this.loading.set(true);
    this.refresh$.next();
  }

  count(group: LogisticsGroup): number {
    return this.board()?.counts[COUNT_KEYS[group]] ?? 0;
  }

  isOn(group: LogisticsGroup): boolean {
    return this.selected().has(group);
  }

  /** Selección múltiple: cada chip se activa o desactiva sin afectar a los demás. */
  toggle(group: LogisticsGroup): void {
    this.selected.update((current) => {
      const next = new Set(current);
      if (next.has(group)) next.delete(group);
      else next.add(group);
      return next;
    });
  }

  clear(): void {
    this.selected.set(new Set());
    this.text.set('');
  }

  setPeriod(days: number): void {
    if (days === this.deliveredDays()) return;
    this.deliveredDays.set(days);
    this.reload();
  }

  onSearch(value: string): void {
    this.text.set(value);
  }
}
