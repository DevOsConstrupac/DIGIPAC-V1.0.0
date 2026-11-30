import { Component, DestroyRef, OnInit, inject, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { toAppError } from '../../core/errors/app-error';
import { CatalogItem } from '../../core/models/accounting.model';
import { AccountingService } from '../../core/services/accounting';
import { CommercialService, CreateCustomerRequest, CustomerDirectoryItem } from '../../core/services/commercial';

const blank = (value: string): string | null => (value.trim() === '' ? null : value.trim());

/** Devuelve el problema que impide guardar (o null). La API vuelve a validar todo. */
export function quickCreateProblem(request: CreateCustomerRequest): string | null {
  if (request.legalName.trim().length < 3) return 'Escribe el nombre o razón social (mínimo 3 caracteres).';
  if (request.phone) {
    const digits = request.phone.replace(/\D/g, '').replace(/^521?(?=\d{10}$)/, '');
    if (digits.length !== 10) return 'El celular debe tener 10 dígitos.';
  }
  if (request.taxId) {
    if (!/^[A-ZÑ&]{3,4}\d{6}[A-Z\d]{3}$/i.test(request.taxId)) return 'El RFC no tiene un formato válido (12 o 13 caracteres).';
    if (!request.fiscalRegime) return 'Con RFC indica el régimen fiscal (está en su constancia de situación fiscal).';
    if (!/^\d{5}$/.test(request.fiscalPostalCode ?? '')) return 'Con RFC indica el código postal fiscal (5 dígitos).';
  }
  return null;
}

/**
 * Alta rápida de cliente (Clientes y Ventas). Solo el nombre es obligatorio; los datos fiscales se piden únicamente si
 * el cliente requiere factura con su RFC. El crédito se solicita después desde su ficha y lo autoriza Dirección.
 */
@Component({
  selector: 'app-customer-quick-create',
  imports: [FormsModule],
  template: `
    <div class="qc-backdrop" (click)="close()"></div>
    <section class="qc" role="dialog" aria-modal="true" aria-labelledby="qc-title" (keydown.escape)="close()">
      <header class="qc__head">
        <h2 id="qc-title">Nuevo cliente</h2>
        <button type="button" class="btn btn--ghost btn--sm" (click)="close()" aria-label="Cerrar">✕</button>
      </header>
      <form class="qc__grid" (ngSubmit)="save()" aria-label="Alta rápida de cliente">
        <label class="field qc__wide"><span>Nombre o razón social *</span>
          <input name="legalName" [(ngModel)]="form.legalName" maxlength="250" required autocomplete="off" /></label>
        <label class="field"><span>Celular (10 dígitos)</span>
          <input name="phone" type="tel" inputmode="tel" [(ngModel)]="phone" maxlength="20" placeholder="999 123 4567" /></label>
        <label class="field"><span>Contacto</span><input name="contact" [(ngModel)]="contact" maxlength="200" /></label>
        <label class="field"><span>Correo</span><input name="email" type="email" [(ngModel)]="email" maxlength="200" /></label>
        <label class="field"><span>Clave anterior (opcional)</span>
          <input name="code" [(ngModel)]="code" maxlength="50" placeholder="Se genera si la dejas vacía" /></label>
        <label class="field qc__wide"><span>Dirección de entrega</span><input name="address" [(ngModel)]="address" maxlength="500" /></label>
        <label class="field"><span>Sector</span><input name="sector" [(ngModel)]="sector" maxlength="100" /></label>

        <label class="check qc__wide">
          <input type="checkbox" name="invoice" [(ngModel)]="invoice" /> Requiere factura con su RFC
          <small>Sin RFC se factura como público en general.</small>
        </label>
        @if (invoice) {
          <label class="field"><span>RFC *</span><input name="taxId" [(ngModel)]="taxId" maxlength="13" autocomplete="off" /></label>
          <label class="field"><span>Régimen fiscal *</span>
            @if (regimes().length > 0) {
              <select name="regime" [(ngModel)]="regime">
                <option value="">Selecciona…</option>
                @for (r of regimes(); track r.code) { <option [value]="r.code">{{ r.code }} · {{ r.label }}</option> }
              </select>
            } @else {
              <input name="regime" [(ngModel)]="regime" maxlength="3" placeholder="601" />
            }
          </label>
          <label class="field"><span>CP fiscal *</span><input name="postal" [(ngModel)]="postalCode" maxlength="5" inputmode="numeric" /></label>
          <label class="field"><span>Uso de CFDI</span>
            @if (uses().length > 0) {
              <select name="use" [(ngModel)]="cfdiUse">
                @for (u of uses(); track u.code) { <option [value]="u.code">{{ u.code }} · {{ u.label }}</option> }
              </select>
            } @else {
              <input name="use" [(ngModel)]="cfdiUse" maxlength="4" />
            }
          </label>
        }

        @if (error(); as message) { <div class="alert alert--danger qc__wide" role="alert">{{ message }}</div> }
        <footer class="qc__actions qc__wide">
          <small>El crédito se solicita después desde la ficha del cliente y lo autoriza Dirección.</small>
          <button type="button" class="btn btn--ghost" (click)="close()" [disabled]="saving()">Cancelar</button>
          <button type="submit" class="btn btn--primary" [disabled]="saving()" [attr.aria-busy]="saving()">Guardar cliente</button>
        </footer>
      </form>
    </section>
  `,
  styles: `
    .qc-backdrop { position: fixed; inset: 0; z-index: var(--z-overlay); background: var(--overlay); }
    .qc {
      position: fixed; top: 50%; left: 50%; z-index: var(--z-modal); transform: translate(-50%, -50%);
      display: grid; gap: 14px; width: min(760px, calc(100vw - 32px)); max-height: calc(100vh - 48px); overflow: auto;
      padding: 24px; border: 1px solid var(--glass-border); border-radius: var(--radius-lg);
      color: var(--text); background: var(--surface-overlay); box-shadow: var(--elevation-3);
    }
    .qc__head { display: flex; align-items: center; justify-content: space-between; gap: 12px; }
    .qc__head h2 { margin: 0; font-size: 1.1rem; }
    .qc__grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(100%, 200px), 1fr)); gap: 12px; align-items: start; }
    .qc__wide { grid-column: 1 / -1; }
    .check { display: flex; flex-wrap: wrap; align-items: center; gap: 6px 8px; }
    .check small, .qc__actions small { color: var(--text-subtle); }
    .qc__actions { display: flex; flex-wrap: wrap; align-items: center; justify-content: flex-end; gap: 8px; }
    .qc__actions small { flex: 1 1 260px; }
  `,
})
export class CustomerQuickCreate implements OnInit {
  private readonly commercial = inject(CommercialService);
  private readonly accounting = inject(AccountingService);
  private readonly destroyRef = inject(DestroyRef);

  readonly created = output<CustomerDirectoryItem>();
  readonly closed = output<void>();

  readonly regimes = signal<CatalogItem[]>([]);
  readonly uses = signal<CatalogItem[]>([]);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);

  form = { legalName: '' };
  phone = '';
  contact = '';
  email = '';
  code = '';
  address = '';
  sector = '';
  invoice = false;
  taxId = '';
  regime = '';
  postalCode = '';
  cfdiUse = 'G03';

  ngOnInit(): void {
    // Sin catálogo (p. ej. sin permiso) los campos fiscales quedan como texto: la API valida igual.
    this.accounting.catalogs().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (catalogs) => {
        this.regimes.set(catalogs.fiscalRegimes);
        this.uses.set(catalogs.cfdiUses.filter((item) => item.code !== 'CP01' && item.code !== 'CN01'));
      },
      error: () => undefined,
    });
  }

  request(): CreateCustomerRequest {
    return {
      legalName: this.form.legalName.trim(), customerCode: blank(this.code), contactName: blank(this.contact), phone: blank(this.phone),
      email: blank(this.email), defaultDeliveryAddress: blank(this.address), defaultSector: blank(this.sector),
      taxId: this.invoice ? blank(this.taxId)?.toUpperCase() ?? null : null,
      fiscalRegime: this.invoice ? blank(this.regime) : null,
      fiscalPostalCode: this.invoice ? blank(this.postalCode) : null,
      cfdiUse: this.invoice ? blank(this.cfdiUse) : null,
    };
  }

  save(): void {
    const request = this.request();
    const problem = quickCreateProblem(request) ?? (this.invoice && !request.taxId ? 'Escribe el RFC o desmarca «Requiere factura».' : null);
    this.error.set(problem);
    if (problem) return;

    this.saving.set(true);
    this.commercial.createCustomer(request).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (customer) => {
        this.saving.set(false);
        this.created.emit(customer);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.error.set(toAppError(error).message);
      },
    });
  }

  close(): void {
    if (!this.saving()) this.closed.emit();
  }
}
