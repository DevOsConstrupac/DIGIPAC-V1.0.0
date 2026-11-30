import { Component, inject } from '@angular/core';
import { canWrite, DEPARTMENT_ADMIN_ROLES, SUPPLY_FULFILL_ROLES } from '../../core/security/access';
import { Auth } from '../../core/services/auth';
import { DepartmentSuppliesPanel } from '../inventory/panels/department-supplies-panel';

/**
 * «Mis insumos»: el encargado de un departamento (de cualquier rol) ve los insumos de su área, registra consumos, ajusta
 * niveles y pide resurtido. La API solo le devuelve los departamentos a su cargo.
 */
@Component({
  selector: 'app-my-supplies-page',
  imports: [DepartmentSuppliesPanel],
  template: `
<main class="page">
  <header class="page__header">
    <h1>Mis insumos</h1>
    <p class="muted">Insumos de oficina de los departamentos a tu cargo: qué hace falta, qué está por agotarse y tus solicitudes de resurtido.</p>
  </header>
  <app-department-supplies-panel [canAdmin]="canAdmin" [canFulfill]="canFulfill" [currentUsername]="username" />
</main>`,
  styles: `.page { display: grid; gap: 16px; padding: 16px; } .page__header h1 { margin: 0; }`,
})
export class MySuppliesPage {
  private readonly auth = inject(Auth);
  readonly canAdmin = canWrite(this.auth.getRole(), DEPARTMENT_ADMIN_ROLES);
  readonly canFulfill = canWrite(this.auth.getRole(), SUPPLY_FULFILL_ROLES);
  readonly username = this.auth.getSession()?.username ?? null;
}
