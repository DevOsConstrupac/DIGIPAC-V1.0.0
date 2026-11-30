import { CurrencyPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { toAppError } from '../../core/errors/app-error';
import { TreasuryAccount } from '../../core/models/treasury.model';
import { WarehouseSummary } from '../../core/models/warehouses.model';
import { CASH_OPERATE_ROLES, CASH_SUPERVISOR_ROLES, TREASURY_READ_ROLES, canWrite, hasAnyRole } from '../../core/security/access';
import { Auth } from '../../core/services/auth';
import {
  CASH_DIFFERENCE_THRESHOLD_MXN,
  CashMovementKind,
  CashShift,
  CashShiftsService,
  MXN_DENOMINATIONS,
  countedTotal,
  shiftStatusLabels,
} from '../../core/services/cash-shifts';
import { ToastService } from '../../core/services/toast';
import { TreasuryService } from '../../core/services/treasury';
import { WarehousesService } from '../../core/services/warehouses';
import { UtcDatePipe } from '../../shared/utc-date.pipe';

/** Caja por turno: abrir con fondo, ingresos y sangrías, arqueo ciego por denominación y aprobación de diferencias. */
@Component({
  selector: 'app-cash-register-page',
  imports: [FormsModule, RouterLink, CurrencyPipe, UtcDatePipe],
  template: `
<div class="page">
  <header class="page-header">
    <div>
      <a class="back-link" routerLink="/dashboard">Panel principal</a>
      <p class="eyebrow">Ventas y tesorería</p>
      <h1>Caja por turno</h1>
      <p class="page-description">Abre tu turno con su fondo, registra ingresos y retiros, y al cerrar cuenta el efectivo por denominación sin ver lo esperado.</p>
    </div>
    <div class="header-actions"><button type="button" class="btn" (click)="load()" [disabled]="busy()">Actualizar</button></div>
  </header>

  @if (canOperate) {
    @if (current(); as shift) {
      <section class="card panel" aria-label="Mi turno">
        <header class="panel__header">
          <div><h2>Mi turno #{{ shift.id }}</h2><span class="muted">{{ shift.warehouseName }} · abierto {{ shift.openedAtUtc | utcDate }}</span></div>
          <span class="badge badge--success">{{ statusLabels[shift.status] }}</span>
        </header>
        <dl class="facts">
          <div><dt>Fondo inicial</dt><dd>{{ shift.openingFloat | currency: 'MXN' }}</dd></div>
          <div><dt>Cobros</dt><dd>{{ shift.paymentsCount }}</dd></div>
          <div><dt>Ingresos</dt><dd>{{ shift.deposits | currency: 'MXN' }}</dd></div>
          <div><dt>Retiros</dt><dd>{{ shift.withdrawals | currency: 'MXN' }}</dd></div>
          @if (!shift.blind) { <div><dt>Efectivo esperado</dt><dd><strong>{{ shift.expectedCash | currency: 'MXN' }}</strong></dd></div> }
        </dl>
        @if (shift.blind) { <p class="muted">Conteo ciego: el efectivo esperado se muestra después de entregar tu arqueo.</p> }

        <form class="decision" (ngSubmit)="addMovement(shift)" aria-label="Ingreso o retiro">
          <div class="mode-switch" role="radiogroup" aria-label="Tipo">
            <label class="checkbox"><input type="radio" name="kind" [checked]="movementKind() === 'Withdrawal'" (change)="movementKind.set('Withdrawal')" /> Retiro / sangría</label>
            <label class="checkbox"><input type="radio" name="kind" [checked]="movementKind() === 'Deposit'" (change)="movementKind.set('Deposit')" /> Ingreso</label>
          </div>
          <div class="form-grid">
            <label class="field"><span>Importe</span><input name="amount" type="number" min="0.01" step="0.01" [(ngModel)]="movementAmount" /></label>
            <label class="field field--wide"><span>Motivo</span><input name="reason" maxlength="300" [(ngModel)]="movementReason" /></label>
            <label class="field"><span>Referencia</span><input name="reference" maxlength="60" [(ngModel)]="movementReference" /></label>
            @if (movementKind() === 'Withdrawal' && accounts().length) {
              <label class="field"><span>Entregar a (tesorería)</span>
                <select name="account" [(ngModel)]="movementAccountId">
                  <option [ngValue]="null">Sin registrar en tesorería</option>
                  @for (account of accounts(); track account.id) { <option [ngValue]="account.id">{{ account.name }}</option> }
                </select></label>
            }
          </div>
          <div class="buttons"><button type="submit" class="btn" [disabled]="busy()">Registrar</button></div>
        </form>

        @if (shift.movements.length) {
          <div class="table-wrap">
            <table class="data-table">
              <thead><tr><th scope="col">Hora</th><th scope="col">Tipo</th><th scope="col">Motivo</th><th scope="col" class="num">Importe</th></tr></thead>
              <tbody>
                @for (movement of shift.movements; track movement.id) {
                  <tr><td>{{ movement.createdAtUtc | utcDate }}</td><td>{{ movement.kind === 'Deposit' ? 'Ingreso' : 'Retiro' }}</td>
                    <td>{{ movement.reason }} @if (movement.treasuryMovementFolio) { <small class="muted">{{ movement.treasuryMovementFolio }}</small> }</td>
                    <td>{{ movement.amount | currency: 'MXN' }}</td></tr>
                }
              </tbody>
            </table>
          </div>
        }

        <form class="decision" (ngSubmit)="close(shift)" aria-label="Arqueo y cierre">
          <h3>Arqueo y cierre</h3>
          <div class="denominations">
            @for (item of denominations; track item.key) {
              <label class="field"><span>{{ item.label }}</span>
                <input type="number" min="0" step="1" [name]="'d' + item.key" [ngModel]="count()[item.key]" (ngModelChange)="setPieces(item.key, $event)" /></label>
            }
          </div>
          <p>Efectivo contado: <strong>{{ countTotal() | currency: 'MXN' }}</strong></p>
          <div class="form-grid">
            <label class="field"><span>Vouchers de tarjeta</span><input name="card" type="number" min="0" step="0.01" [(ngModel)]="declaredCard" /></label>
            <label class="field"><span>Transferencias</span><input name="transfer" type="number" min="0" step="0.01" [(ngModel)]="declaredTransfer" /></label>
            <label class="field field--wide"><span>Motivo (si la diferencia supera {{ threshold | currency: 'MXN' }})</span>
              <input name="closeReason" maxlength="500" [(ngModel)]="closeReason" /></label>
          </div>
          <div class="buttons"><button type="submit" class="btn btn--primary" [disabled]="busy()">Entregar arqueo y cerrar turno</button></div>
        </form>
      </section>
    } @else {
      <form class="card panel" (ngSubmit)="open()" aria-label="Abrir turno">
        <h2>Abrir turno</h2>
        <div class="form-grid">
          <label class="field"><span>Sucursal</span>
            <select name="warehouse" [(ngModel)]="openWarehouseId">
              <option [ngValue]="null">Selecciona…</option>
              @for (warehouse of warehouses(); track warehouse.id) { <option [ngValue]="warehouse.id">{{ warehouse.name }}</option> }
            </select></label>
          <label class="field"><span>Fondo inicial (MXN)</span><input name="float" type="number" min="0" step="0.01" [(ngModel)]="openingFloat" /></label>
        </div>
        <div class="buttons"><button type="submit" class="btn btn--primary" [disabled]="busy()">Abrir turno</button></div>
      </form>
    }
  }

  @if (lastClosed(); as closed) {
    <section class="card panel" aria-label="Resultado del arqueo">
      <h2>Turno #{{ closed.id }} · {{ statusLabels[closed.status] }}</h2>
      <dl class="facts">
        <div><dt>Esperado</dt><dd>{{ closed.expectedCash | currency: 'MXN' }}</dd></div>
        <div><dt>Contado</dt><dd>{{ closed.countedCash | currency: 'MXN' }}</dd></div>
        <div><dt>Diferencia</dt><dd [class.text-danger]="(closed.cashDifference ?? 0) !== 0">{{ closed.cashDifference | currency: 'MXN' }}</dd></div>
      </dl>
      @if (closed.status === 'PendingApproval') { <p class="alert alert--warning">La diferencia supera el umbral: un Supervisor debe aprobar el cierre.</p> }
    </section>
  }

  @if (isSupervisor || shifts().length) {
    <h2>Turnos</h2>
    <div class="card table-wrap">
      <table class="data-table">
        <thead><tr><th scope="col">Turno</th><th scope="col">Cajero</th><th scope="col">Sucursal</th><th scope="col" class="num">Esperado</th>
          <th scope="col" class="num">Contado</th><th scope="col" class="num">Diferencia</th><th scope="col" class="center">Estatus</th><th scope="col"></th></tr></thead>
        <tbody>
          @for (shift of shifts(); track shift.id) {
            <tr>
              <td>#{{ shift.id }} <small class="muted">{{ shift.openedAtUtc | utcDate }}</small></td>
              <td>{{ shift.cashierUserId }}</td>
              <td>{{ shift.warehouseName }}</td>
              <td>{{ shift.expectedCash | currency: 'MXN' }}</td>
              <td>{{ shift.countedCash | currency: 'MXN' }}</td>
              <td [class.text-danger]="(shift.cashDifference ?? 0) !== 0">{{ shift.cashDifference | currency: 'MXN' }}
                @if (shift.differenceReason) { <small class="muted">{{ shift.differenceReason }}</small> }</td>
              <td><span class="badge" [class.badge--success]="shift.status === 'Closed'" [class.badge--warning]="shift.status === 'PendingApproval'"
                [class.badge--info]="shift.status === 'Open'">{{ statusLabels[shift.status] }}</span></td>
              <td>@if (shift.availableActions.includes('approve')) {
                <button type="button" class="btn btn--sm btn--primary" (click)="approving.set(shift.id)">Aprobar</button>
              }</td>
            </tr>
            @if (approving() === shift.id) {
              <tr><td colspan="8">
                <div class="decision" role="group" aria-label="Aprobar diferencia">
                  <label class="field"><span>Motivo de la aprobación</span><input name="approveNotes" maxlength="500" [(ngModel)]="approveNotes" /></label>
                  <div class="buttons"><button type="button" class="btn btn--ghost" (click)="approving.set(null)">Volver</button>
                    <button type="button" class="btn btn--primary" (click)="approve(shift)" [disabled]="busy()">Aprobar cierre</button></div>
                </div>
              </td></tr>
            }
          } @empty { <tr><td colspan="8" class="empty-row">Sin turnos en los últimos 7 días.</td></tr> }
        </tbody>
      </table>
    </div>
  }
</div>`,
  styles: `
    .panel { display: grid; gap: 12px; margin-bottom: 16px; } .panel h2, .panel h3 { margin: 0; }
    .panel__header { display: flex; justify-content: space-between; gap: 8px; align-items: start; }
    .facts { display: grid; grid-template-columns: repeat(auto-fill, minmax(150px, 1fr)); gap: 8px 16px; margin: 0; }
    .facts div { display: grid; gap: 2px; } .facts dt { color: var(--text-subtle); font-size: 12px; } .facts dd { margin: 0; }
    .form-grid { display: grid; gap: .75rem; grid-template-columns: repeat(auto-fill, minmax(170px, 1fr)); } .field--wide { grid-column: 1 / -1; }
    .denominations { display: grid; gap: .5rem; grid-template-columns: repeat(auto-fill, minmax(130px, 1fr)); }
    .decision { display: grid; gap: 8px; padding: 12px; border: 1px solid var(--border); border-radius: 8px; }
    .buttons, .mode-switch { display: flex; flex-wrap: wrap; gap: .5rem; align-items: end; } .checkbox { display: flex; gap: .4rem; align-items: center; }
    .muted { display: block; color: var(--text-subtle); font-size: 12px; } .text-danger { color: var(--danger, #b42318); }
  `,
})
export class CashRegisterPage implements OnInit {
  private readonly role = inject(Auth).getRole();
  readonly canOperate = canWrite(this.role, CASH_OPERATE_ROLES) || hasAnyRole(this.role, ['Supervisor']);
  readonly isSupervisor = hasAnyRole(this.role, CASH_SUPERVISOR_ROLES) || hasAnyRole(this.role, ['Accounting']);
  private readonly canUseTreasury = hasAnyRole(this.role, TREASURY_READ_ROLES);

  private readonly api = inject(CashShiftsService);
  private readonly treasuryApi = inject(TreasuryService);
  private readonly warehousesApi = inject(WarehousesService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly statusLabels = shiftStatusLabels;
  readonly denominations = MXN_DENOMINATIONS;
  readonly threshold = CASH_DIFFERENCE_THRESHOLD_MXN;
  readonly busy = signal(false);
  readonly current = signal<CashShift | null>(null);
  readonly lastClosed = signal<CashShift | null>(null);
  readonly shifts = signal<CashShift[]>([]);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly accounts = signal<TreasuryAccount[]>([]);
  readonly count = signal<Record<string, number>>({});
  readonly countTotal = computed(() => countedTotal(this.count()));
  readonly movementKind = signal<CashMovementKind>('Withdrawal');
  readonly approving = signal<number | null>(null);

  openWarehouseId: number | null = null;
  openingFloat = 0;
  movementAmount: number | null = null;
  movementReason = '';
  movementReference = '';
  movementAccountId: number | null = null;
  declaredCard: number | null = null;
  declaredTransfer: number | null = null;
  closeReason = '';
  approveNotes = '';

  ngOnInit(): void {
    this.warehousesApi.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (list) => this.warehouses.set(list), error: () => this.warehouses.set([]) });
    if (this.canUseTreasury) {
      this.treasuryApi.accounts().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: (list) => this.accounts.set(list.filter((item) => item.isActive && item.currency === 'MXN')),
        error: () => this.accounts.set([]),
      });
    }
    this.load();
  }

  load(): void {
    if (this.canOperate) {
      this.api.current().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (shift) => this.current.set(shift), error: (error: unknown) => this.notifyError(error) });
    }
    this.api.list().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (list) => this.shifts.set(list), error: (error: unknown) => this.notifyError(error) });
  }

  open(): void {
    if (!this.openWarehouseId) {
      this.toasts.warning('Selecciona la sucursal del turno.');
      return;
    }
    this.run(this.api.open(this.openWarehouseId, Number(this.openingFloat) || 0, null), (shift) => {
      this.toasts.success(`Turno #${shift.id} abierto.`);
      this.current.set(shift);
      this.lastClosed.set(null);
      this.load();
    });
  }

  addMovement(shift: CashShift): void {
    const amount = Number(this.movementAmount) || 0;
    if (amount <= 0 || this.movementReason.trim().length < 5) {
      this.toasts.warning('Indica el importe y el motivo (al menos 5 caracteres).');
      return;
    }
    const accountId = this.movementKind() === 'Withdrawal' ? this.movementAccountId : null;
    this.run(this.api.movement(shift.id, this.movementKind(), amount, this.movementReason.trim(), this.movementReference.trim() || null, accountId), (updated) => {
      this.toasts.success(this.movementKind() === 'Deposit' ? 'Ingreso registrado.' : 'Retiro registrado.');
      this.current.set(updated);
      this.movementAmount = null;
      this.movementReason = '';
      this.movementReference = '';
      this.movementAccountId = null;
    });
  }

  setPieces(key: string, pieces: number | null): void {
    this.count.update((current) => ({ ...current, [key]: Math.max(0, Math.floor(Number(pieces) || 0)) }));
  }

  close(shift: CashShift): void {
    const denominations = Object.fromEntries(Object.entries(this.count()).filter(([, pieces]) => pieces > 0));
    this.run(this.api.close(shift.id, {
      denominations, declaredCard: this.declaredCard ?? null, declaredTransfer: this.declaredTransfer ?? null, reason: this.closeReason.trim() || null,
    }), (closed) => {
      this.toasts.success(closed.status === 'PendingApproval' ? 'Arqueo entregado: la diferencia espera aprobación del Supervisor.' : 'Turno cerrado.');
      this.current.set(null);
      this.lastClosed.set(closed);
      this.count.set({});
      this.closeReason = '';
      this.declaredCard = null;
      this.declaredTransfer = null;
      this.load();
    });
  }

  approve(shift: CashShift): void {
    if (this.approveNotes.trim().length < 10) {
      this.toasts.warning('Indica el motivo de la aprobación (al menos 10 caracteres).');
      return;
    }
    this.run(this.api.approve(shift.id, this.approveNotes.trim()), () => {
      this.toasts.success('Cierre aprobado.');
      this.approving.set(null);
      this.approveNotes = '';
      this.load();
    });
  }

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => { this.busy.set(false); next(value); },
      error: (error: unknown) => { this.busy.set(false); this.notifyError(error); },
    });
  }

  private notifyError(error: unknown): void {
    const appError = toAppError(error);
    if (appError.status >= 500 || appError.status === 0 || appError.status === 401 || appError.status === 429) return;
    this.toasts.error(appError.message);
  }
}
