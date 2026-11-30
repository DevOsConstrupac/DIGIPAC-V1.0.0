import { CurrencyPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { toAppError } from '../../../core/errors/app-error';
import { CURRENCIES, CurrencyCode, SupplierDetail, SupplierSummary, UpsertSupplierRequest } from '../../../core/models/suppliers.model';
import { SUPPLIER_DETAIL_ROLES, SUPPLIER_WRITE_ROLES, canWrite, hasAnyRole } from '../../../core/security/access';
import { Auth } from '../../../core/services/auth';
import { SuppliersService } from '../../../core/services/suppliers';
import { ToastService } from '../../../core/services/toast';
import { UtcDatePipe } from '../../../shared/utc-date.pipe';

interface SupplierForm {
  supplierCode: string;
  legalName: string;
  tradeName: string;
  taxId: string;
  isForeign: boolean;
  country: string;
  fiscalRegime: string;
  postalCode: string;
  address: string;
  contactName: string;
  phone: string;
  email: string;
  defaultCurrency: CurrencyCode;
  creditDays: number;
  creditLimit: number;
  bankName: string;
  bankAccount: string;
  category: string;
  notes: string;
}

const emptyForm = (): SupplierForm => ({
  supplierCode: '', legalName: '', tradeName: '', taxId: '', isForeign: false, country: 'MX', fiscalRegime: '', postalCode: '',
  address: '', contactName: '', phone: '', email: '', defaultCurrency: 'MXN', creditDays: 0, creditLimit: 0, bankName: '',
  bankAccount: '', category: '', notes: '',
});

const RFC = /^[A-ZÑ&]{3,4}[0-9]{6}[A-Z0-9]{3}$/;

/** CLABE: 18 dígitos; el último es (10 − Σ(dígito × 3,7,1 mod 10)) mod 10 (misma regla que la API). */
export function isValidClabe(value: string): boolean {
  if (!/^[0-9]{18}$/.test(value)) return false;
  const weights = [3, 7, 1];
  let sum = 0;
  for (let index = 0; index < 17; index++) sum += (Number(value[index]) * weights[index % 3]) % 10;
  return (10 - (sum % 10)) % 10 === Number(value[17]);
}

/** Catálogo de proveedores: alta, edición, baja lógica con motivo y reactivación. */
@Component({
  selector: 'app-suppliers-panel',
  imports: [FormsModule, CurrencyPipe, UtcDatePipe],
  template: `
    <section class="card suppliers" aria-label="Proveedores">
      <div class="suppliers__toolbar">
        <label class="field field--grow">
          <span>Buscar</span>
          <input name="supplierSearch" [ngModel]="search()" (ngModelChange)="search.set($event)" (keydown.enter)="load()"
            placeholder="Razón social, clave o RFC" />
        </label>
        <label class="checkbox">
          <input type="checkbox" name="includeInactive" [ngModel]="includeInactive()" (ngModelChange)="includeInactive.set($event); load()" />
          Incluir dados de baja
        </label>
        <button type="button" class="btn" (click)="load()" [disabled]="loading()">Buscar</button>
        @if (canEdit) {
          <button type="button" class="btn btn--primary" (click)="startCreate()">Nuevo proveedor</button>
        }
      </div>

      <div class="suppliers__layout" [class.suppliers__layout--detail]="editing() !== null">
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th scope="col">Clave</th><th scope="col">Razón social</th><th scope="col">RFC / ID fiscal</th>
                <th scope="col" class="center">Moneda</th><th scope="col" class="num">Crédito</th><th scope="col" class="center">Estatus</th>
              </tr>
            </thead>
            <tbody>
              @for (supplier of suppliers(); track supplier.id) {
                <tr class="selectable" [class.selectable--active]="selectedId() === supplier.id" tabindex="0"
                  (click)="open(supplier)" (keydown.enter)="open(supplier)" [attr.aria-label]="'Ver ' + supplier.legalName">
                  <td><strong>{{ supplier.supplierCode }}</strong></td>
                  <td>{{ supplier.legalName }} @if (supplier.isForeign) { <small class="badge badge--info">Extranjero</small> }</td>
                  <td>{{ supplier.taxId }}</td>
                  <td>{{ supplier.defaultCurrency ?? 'MXN' }}</td>
                  <td>{{ supplier.creditDays ? supplier.creditDays + ' días' : 'Contado' }}</td>
                  <td><span class="badge" [class.badge--success]="supplier.isActive" [class.badge--neutral]="!supplier.isActive">
                    {{ supplier.isActive ? 'Activo' : 'Baja' }}</span></td>
                </tr>
              } @empty {
                <tr><td colspan="6" class="empty-row">{{ loading() ? 'Cargando…' : 'No hay proveedores para esta búsqueda.' }}</td></tr>
              }
            </tbody>
          </table>
        </div>

        @if (editing() !== null) {
          <form class="supplier-form" (ngSubmit)="save()" [attr.aria-label]="selectedId() ? 'Editar proveedor' : 'Nuevo proveedor'">
            <header class="supplier-form__header">
              <h3>{{ selectedId() ? form().legalName : 'Nuevo proveedor' }}</h3>
              <button type="button" class="btn btn--ghost btn--sm" (click)="close()" aria-label="Cerrar">✕</button>
            </header>

            @if (detail(); as current) {
              @if (!current.isActive) {
                <p class="alert alert--warning">Dado de baja: {{ current.deactivationReason }}</p>
              }
              @if (current.updatedAtUtc) {
                <p class="muted">Última edición {{ current.updatedAtUtc | utcDate }} por {{ current.updatedByUserId }}</p>
              }
            }

            <fieldset [disabled]="!canEdit || busy()">
              <div class="supplier-form__grid">
                <label class="field"><span>Clave</span>
                  <input name="code" maxlength="50" required [ngModel]="form().supplierCode" (ngModelChange)="patch({ supplierCode: $event })" /></label>
                <label class="field field--wide"><span>Razón social</span>
                  <input name="legalName" maxlength="250" required [ngModel]="form().legalName" (ngModelChange)="patch({ legalName: $event })" /></label>
                <label class="field field--wide"><span>Nombre comercial</span>
                  <input name="tradeName" maxlength="250" [ngModel]="form().tradeName" (ngModelChange)="patch({ tradeName: $event })" /></label>
                <label class="checkbox"><input type="checkbox" name="isForeign" [ngModel]="form().isForeign"
                  (ngModelChange)="patch({ isForeign: $event, country: $event ? '' : 'MX' })" /> Proveedor extranjero</label>
                <label class="field"><span>{{ form().isForeign ? 'ID fiscal' : 'RFC' }}</span>
                  <input name="taxId" maxlength="50" required [ngModel]="form().taxId" (ngModelChange)="patch({ taxId: $event })" /></label>
                <label class="field"><span>País (ISO)</span>
                  <input name="country" maxlength="2" [readonly]="!form().isForeign" [ngModel]="form().country" (ngModelChange)="patch({ country: $event })" /></label>
                @if (!form().isForeign) {
                  <label class="field"><span>Régimen fiscal</span>
                    <input name="regime" maxlength="3" placeholder="601" [ngModel]="form().fiscalRegime" (ngModelChange)="patch({ fiscalRegime: $event })" /></label>
                  <label class="field"><span>Código postal</span>
                    <input name="postal" maxlength="5" [ngModel]="form().postalCode" (ngModelChange)="patch({ postalCode: $event })" /></label>
                }
                <label class="field field--wide"><span>Domicilio</span>
                  <input name="address" maxlength="500" [ngModel]="form().address" (ngModelChange)="patch({ address: $event })" /></label>
                <label class="field"><span>Contacto</span>
                  <input name="contact" maxlength="200" [ngModel]="form().contactName" (ngModelChange)="patch({ contactName: $event })" /></label>
                <label class="field"><span>Teléfono</span>
                  <input name="phone" maxlength="50" [ngModel]="form().phone" (ngModelChange)="patch({ phone: $event })" /></label>
                <label class="field"><span>Correo</span>
                  <input name="email" type="email" maxlength="200" [ngModel]="form().email" (ngModelChange)="patch({ email: $event })" /></label>
                <label class="field"><span>Moneda habitual</span>
                  <select name="currency" [ngModel]="form().defaultCurrency" (ngModelChange)="patch({ defaultCurrency: $event })">
                    @for (currency of currencies; track currency) { <option [value]="currency">{{ currency }}</option> }
                  </select></label>
                <label class="field"><span>Días de crédito</span>
                  <input name="creditDays" type="number" min="0" max="365" [ngModel]="form().creditDays" (ngModelChange)="patch({ creditDays: +$event })" /></label>
                <label class="field"><span>Límite de crédito (MXN)</span>
                  <input name="creditLimit" type="number" min="0" step="0.01" [ngModel]="form().creditLimit" (ngModelChange)="patch({ creditLimit: +$event })" /></label>
                <label class="field"><span>Banco</span>
                  <input name="bank" maxlength="100" [ngModel]="form().bankName" (ngModelChange)="patch({ bankName: $event })" /></label>
                <label class="field"><span>{{ form().isForeign ? 'Cuenta (IBAN/ABA)' : 'CLABE' }}</span>
                  <input name="bankAccount" maxlength="34" autocomplete="off" [ngModel]="form().bankAccount" (ngModelChange)="patch({ bankAccount: $event })"
                    [placeholder]="detail()?.maskedBankAccount ?? (form().isForeign ? '' : '18 dígitos')" /></label>
                <label class="field"><span>Categoría</span>
                  <input name="category" maxlength="100" placeholder="Materiales, fletes…" [ngModel]="form().category" (ngModelChange)="patch({ category: $event })" /></label>
                <label class="field field--wide"><span>Notas</span>
                  <input name="notes" maxlength="1000" [ngModel]="form().notes" (ngModelChange)="patch({ notes: $event })" /></label>
              </div>
              @if (detail()?.maskedBankAccount) {
                <small class="muted">Cuenta registrada {{ detail()?.maskedBankAccount }}: déjala vacía para conservarla.</small>
              }
              @if (detail(); as current) {
                <p class="muted">Límite registrado: {{ current.creditLimit | currency: 'MXN' }}</p>
              }
            </fieldset>

            @if (canEdit) {
              @if (deactivateReason() !== null) {
                <div class="supplier-form__deactivate" role="group" aria-label="Dar de baja">
                  <label class="field field--grow"><span>Motivo de la baja</span>
                    <input name="deactivateReason" maxlength="500" [ngModel]="deactivateReason()" (ngModelChange)="deactivateReason.set($event)" /></label>
                  <button type="button" class="btn btn--ghost" (click)="deactivateReason.set(null)">Volver</button>
                  <button type="button" class="btn btn--danger" (click)="confirmDeactivate()" [disabled]="busy()">Confirmar baja</button>
                </div>
              } @else {
                <div class="supplier-form__buttons">
                  <button type="submit" class="btn btn--primary" [disabled]="busy()" [attr.aria-busy]="busy()">Guardar</button>
                  @if (detail(); as current) {
                    @if (current.isActive) {
                      <button type="button" class="btn btn--danger" (click)="deactivateReason.set('')" [disabled]="busy()">Dar de baja</button>
                    } @else {
                      <button type="button" class="btn" (click)="activate()" [disabled]="busy()">Reactivar</button>
                    }
                  }
                </div>
              }
            }
          </form>
        }
      </div>
    </section>
  `,
  styles: `
    .suppliers { display: grid; gap: 1rem; }
    .suppliers__toolbar { display: flex; flex-wrap: wrap; gap: .75rem; align-items: end; }
    .suppliers__layout { display: grid; gap: 1rem; }
    @media (min-width: 1100px) { .suppliers__layout--detail { grid-template-columns: minmax(0, 1fr) minmax(0, 1.2fr); } }
    .supplier-form { display: grid; gap: .75rem; align-content: start; }
    .supplier-form__header { display: flex; justify-content: space-between; align-items: center; }
    .supplier-form fieldset { border: 0; padding: 0; margin: 0; display: grid; gap: .5rem; }
    .supplier-form__grid { display: grid; gap: .75rem; grid-template-columns: repeat(auto-fill, minmax(180px, 1fr)); }
    .field--wide { grid-column: span 2; }
    .supplier-form__buttons, .supplier-form__deactivate { display: flex; flex-wrap: wrap; gap: .5rem; align-items: end; }
    .checkbox { display: flex; gap: .4rem; align-items: center; }
  `,
})
export class SuppliersPanel implements OnInit {
  private readonly role = inject(Auth).getRole();
  readonly canEdit = canWrite(this.role, SUPPLIER_WRITE_ROLES);
  readonly canSeeDetail = hasAnyRole(this.role, SUPPLIER_DETAIL_ROLES);
  readonly currencies = CURRENCIES;

  private readonly api = inject(SuppliersService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly suppliers = signal<SupplierSummary[]>([]);
  readonly loading = signal(false);
  readonly busy = signal(false);
  readonly search = signal('');
  readonly includeInactive = signal(false);

  readonly selectedId = signal<number | null>(null);
  readonly detail = signal<SupplierDetail | null>(null);
  /** null = formulario cerrado. */
  readonly editing = signal<SupplierForm | null>(null);
  readonly deactivateReason = signal<string | null>(null);
  readonly form = computed(() => this.editing() ?? emptyForm());

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.api.getAll(this.search(), this.includeInactive()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => {
        this.suppliers.set(list);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.notifyError(error);
      },
    });
  }

  startCreate(): void {
    this.selectedId.set(null);
    this.detail.set(null);
    this.deactivateReason.set(null);
    this.editing.set(emptyForm());
  }

  open(supplier: SupplierSummary): void {
    if (!this.canSeeDetail) return;
    this.selectedId.set(supplier.id);
    this.deactivateReason.set(null);
    this.api.getById(supplier.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (detail) => this.show(detail),
      error: (error: unknown) => this.notifyError(error),
    });
  }

  close(): void {
    this.selectedId.set(null);
    this.detail.set(null);
    this.editing.set(null);
    this.deactivateReason.set(null);
  }

  patch(change: Partial<SupplierForm>): void {
    this.editing.update((current) => ({ ...(current ?? emptyForm()), ...change }));
  }

  /** Validación previa (la API vuelve a validar todo). */
  validate(form: SupplierForm): string | null {
    if (form.supplierCode.trim().length < 2) return 'Captura la clave del proveedor.';
    if (form.legalName.trim().length < 3) return 'Captura la razón social.';
    const taxId = form.taxId.trim().toUpperCase().replace(/\s/g, '');
    if (!form.isForeign && !RFC.test(taxId)) return 'El RFC no tiene un formato válido.';
    if (form.isForeign && (form.country.trim().length !== 2 || form.country.trim().toUpperCase() === 'MX')) {
      return 'Indica el país del proveedor extranjero (ISO de 2 letras).';
    }
    const account = form.bankAccount.trim().replace(/\s/g, '');
    if (account && !form.isForeign && !isValidClabe(account)) return 'La CLABE no es válida (18 dígitos con dígito verificador).';
    return null;
  }

  save(): void {
    const form = this.editing();
    if (!form) return;
    const problem = this.validate(form);
    if (problem) {
      this.toasts.warning(problem);
      return;
    }

    const request = this.toRequest(form);
    const id = this.selectedId();
    this.run(id ? this.api.update(id, request) : this.api.create(request), id ? 'Proveedor actualizado.' : 'Proveedor dado de alta.');
  }

  confirmDeactivate(): void {
    const id = this.selectedId();
    const reason = this.deactivateReason()?.trim() ?? '';
    if (!id) return;
    if (reason.length < 5) {
      this.toasts.warning('Indica el motivo de la baja (al menos 5 caracteres).');
      return;
    }
    this.run(this.api.deactivate(id, reason), 'Proveedor dado de baja.');
  }

  activate(): void {
    const id = this.selectedId();
    if (id) this.run(this.api.activate(id), 'Proveedor reactivado.');
  }

  private toRequest(form: SupplierForm): UpsertSupplierRequest {
    const text = (value: string) => (value.trim() ? value.trim() : null);
    return {
      supplierCode: form.supplierCode.trim(),
      legalName: form.legalName.trim(),
      tradeName: text(form.tradeName),
      taxId: form.taxId.trim(),
      isForeign: form.isForeign,
      country: form.isForeign ? text(form.country) : 'MX',
      fiscalRegime: form.isForeign ? null : text(form.fiscalRegime),
      postalCode: form.isForeign ? null : text(form.postalCode),
      address: text(form.address),
      contactName: text(form.contactName),
      phone: text(form.phone),
      email: text(form.email),
      defaultCurrency: form.defaultCurrency,
      creditDays: Number(form.creditDays) || 0,
      creditLimit: Number(form.creditLimit) || 0,
      bankName: text(form.bankName),
      bankAccount: text(form.bankAccount.replace(/\s/g, '')),
      category: text(form.category),
      notes: text(form.notes),
    };
  }

  private show(detail: SupplierDetail): void {
    this.detail.set(detail);
    this.selectedId.set(detail.id);
    this.editing.set({
      supplierCode: detail.supplierCode, legalName: detail.legalName, tradeName: detail.tradeName ?? '', taxId: detail.taxId,
      isForeign: detail.isForeign, country: detail.country, fiscalRegime: detail.fiscalRegime ?? '', postalCode: detail.postalCode ?? '',
      address: detail.address ?? '', contactName: detail.contactName, phone: detail.phone, email: detail.email,
      defaultCurrency: detail.defaultCurrency, creditDays: detail.creditDays, creditLimit: detail.creditLimit,
      bankName: detail.bankName ?? '', bankAccount: '', category: detail.category ?? '', notes: detail.notes ?? '',
    });
  }

  private run(request: Observable<SupplierDetail>, success: string): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (detail) => {
        this.busy.set(false);
        this.deactivateReason.set(null);
        this.toasts.success(success);
        this.show(detail);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.notifyError(error);
      },
    });
  }

  /** 5xx, sin conexión, 401 y 429 ya los avisa el interceptor. */
  private notifyError(error: unknown): void {
    const appError = toAppError(error);
    if (appError.status >= 500 || appError.status === 0 || appError.status === 401 || appError.status === 429) return;
    this.toasts.error(appError.message);
  }
}
