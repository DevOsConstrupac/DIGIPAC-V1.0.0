import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { environment } from '../../../environments/environment';
import { errorMessage } from '../../core/errors/app-error';
import { Auth } from '../../core/services/auth';

export interface EmailDiagnostics {
  mode: 'smtp' | 'pickup' | 'none';
  deliveryMode: string;
  host: string | null;
  port: number;
  enableSsl: boolean;
  user: string | null;
  hasPassword: boolean;
  from: string | null;
  pickupDirectory: string | null;
  canSendReal: boolean;
  problems: string[];
  hints: string[];
}

export interface MailTestResult {
  sent: boolean;
  mode: string;
  message: string;
  detail: string | null;
}

export interface DemoSeedItem {
  key: string;
  description: string;
  where: string;
  customerId: number | null;
  orderId: number | null;
  folio: string | null;
}

export interface DemoSeedResult {
  created: string[];
  alreadyPresent: string[];
  warnings: string[];
  items: DemoSeedItem[];
}

/** Estado del correo en una frase (lo que IT necesita saber primero). */
export function emailVerdict(diagnostics: EmailDiagnostics): { tone: 'ok' | 'warn' | 'error'; text: string } {
  if (diagnostics.mode === 'smtp') {
    return diagnostics.canSendReal
      ? { tone: 'ok', text: `Envío real por ${diagnostics.host}:${diagnostics.port}.` }
      : { tone: 'error', text: 'SMTP configurado pero incompleto: no se envía ningún correo (se abre ticket a IT).' };
  }
  return diagnostics.mode === 'pickup'
    ? { tone: 'warn', text: 'Sin SMTP: los correos se guardan como .eml en la carpeta de recogida y no llegan a ninguna bandeja.' }
    : { tone: 'error', text: 'Sin SMTP ni carpeta de recogida: las solicitudes de contraseña llegan como ticket a IT.' };
}

/** Herramientas de IT: diagnóstico/prueba del correo y carga de datos muestra (solo en desarrollo). */
@Component({
  selector: 'app-it-tools-panel',
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (isIt) {
    <section class="tools" aria-labelledby="mail-title">
      <h3 id="mail-title">Correo de recuperación de contraseña</h3>
      @if (email(); as d) {
        <p class="verdict" [attr.data-tone]="verdict(d).tone" role="status">{{ verdict(d).text }}</p>
        <dl class="facts">
          <dt>Modo</dt><dd>{{ d.deliveryMode }}</dd>
          <dt>Usuario</dt><dd>{{ d.user ?? '—' }} · contraseña {{ d.hasPassword ? 'capturada' : 'vacía' }}</dd>
          <dt>Remitente</dt><dd>{{ d.from ?? '—' }}</dd>
        </dl>
        @for (problem of d.problems; track problem) { <p class="problem">✖ {{ problem }}</p> }
        @for (hint of d.hints; track hint) { <p class="hint">ℹ {{ hint }}</p> }
      } @else if (emailError()) {
        <p class="problem">{{ emailError() }}</p>
      }
      <form class="tools__row" (ngSubmit)="sendTest()">
        <label class="field"><span>Enviar prueba a</span>
          <input name="to" type="email" [(ngModel)]="testTo" placeholder="Tu correo de IT (vacío = el de tu usuario)" autocomplete="email" />
        </label>
        <button type="submit" class="btn btn--sm" [disabled]="busy()">Enviar correo de prueba</button>
      </form>
      @if (test(); as t) {
        <p [class.ok]="t.sent" [class.problem]="!t.sent" role="status">{{ t.message }}@if (t.detail) { — {{ t.detail }} }</p>
      }
    </section>

    @if (!production) {
      <section class="tools" aria-labelledby="demo-title">
        <h3 id="demo-title">Datos muestra (solo desarrollo)</h3>
        <p class="hint">Crea en Mérida clientes con buró y crédito, ventas PUE/PPD con CFDI, CxC con REP, un corte abierto y 5 pedidos para rutear (4 en la Zona Norte). Repetirlo no duplica nada.</p>
        <button type="button" class="btn btn--sm btn--primary" [disabled]="busy()" (click)="seed()">Cargar datos muestra</button>
        @if (demo(); as r) {
          <p class="ok" role="status">{{ r.created.length }} creados · {{ r.alreadyPresent.length }} ya existían.</p>
          @for (warning of r.warnings; track warning) { <p class="problem">{{ warning }}</p> }
          <ul class="demo-list">
            @for (item of r.items; track item.key) {
              <li><strong>{{ item.folio ?? item.key }}</strong> {{ item.description }} <small>{{ item.where }}</small></li>
            }
          </ul>
        }
        @if (demoError()) { <p class="problem">{{ demoError() }}</p> }
      </section>
    }
    }
  `,
  styles: `
    :host { display: grid; gap: 16px; margin-bottom: 18px; }
    .tools { display: grid; gap: 8px; padding: 14px 16px; border: 1px solid var(--border); border-radius: var(--radius-md, 10px); background: var(--surface-1, transparent); }
    .tools h3 { margin: 0; font-size: calc(15px * var(--font-scale, 1)); }
    .tools__row { display: flex; flex-wrap: wrap; gap: 8px; align-items: flex-end; }
    .tools__row .field { flex: 1 1 260px; }
    .facts { display: grid; grid-template-columns: max-content 1fr; gap: 4px 12px; margin: 0; font-size: calc(13px * var(--font-scale, 1)); }
    .facts dt { color: var(--text-subtle); }
    .facts dd { margin: 0; overflow-wrap: anywhere; }
    .verdict { margin: 0; font-weight: 600; }
    .verdict[data-tone='ok'], .ok { color: var(--success-text, #15803d); }
    .verdict[data-tone='warn'] { color: var(--warning-text, #b45309); }
    .verdict[data-tone='error'], .problem { color: var(--danger-text, #b91c1c); }
    .problem, .hint, .ok { margin: 0; font-size: calc(13px * var(--font-scale, 1)); overflow-wrap: anywhere; }
    .hint { color: var(--text-muted); }
    .demo-list { margin: 0; padding-left: 18px; font-size: calc(13px * var(--font-scale, 1)); }
    .demo-list small { display: block; color: var(--text-subtle); }
  `,
})
export class ItToolsPanel implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiBaseUrl;
  readonly production = environment.production;
  /** El diagnóstico de correo y los datos muestra son solo de IT (Administración también ve Diagnóstico). */
  readonly isIt = inject(Auth).getRole() === 'IT';

  readonly email = signal<EmailDiagnostics | null>(null);
  readonly emailError = signal<string | null>(null);
  readonly test = signal<MailTestResult | null>(null);
  readonly demo = signal<DemoSeedResult | null>(null);
  readonly demoError = signal<string | null>(null);
  readonly busy = signal(false);
  readonly verdict = emailVerdict;
  testTo = '';

  ngOnInit(): void {
    if (!this.isIt) return;
    this.http.get<EmailDiagnostics>(`${this.api}/diagnostics/email`).subscribe({
      next: (value) => this.email.set(value),
      error: (error: unknown) => this.emailError.set(errorMessage(error)),
    });
  }

  sendTest(): void {
    this.busy.set(true);
    this.test.set(null);
    this.http.post<MailTestResult>(`${this.api}/diagnostics/email/test`, { to: this.testTo.trim() || null }).subscribe({
      next: (result) => { this.busy.set(false); this.test.set(result); },
      error: (error: unknown) => { this.busy.set(false); this.test.set({ sent: false, mode: 'none', message: errorMessage(error), detail: null }); },
    });
  }

  seed(): void {
    this.busy.set(true);
    this.demoError.set(null);
    this.http.post<DemoSeedResult>(`${this.api}/dev/demo-data`, {}).subscribe({
      next: (result) => { this.busy.set(false); this.demo.set(result); },
      error: (error: unknown) => { this.busy.set(false); this.demoError.set(errorMessage(error)); },
    });
  }
}
