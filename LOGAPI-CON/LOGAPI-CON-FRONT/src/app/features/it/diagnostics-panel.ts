import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { errorMessage } from '../../core/errors/app-error';
import {
  AUDIT_ACTION_LABELS,
  AuditPage,
  ERROR_SOURCE_LABELS,
  ErrorLogPage,
  ErrorSource,
  parseChanges,
} from '../../core/models/diagnostics.model';
import { roleLabel } from '../../core/security/access';
import { DiagnosticsService } from '../../core/services/diagnostics';
import { UtcDatePipe } from '../../shared/utc-date.pipe';

type View = 'errors' | 'audit';

/** Health Dashboard ampliado: bitácora técnica de errores (con stack) y auditoría de acciones de usuario. */
@Component({
  selector: 'app-diagnostics-panel',
  imports: [FormsModule, UtcDatePipe],
  templateUrl: './diagnostics-panel.html',
  styleUrl: './diagnostics-panel.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DiagnosticsPanel implements OnInit {
  private readonly api = inject(DiagnosticsService);

  readonly sourceLabels = ERROR_SOURCE_LABELS;
  readonly sources = Object.keys(ERROR_SOURCE_LABELS) as ErrorSource[];
  readonly actionLabels = AUDIT_ACTION_LABELS;
  readonly roleLabel = roleLabel;
  readonly parseChanges = parseChanges;

  readonly view = signal<View>('errors');
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly errors = signal<ErrorLogPage | null>(null);
  readonly audit = signal<AuditPage | null>(null);
  readonly entityTypes = signal<string[]>([]);
  readonly expanded = signal<number | null>(null);

  source: ErrorSource | '' = '';
  search = '';
  auditUser = '';
  auditEntity = '';
  auditAction = '';
  page = 1;

  ngOnInit(): void {
    this.load();
    this.api.getAuditEntityTypes().subscribe({ next: (types) => this.entityTypes.set(types ?? []), error: () => this.entityTypes.set([]) });
  }

  show(view: View): void {
    this.view.set(view);
    this.page = 1;
    this.expanded.set(null);
    this.load();
  }

  apply(): void {
    this.page = 1;
    this.load();
  }

  go(delta: number): void {
    this.page = Math.max(1, this.page + delta);
    this.load();
  }

  toggle(id: number): void {
    this.expanded.update((current) => (current === id ? null : id));
  }

  totalPages(): number {
    const data = this.view() === 'errors' ? this.errors() : this.audit();
    return data ? Math.max(1, Math.ceil(data.total / Math.max(1, data.pageSize))) : 1;
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    const done = () => this.loading.set(false);
    const fail = (error: unknown) => {
      done();
      this.error.set(errorMessage(error));
    };

    if (this.view() === 'errors') {
      this.api.getErrors({ source: this.source || null, search: this.search, page: this.page }).subscribe({
        next: (data) => {
          this.errors.set({ ...data, items: data?.items ?? [], last24hBySource: data?.last24hBySource ?? {} });
          done();
        },
        error: fail,
      });
    } else {
      this.api.getAudit({ user: this.auditUser, entityType: this.auditEntity, action: this.auditAction, page: this.page }).subscribe({
        next: (data) => {
          this.audit.set({ ...data, items: data?.items ?? [] });
          done();
        },
        error: fail,
      });
    }
  }
}
