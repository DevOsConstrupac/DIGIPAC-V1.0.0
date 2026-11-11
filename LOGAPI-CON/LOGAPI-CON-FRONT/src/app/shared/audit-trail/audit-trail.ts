import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, input, signal, untracked } from '@angular/core';
import { Subscription } from 'rxjs';
import { History, LucideAngularModule, PencilLine, PlusCircle, Trash2 } from 'lucide-angular';
import { AuditActor, AuditEntityType, AuditTrail } from '../../core/models/audit-trail.model';
import { AuditTrailService } from '../../core/services/audit-trail';
import { roleLabel } from '../../core/security/access';
import { Spinner } from '../spinner/spinner';
import { normalizeUtc, timeAgo } from '../time-ago';

/** Nombre visible de los campos más comunes; el resto se separa de su forma CamelCase. */
const FIELD_LABELS: Readonly<Record<string, string>> = {
  Name: 'Nombre', Code: 'Clave', Address: 'Dirección', Description: 'Descripción', Type: 'Tipo',
  IsActive: 'Estatus', Latitude: 'Latitud', Longitude: 'Longitud', Status: 'Estatus', Customer: 'Cliente',
  DeliveryAddress: 'Dirección de entrega', ScheduledDate: 'Fecha programada', Weight: 'Peso', Total: 'Total',
  AmountPaid: 'Pagado', PaymentStatus: 'Estado de pago', IsPriority: 'Prioridad', PriorityLevel: 'Nivel de prioridad',
  AssignedToUserId: 'Responsable', Capacity: 'Capacidad', LicensePlate: 'Placas', IsAvailable: 'Disponibilidad',
  DriverUserId: 'Chofer', VehicleId: 'Unidad', UnitPrice: 'Precio unitario', SuggestedPrice: 'Precio sugerido',
  UnitOfMeasure: 'Unidad de medida', LegalName: 'Razón social', TaxId: 'RFC', Phone: 'Teléfono', Email: 'Correo',
  ContactName: 'Contacto', ValidFrom: 'Vigente desde', ValidTo: 'Vigente hasta', Sector: 'Sector',
};

const ACTION_LABELS: Readonly<Record<string, string>> = { Create: 'Creó', Update: 'Modificó', Delete: 'Eliminó' };

const DATE_FORMAT = new Intl.DateTimeFormat('es-MX', { dateStyle: 'medium', timeStyle: 'short' });

export function fieldLabel(field: string): string {
  return FIELD_LABELS[field] ?? field.replace(/Id$/, '').replace(/([a-z])([A-Z])/g, '$1 $2');
}

/**
 * Tarjeta de trazabilidad de un registro: quién lo creó, quién lo modificó por última vez (con rol y hora) y
 * los cambios recientes con los campos que tocó cada uno. Se alimenta de la bitácora de auditoría del servidor,
 * que nunca envía a esta vista los valores anteriores/nuevos.
 *
 * Uso: `<app-audit-trail entityType="Warehouse" [entityKey]="item.id" />`
 */
@Component({
  selector: 'app-audit-trail',
  imports: [LucideAngularModule, NgTemplateOutlet, Spinner],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="trail" aria-label="Trazabilidad del registro">
      <header class="trail__header">
        <span class="trail__icon" aria-hidden="true"><lucide-icon [img]="historyIcon" [size]="16" /></span>
        <h3>Trazabilidad</h3>
        @if (trail(); as data) {
          <span class="trail__count">{{ data.totalChanges }} {{ data.totalChanges === 1 ? 'registro' : 'registros' }}</span>
        }
      </header>

      @if (loading()) {
        <app-spinner size="sm" [inline]="true" label="Consultando bitácora…" />
      } @else if (error()) {
        <p class="trail__muted">
          {{ error() }}
          <button type="button" class="trail__retry" (click)="load()">Reintentar</button>
        </p>
      } @else if (trail(); as data) {
        @if (data.totalChanges === 0) {
          <p class="trail__muted">Sin movimientos en la bitácora: el registro es anterior a la auditoría.</p>
        } @else {
          <dl class="trail__actors">
            <div>
              <dt>Creado por</dt>
              <dd>
                @if (data.created; as created) {
                  <ng-container *ngTemplateOutlet="actor; context: { $implicit: created }" />
                } @else {
                  <span class="trail__muted">Sin registro de alta</span>
                }
              </dd>
            </div>
            <div>
              <dt>Última modificación</dt>
              <dd>
                @if (data.lastChange; as last) {
                  <ng-container *ngTemplateOutlet="actor; context: { $implicit: last }" />
                }
              </dd>
            </div>
          </dl>

          @if (data.recent.length > 0) {
            <details class="trail__history">
              <summary>Cambios recientes ({{ data.recent.length }})</summary>
              <ol class="timeline">
                @for (event of data.recent; track $index) {
                  <li class="timeline__item" [attr.data-action]="event.action">
                    <span class="timeline__dot" aria-hidden="true">
                      <lucide-icon [img]="actionIcon(event.action)" [size]="12" />
                    </span>
                    <div>
                      <p class="timeline__what">
                        <strong>{{ actionLabel(event.action) }}</strong>
                        @if (event.action === 'Update' && event.fields.length > 0) {
                          {{ fieldsText(event.fields) }}
                        }
                      </p>
                      <p class="timeline__who">
                        {{ who(event) }} ·
                        <time [attr.datetime]="iso(event.atUtc)" [title]="absolute(event.atUtc)">{{ relative(event.atUtc) }}</time>
                      </p>
                    </div>
                  </li>
                }
              </ol>
            </details>
          }
        }
      }
    </section>

    <ng-template #actor let-value>
      <span class="actor__avatar" aria-hidden="true">{{ initials(value.username) }}</span>
      <span class="actor__body">
        <span class="actor__name">{{ value.username || 'Proceso automático' }}</span>
        @if (value.role) {
          <span class="actor__role">{{ role(value.role) }}</span>
        }
        <time class="actor__time" [attr.datetime]="iso(value.atUtc)" [title]="relative(value.atUtc)">{{ absolute(value.atUtc) }}</time>
      </span>
    </ng-template>
  `,
  styles: `
    :host { display: block; }

    .trail {
      position: relative;
      padding: 14px 16px;
      overflow: hidden;
      border: 1px solid color-mix(in srgb, var(--primary, #0272ea) 22%, var(--border, #595452));
      border-radius: var(--radius-md, 10px);
      background: color-mix(in srgb, var(--primary, #0272ea) 5%, var(--surface-2, transparent));
    }

    /* Línea de luz superior, firma visual de las tarjetas clave. */
    .trail::before {
      position: absolute;
      inset: 0 16px auto;
      height: 1px;
      background: linear-gradient(90deg, transparent, var(--glow-line, rgba(2, 114, 234, 0.6)), transparent);
      content: '';
    }

    .trail__header {
      display: flex;
      align-items: center;
      gap: 8px;
      margin-bottom: 12px;
    }

    .trail__header h3 {
      margin: 0;
      font-size: calc(12.5px * var(--font-scale, 1));
      font-weight: 600;
      letter-spacing: 0.05em;
      text-transform: uppercase;
    }

    .trail__icon {
      display: grid;
      place-items: center;
      width: 26px;
      height: 26px;
      border-radius: 7px;
      color: var(--accent, #4aa3ff);
      background: var(--accent-bg, rgba(2, 114, 234, 0.12));
    }

    .trail__count {
      margin-left: auto;
      padding: 2px 8px;
      border: 1px solid var(--border, #595452);
      border-radius: 999px;
      color: var(--text-subtle, #8f8984);
      font-size: calc(11.5px * var(--font-scale, 1));
      font-variant-numeric: tabular-nums;
    }

    .trail__muted {
      margin: 0;
      color: var(--text-subtle, #8f8984);
      font-size: calc(12.5px * var(--font-scale, 1));
    }

    .trail__retry {
      margin-left: 6px;
      padding: 0;
      border: 0;
      color: var(--accent, #4aa3ff);
      background: none;
      font: inherit;
      text-decoration: underline;
      cursor: pointer;
    }

    .trail__actors {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 12px 16px;
      margin: 0;
    }

    @media (max-width: 520px) {
      .trail__actors { grid-template-columns: 1fr; }
    }

    .trail__actors dt {
      margin-bottom: 6px;
      color: var(--text-subtle, #8f8984);
      font-size: calc(11.5px * var(--font-scale, 1));
      font-weight: 500;
    }

    .trail__actors dd {
      display: flex;
      align-items: center;
      gap: 10px;
      min-width: 0;
      margin: 0;
    }

    .actor__avatar {
      display: grid;
      flex: none;
      place-items: center;
      width: 30px;
      height: 30px;
      border: 1px solid color-mix(in srgb, var(--primary, #0272ea) 45%, transparent);
      border-radius: 50%;
      color: var(--accent, #4aa3ff);
      background: var(--accent-bg, rgba(2, 114, 234, 0.12));
      font-size: calc(11px * var(--font-scale, 1));
      font-weight: 700;
    }

    .actor__body {
      display: flex;
      flex-wrap: wrap;
      align-items: baseline;
      gap: 2px 8px;
      min-width: 0;
    }

    .actor__name {
      overflow: hidden;
      font-size: calc(13.5px * var(--font-scale, 1));
      font-weight: 600;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .actor__role {
      padding: 1px 6px;
      border-radius: 5px;
      color: var(--text-muted, #aea7a3);
      background: var(--surface-hover, rgba(255, 255, 255, 0.06));
      font-size: calc(11px * var(--font-scale, 1));
    }

    .actor__time {
      flex-basis: 100%;
      color: var(--text-subtle, #8f8984);
      font-size: calc(12px * var(--font-scale, 1));
      font-variant-numeric: tabular-nums;
    }

    .trail__history {
      margin-top: 12px;
      padding-top: 10px;
      border-top: 1px dashed var(--border, #595452);
    }

    .trail__history summary {
      color: var(--accent, #4aa3ff);
      font-size: calc(12.5px * var(--font-scale, 1));
      font-weight: 500;
      cursor: pointer;
    }

    .timeline {
      position: relative;
      margin: 10px 0 0;
      padding: 0;
      list-style: none;
    }

    /* Hilo vertical que une los eventos. */
    .timeline::before {
      position: absolute;
      top: 8px;
      bottom: 8px;
      left: 10px;
      width: 1px;
      background: var(--border, #595452);
      content: '';
    }

    .timeline__item {
      position: relative;
      display: flex;
      gap: 10px;
      padding: 4px 0;
    }

    .timeline__dot {
      position: relative;
      display: grid;
      flex: none;
      place-items: center;
      width: 21px;
      height: 21px;
      border: 1px solid currentColor;
      border-radius: 50%;
      color: var(--accent, #4aa3ff);
      background: var(--surface-overlay, #001d3c);
    }

    [data-action='Create'] .timeline__dot { color: var(--success-text, #4ade80); }
    [data-action='Delete'] .timeline__dot { color: var(--danger-text, #f87171); }

    .timeline__what,
    .timeline__who {
      margin: 0;
      font-size: calc(12.5px * var(--font-scale, 1));
      line-height: 1.45;
    }

    .timeline__who {
      color: var(--text-subtle, #8f8984);
      font-size: calc(11.5px * var(--font-scale, 1));
    }
  `,
})
export class AuditTrailCard {
  private readonly api = inject(AuditTrailService);

  readonly entityType = input.required<AuditEntityType>();
  readonly entityKey = input.required<string | number>();

  protected readonly trail = signal<AuditTrail | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly historyIcon = History;

  private request: Subscription | null = null;

  constructor() {
    // Recarga al cambiar de registro; cancela la petición anterior si aún no respondía.
    effect((onCleanup) => {
      this.entityType();
      this.entityKey();
      untracked(() => this.load());
      onCleanup(() => this.request?.unsubscribe());
    });
  }

  /** Vuelve a consultar (p. ej. después de guardar el registro). */
  load(): void {
    this.request?.unsubscribe();
    this.loading.set(true);
    this.error.set(null);
    this.request = this.api.getTrail(this.entityType(), this.entityKey()).subscribe({
      next: (trail) => {
        this.trail.set(trail);
        this.loading.set(false);
      },
      error: (failure: { status?: number }) => {
        this.trail.set(null);
        this.loading.set(false);
        this.error.set(
          failure?.status === 403
            ? 'Tu rol no tiene acceso a la trazabilidad de este registro.'
            : 'No se pudo consultar la trazabilidad.',
        );
      },
    });
  }

  protected actionLabel(action: string): string {
    return ACTION_LABELS[action] ?? action;
  }

  protected actionIcon(action: string) {
    return action === 'Create' ? PlusCircle : action === 'Delete' ? Trash2 : PencilLine;
  }

  protected fieldsText(fields: string[]): string {
    const labels = [...new Set(fields.map(fieldLabel))];
    return labels.length > 3 ? `${labels.slice(0, 3).join(', ')} y ${labels.length - 3} más` : labels.join(', ');
  }

  protected who(actor: AuditActor): string {
    const name = actor.username || 'Proceso automático';
    return actor.role ? `${name} (${roleLabel(actor.role)})` : name;
  }

  protected role(value: string): string {
    return roleLabel(value);
  }

  protected initials(username: string | null): string {
    if (!username) return '⚙';
    const parts = username.split(/[\s._-]+/).filter(Boolean);
    return ((parts[0]?.[0] ?? '') + (parts[1]?.[0] ?? parts[0]?.[1] ?? '')).toUpperCase();
  }

  protected iso(value: string): string {
    return normalizeUtc(value);
  }

  protected absolute(value: string): string {
    const date = new Date(normalizeUtc(value));
    return Number.isNaN(date.getTime()) ? '—' : DATE_FORMAT.format(date);
  }

  protected relative(value: string): string {
    return timeAgo(value);
  }
}
