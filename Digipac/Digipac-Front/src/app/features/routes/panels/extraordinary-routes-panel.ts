import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, effect, inject, input, output, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Observable, forkJoin } from 'rxjs';
import { toAppError } from '../../../core/errors/app-error';
import { DriverOption } from '../../../core/models/loads.model';
import { Vehicle } from '../../../core/models/vehicles.model';
import { WarehouseSummary } from '../../../core/models/warehouses.model';
import {
  ExtraordinaryKind,
  ExtraordinaryReason,
  ExtraordinaryRoute,
  ExtraordinaryRouteReport,
  ExtraordinaryRoutesService,
  ExtraordinaryStage,
  extraordinaryReasonLabels,
} from '../../../core/services/extraordinary-routes';
import { LoadsService } from '../../../core/services/loads';
import { ToastService } from '../../../core/services/toast';
import { VehiclesService } from '../../../core/services/vehicles';
import { WarehousesService } from '../../../core/services/warehouses';

const STAGE_BADGES: Record<ExtraordinaryStage, string> = {
  Requested: 'badge--warning', Approved: 'badge--info', InRoute: 'badge--accent', Closed: 'badge--success',
  Rejected: 'badge--danger', Cancelled: 'badge--muted',
};

interface RouteForm {
  kind: ExtraordinaryKind; reason: ExtraordinaryReason; priority: number; justification: string;
  vehicleId: number | null; driverUserId: string; originWarehouseId: number | null; returnWarehouseId: number | null;
}

const emptyForm = (): RouteForm => ({
  kind: 'Extraordinary', reason: 'CustomerUrgency', priority: 2, justification: '',
  vehicleId: null, driverUserId: '', originWarehouseId: null, returnWarehouseId: null,
});

/**
 * Rutas extraordinarias y urgentes en Rutas: solicitud con justificación, unidad y operador sobre los pedidos elegidos,
 * aprobación de Supervisión o Logística (cuatro ojos), línea de tiempo y reporte por motivo con kilómetros.
 */
@Component({
  selector: 'app-extraordinary-routes-panel',
  imports: [FormsModule, DatePipe, DecimalPipe],
  template: `
<section class="extra" aria-labelledby="extra-title">
  <div class="head">
    <div>
      <h3 id="extra-title">Rutas extraordinarias y urgentes</h3>
      <p class="description">Fuera de la programación regular. La extraordinaria no sale sin aprobación; la urgente sale de inmediato y se aprueba después, el mismo día. Aprueba Supervisión o Logística, nunca quien la solicita.</p>
    </div>
    <div class="head__actions">
      <label class="check"><input type="checkbox" name="pendingOnly" [(ngModel)]="pendingOnly" (ngModelChange)="load()" /> Solo por aprobar (todas las fechas)</label>
      <button type="button" class="btn btn--sm btn--ghost" [disabled]="busy()" (click)="toggleReport()">{{ report() ? 'Ocultar reporte' : 'Reporte 30 días' }}</button>
      @if (canWrite()) {
        <button type="button" class="btn btn--sm btn--primary" [disabled]="busy()" (click)="toggleForm()" [attr.aria-expanded]="formOpen()">
          {{ formOpen() ? 'Cerrar solicitud' : 'Solicitar ruta' }}</button>
      }
    </div>
  </div>

  @if (formOpen()) {
    <form class="form" (ngSubmit)="submit()" aria-label="Solicitud de ruta extraordinaria">
      <label><span>Tipo</span>
        <select name="kind" [(ngModel)]="form.kind"><option value="Extraordinary">Extraordinaria (requiere aprobación previa)</option><option value="Urgent">Urgente (aprobación posterior)</option></select></label>
      <label><span>Motivo</span>
        <select name="reason" [(ngModel)]="form.reason">@for (r of reasons; track r) { <option [value]="r">{{ reasonLabels[r] }}</option> }</select></label>
      <label><span>Prioridad</span>
        <select name="priority" [(ngModel)]="form.priority"><option [ngValue]="1">1 · Alta</option><option [ngValue]="2">2 · Media</option><option [ngValue]="3">3 · Baja</option></select></label>
      <label><span>Unidad disponible</span>
        <select name="vehicle" [(ngModel)]="form.vehicleId" required>
          <option [ngValue]="null" disabled>Elige la unidad</option>
          @for (v of vehicles(); track v.id) { <option [ngValue]="v.id">{{ v.name }} · {{ v.licensePlate }} · {{ v.capacity | number: '1.0-0' }} kg</option> }
        </select></label>
      <label><span>Operador (chofer)</span>
        <select name="driver" [(ngModel)]="form.driverUserId" required>
          <option value="" disabled>Elige al operador</option>
          @for (d of drivers(); track d.id) { <option [value]="d.id">{{ d.username }}</option> }
        </select></label>
      <label><span>Sale de</span>
        <select name="origin" [(ngModel)]="form.originWarehouseId">
          <option [ngValue]="null">Mi sucursal / sin especificar</option>
          @for (w of warehouses(); track w.id) { <option [ngValue]="w.id">{{ w.name }}</option> }
        </select></label>
      <label><span>Regresa a</span>
        <select name="return" [(ngModel)]="form.returnWarehouseId" required>
          <option [ngValue]="null" disabled>Elige el retorno</option>
          @for (w of warehouses(); track w.id) { <option [ngValue]="w.id">{{ w.name }}</option> }
        </select></label>
      <label class="wide"><span>Justificación (mínimo 15 caracteres)</span>
        <textarea name="justification" [(ngModel)]="form.justification" rows="2" maxlength="1000" required
                  placeholder="Por qué no puede esperar a la ruta regular"></textarea></label>
      <p class="wide description">
        {{ selectedOrderIds().length > 0 ? selectedOrderIds().length + ' pedido(s) elegidos en la lista de pendientes, en ese orden.' : 'Marca en la lista de pendientes los pedidos de la ruta.' }}
      </p>
      <div class="wide"><button type="submit" class="btn btn--primary" [disabled]="busy() || !formValid()">Enviar solicitud</button></div>
    </form>
  }

  @if (report(); as r) {
    <div class="report" role="region" aria-label="Reporte de rutas extraordinarias">
      <p><strong>{{ r.routes }}</strong> rutas ({{ r.extraordinary }} extraordinarias · {{ r.urgent }} urgentes) ·
        <strong>{{ r.pendingApproval }}</strong> por aprobar · {{ r.overdue }} vencidas · {{ r.rejected }} rechazadas ·
        {{ r.estimatedKm | number: '1.0-1' }} km estimados · {{ r.trackedKm | number: '1.0-1' }} km recorridos</p>
      <table class="data-table" aria-label="Rutas extraordinarias por motivo">
        <thead><tr><th scope="col">Motivo</th><th scope="col" class="num">Rutas</th><th scope="col" class="num">Urgentes</th><th scope="col" class="num">Rechazadas</th><th scope="col" class="num">Km est.</th><th scope="col" class="num">Km GPS</th></tr></thead>
        <tbody>
          @for (row of r.byReason; track row.reason) {
            <tr><td>{{ row.label }}</td><td class="num">{{ row.routes }}</td><td class="num">{{ row.urgent }}</td><td class="num">{{ row.rejected }}</td>
              <td class="num">{{ row.estimatedKm | number: '1.0-1' }}</td><td class="num">{{ row.trackedKm | number: '1.0-1' }}</td></tr>
          } @empty { <tr><td colspan="6" class="empty-row">Sin rutas extraordinarias en el periodo.</td></tr> }
        </tbody>
      </table>
    </div>
  }

  <div class="table-wrap">
    <table class="data-table" aria-label="Rutas extraordinarias">
      <thead><tr><th scope="col">Ruta</th><th scope="col">Motivo · justificación</th><th scope="col">Unidad · operador</th><th scope="col">Etapa</th><th scope="col" class="num">Km</th><th scope="col">Acción</th></tr></thead>
      <tbody>
        @for (x of routes(); track x.id) {
          <tr>
            <td class="mono">{{ x.folio }}
              <span [class]="'badge ' + (x.kind === 'Urgent' ? 'badge--danger' : 'badge--warning')">{{ x.kindLabel }}</span>
              <small>{{ x.loadFolio }} · {{ x.routeDate | date: 'dd/MM/yyyy' }} · P{{ x.priority }}</small></td>
            <td>{{ x.reasonLabel }}<small>{{ x.justification }}</small><small>Solicitó {{ x.requestedByName ?? x.requestedByUserId }}</small></td>
            <td>{{ x.vehicleName }}<small>{{ x.driverName ?? 'Sin operador' }} · {{ x.orders.length }} parada(s) · {{ x.totalWeight | number: '1.0-0' }} kg</small></td>
            <td><span [class]="'badge ' + badge(x.stage)">{{ x.stageLabel }}</span>
              <small>{{ x.approvalLabel }}@if (x.decidedByName) { · {{ x.decidedByName }} }</small>
              @if (x.requiresPostApproval) { <small class="warn">Salió sin aprobación: falta la aprobación posterior</small> }
              @if (x.approvalOverdue) { <small class="warn">Aprobación vencida ({{ x.approvalDueDate | date: 'dd/MM' }})</small> }
              @if (x.decisionNotes) { <small>{{ x.decisionNotes }}</small> }</td>
            <td class="num">{{ x.estimatedKm === null ? '—' : (x.estimatedKm | number: '1.0-1') }}
              @if (x.trackedKm !== null) { <small>GPS {{ x.trackedKm | number: '1.0-1' }}</small> }</td>
            <td class="actions"><div class="cell-actions">
              @if (x.availableActions.length > 0) {
                <input [name]="'notes-' + x.id" [(ngModel)]="notes[x.id]" maxlength="500" placeholder="Notas / motivo"
                       [attr.aria-label]="'Notas para ' + x.folio" />
                <button type="button" class="btn btn--sm btn--primary" [disabled]="busy()" (click)="approve(x)">Aprobar</button>
                <button type="button" class="btn btn--sm" [disabled]="busy() || note(x.id).length < 5" (click)="reject(x)">Rechazar</button>
              }
              <button type="button" class="btn btn--sm btn--ghost" (click)="toggleTimeline(x.id)" [attr.aria-expanded]="openId() === x.id">Seguimiento</button>
            </div></td>
          </tr>
          @if (openId() === x.id) {
            <tr class="timeline"><td colspan="6">
              <ol>
                @for (e of x.timeline; track $index) {
                  <li>{{ e.atUtc | date: 'dd/MM/yyyy HH:mm' }} · <strong>{{ e.label }}</strong>@if (e.userName) { · {{ e.userName }} }@if (e.notes) { — {{ e.notes }} }</li>
                }
              </ol>
              <p class="description">Paradas: @for (o of x.orders; track o.orderId) { <span class="mono">{{ o.folio ?? ('#' + o.orderId) }}</span> ({{ o.statusLabel }}){{ $last ? '' : ' · ' }} }</p>
            </td></tr>
          }
        } @empty { <tr><td colspan="6" class="empty-row">{{ pendingOnly ? 'No hay rutas por aprobar.' : 'Sin rutas extraordinarias para esta fecha.' }}</td></tr> }
      </tbody>
    </table>
  </div>
</section>`,
  styles: `
    .extra { display: grid; gap: 10px; margin-top: 16px; padding-top: 16px; border-top: 1px solid var(--border, #d0d5dd); }
    .head { display: flex; flex-wrap: wrap; gap: 12px; justify-content: space-between; align-items: flex-start; }
    .head__actions { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; }
    .check { display: inline-flex; align-items: center; gap: 6px; }
    .form { display: grid; gap: 10px; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
      padding: 12px; border: 1px solid var(--border, #d0d5dd); border-radius: 8px; }
    .form label { display: grid; gap: 4px; }
    .form .wide { grid-column: 1 / -1; margin: 0; }
    .report { display: grid; gap: 6px; }
    .report p { margin: 0; }
    td small { display: block; color: var(--text-subtle); }
    td small.warn { color: var(--danger, #b42318); }
    .mono { font-family: var(--font-mono, monospace); }
    .actions { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; }
    .actions input { width: 150px; max-width: 100%; }
    .timeline ol { margin: 0; padding-left: 20px; display: grid; gap: 2px; }
  `,
})
export class ExtraordinaryRoutesPanel {
  private readonly api = inject(ExtraordinaryRoutesService);
  private readonly vehiclesApi = inject(VehiclesService);
  private readonly loadsApi = inject(LoadsService);
  private readonly warehousesApi = inject(WarehousesService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  /** Fecha de ruta (yyyy-MM-dd). */
  readonly date = input('');
  /** Puede solicitar (Logística, Supervisión, TI). Aprobar lo decide la API por rol y cuatro ojos. */
  readonly canWrite = input(false);
  /** Pedidos marcados en la lista de pendientes: serán las paradas, en ese orden. */
  readonly selectedOrderIds = input<number[]>([]);
  /** Se emite al crear o rechazar: la lista de pendientes cambia. */
  readonly changed = output<void>();

  readonly routes = signal<ExtraordinaryRoute[]>([]);
  readonly report = signal<ExtraordinaryRouteReport | null>(null);
  readonly formOpen = signal(false);
  readonly openId = signal<number | null>(null);
  readonly busy = signal(false);
  readonly vehicles = signal<Vehicle[]>([]);
  readonly drivers = signal<DriverOption[]>([]);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly reasons = Object.keys(extraordinaryReasonLabels) as ExtraordinaryReason[];
  readonly reasonLabels = extraordinaryReasonLabels;
  pendingOnly = false;
  form: RouteForm = emptyForm();
  notes: Record<number, string | undefined> = {};

  constructor() {
    effect(() => {
      this.date();
      untracked(() => this.load());
    });
  }

  private get day(): string { return `${this.date()}T00:00:00`; }

  badge(stage: ExtraordinaryStage): string { return STAGE_BADGES[stage]; }

  note(id: number): string { return (this.notes[id] ?? '').trim(); }

  formValid(): boolean {
    return this.form.justification.trim().length >= 15 && this.form.vehicleId !== null && this.form.driverUserId !== '' &&
      this.form.returnWarehouseId !== null && this.selectedOrderIds().length > 0;
  }

  load(): void {
    if (!this.pendingOnly && !this.date()) {
      this.routes.set([]);
      return;
    }
    const filter = this.pendingOnly ? { pendingOnly: true } : { from: this.day, to: this.day };
    this.run(this.api.list(filter), (items) => this.routes.set(items));
  }

  toggleForm(): void {
    if (this.formOpen()) {
      this.formOpen.set(false);
      return;
    }
    this.formOpen.set(true);
    this.run(forkJoin({ vehicles: this.vehiclesApi.getAvailable(), drivers: this.loadsApi.getDrivers(), warehouses: this.warehousesApi.getAll() }),
      ({ vehicles, drivers, warehouses }) => {
        this.vehicles.set(vehicles);
        this.drivers.set(drivers);
        this.warehouses.set(warehouses);
      });
  }

  toggleReport(): void {
    if (this.report()) {
      this.report.set(null);
      return;
    }
    const to = this.date() || new Date().toISOString().slice(0, 10);
    const from = new Date(new Date(`${to}T12:00:00`).getTime() - 30 * 86_400_000).toISOString().slice(0, 10);
    this.run(this.api.report(`${from}T00:00:00`, `${to}T00:00:00`), (report) => this.report.set(report));
  }

  toggleTimeline(id: number): void { this.openId.set(this.openId() === id ? null : id); }

  submit(): void {
    if (!this.formValid()) return;
    const f = this.form;
    this.run(this.api.create({
      kind: f.kind, reason: f.reason, priority: f.priority, justification: f.justification.trim(), routeDate: this.day,
      vehicleId: f.vehicleId!, driverUserId: f.driverUserId, originWarehouseId: f.originWarehouseId, returnWarehouseId: f.returnWarehouseId!,
      orderIds: [...this.selectedOrderIds()],
    }), (created) => {
      this.toasts.success(created.kind === 'Urgent'
        ? `Ruta urgente ${created.folio} creada: puede salir ya; queda pendiente la aprobación posterior.`
        : `Ruta extraordinaria ${created.folio} solicitada: espera la aprobación de Supervisión o Logística.`);
      this.form = emptyForm();
      this.formOpen.set(false);
      this.afterChange(true);
    });
  }

  approve(route: ExtraordinaryRoute): void {
    this.run(this.api.approve(route.id, this.note(route.id) || null), (updated) => {
      this.toasts.success(`${updated.folio} aprobada${updated.decidedAfterDispatch ? ' (posterior a la salida)' : ': la unidad ya puede salir'}.`);
      this.afterChange(false);
    });
  }

  reject(route: ExtraordinaryRoute): void {
    this.run(this.api.reject(route.id, this.note(route.id)), (updated) => {
      this.toasts.warning(updated.decidedAfterDispatch
        ? `${updated.folio} rechazada; la unidad ya estaba en ruta y queda para revisión.`
        : `${updated.folio} rechazada: la carga se canceló y los pedidos volvieron a ruteo.`);
      this.afterChange(true);
    });
  }

  private afterChange(ordersChanged: boolean): void {
    this.notes = {};
    if (this.report()) {
      this.report.set(null);
    }
    this.load();
    if (ordersChanged) this.changed.emit();
  }

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => { this.busy.set(false); next(value); },
      error: (error: unknown) => { this.busy.set(false); this.toasts.error(toAppError(error).message); },
    });
  }
}
