import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { errorMessage } from '../../../../core/errors/app-error';
import { PasswordResetLink } from '../../../../core/models/auth.models';
import { CreateUserRequest, UserCapabilities, UserDepartmentOption, UserResponse } from '../../../../core/models/users.model';
import { roleLabel } from '../../../../core/security/access';
import { Auth } from '../../../../core/services/auth';
import { ToastService } from '../../../../core/services/toast';
import { UsersService } from '../../../../core/services/users';
import { WarehousesService } from '../../../../core/services/warehouses';
import { WarehouseSummary } from '../../../../core/models/warehouses.model';
import { OVERSIGHT_ROLES } from '../../../../core/security/access';
import { UtcDatePipe } from '../../../../shared/utc-date.pipe';

const NO_CAPABILITIES: UserCapabilities = {
  canCreate: false,
  canChangeRoles: false,
  canChangeStatus: false,
  canIssuePasswordReset: false,
  assignableRoles: [],
};

@Component({
  selector: 'app-users-page',
  imports: [FormsModule, RouterLink, UtcDatePipe],
  templateUrl: './users-page.html',
  styleUrl: './users-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersPage implements OnInit {
  private readonly usersService = inject(UsersService);
  private readonly toasts = inject(ToastService);
  private readonly warehousesService = inject(WarehousesService);
  private readonly me = inject(Auth).getSession()?.username ?? null;

  readonly roleLabel = roleLabel;
  readonly users = signal<UserResponse[]>([]);
  readonly caps = signal<UserCapabilities>(NO_CAPABILITIES);
  readonly loading = signal(false);
  readonly creating = signal(false);
  readonly error = signal<string | null>(null);

  readonly editingEmailId = signal<string | null>(null);
  readonly emailDraft = signal('');
  readonly busyId = signal<string | null>(null);
  readonly resetLink = signal<PasswordResetLink | null>(null);

  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly departments = signal<UserDepartmentOption[]>([]);
  readonly assignable = computed(() => new Set(this.caps().assignableRoles));

  username = '';
  password = '';
  email = '';
  role = 'Logistics';
  warehouseId: number | null = null;

  ngOnInit(): void {
    this.usersService.getCapabilities().subscribe({
      next: (caps) => {
        this.caps.set(caps);
        if (caps.assignableRoles.length > 0 && !caps.assignableRoles.includes(this.role)) {
          this.role = caps.assignableRoles[0];
        }
      },
      error: () => this.caps.set(NO_CAPABILITIES),
    });
    this.warehousesService.getAll().subscribe({ next: (list) => this.warehouses.set(list), error: () => this.warehouses.set([]) });
    this.usersService.departments().subscribe({ next: (list) => this.departments.set(list), error: () => this.departments.set([]) });
    this.loadUsers();
  }

  needsWarehouse(role: string): boolean {
    return !OVERSIGHT_ROLES.includes(role);
  }

  warehouseName(id: number | null): string {
    return id === null ? '' : this.warehouses().find((item) => item.id === id)?.name ?? `Almacén ${id}`;
  }

  changeWarehouse(user: UserResponse, value: string): void {
    const warehouseId = value === '' ? null : Number(value);
    this.busyId.set(user.id);
    this.usersService.updateWarehouse(user.id, warehouseId).subscribe({
      next: (updated) => this.done(updated, `Sucursal de ${updated.username} actualizada.`),
      error: (error: unknown) => {
        this.fail(error);
        this.loadUsers();
      },
    });
  }

  /** Departamentos activos de la sucursal del usuario (todos si es global) y el que ya tenga asignado. */
  departmentsFor(user: UserResponse): UserDepartmentOption[] {
    return this.departments().filter((item) =>
      item.id === user.departmentId || (item.isActive && (user.warehouseId === null || item.warehouseId === user.warehouseId)));
  }

  departmentName(id: number | null | undefined): string {
    return this.departments().find((item) => item.id === id)?.name ?? '';
  }

  changeDepartment(user: UserResponse, value: string): void {
    const departmentId = value === '' ? null : Number(value);
    this.busyId.set(user.id);
    this.usersService.updateDepartment(user.id, departmentId).subscribe({
      next: (updated) => this.done(updated, `Área de ${updated.username} actualizada.`),
      error: (error: unknown) => {
        this.fail(error);
        this.loadUsers();
      },
    });
  }

  isSelf(user: UserResponse): boolean {
    return user.username === this.me;
  }

  /** Misma regla que RoleHierarchy.cs. */
  canManage(user: UserResponse): boolean {
    return !this.isSelf(user) && this.assignable().has(user.role);
  }

  loadUsers(): void {
    this.loading.set(true);
    this.error.set(null);
    this.usersService.getAll().subscribe({
      next: (users) => {
        this.users.set(users);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.error.set(errorMessage(error));
      },
    });
  }

  createUser(): void {
    const request: CreateUserRequest = {
      username: this.username.trim(),
      password: this.password,
      role: this.role,
      email: this.email.trim() || null,
      warehouseId: this.warehouseId,
    };

    if (request.username.length < 3 || request.password.length < 12 || !request.role) {
      this.error.set('Usuario (mínimo 3 caracteres), contraseña (mínimo 12) y rol son obligatorios.');
      return;
    }

    if (this.needsWarehouse(request.role) && request.warehouseId === null) {
      this.error.set('Asigna un almacén o sucursal: los roles operativos solo trabajan con la suya.');
      return;
    }

    this.error.set(null);
    this.creating.set(true);
    this.usersService.create(request).subscribe({
      next: (user) => {
        this.users.update((list) => [...list, user].sort((a, b) => a.username.localeCompare(b.username)));
        this.username = '';
        this.password = '';
        this.email = '';
        this.creating.set(false);
        this.toasts.success(`Usuario ${user.username} creado.`);
      },
      error: (error: unknown) => {
        this.creating.set(false);
        this.toasts.error(errorMessage(error));
      },
    });
  }

  changeRole(user: UserResponse, role: string): void {
    if (!role || role === user.role) return;
    this.busyId.set(user.id);
    this.usersService.updateRole(user.id, { role }).subscribe({
      next: (updated) => this.done(updated, `Rol de ${updated.username} actualizado.`),
      error: (error: unknown) => {
        this.busyId.set(null);
        this.toasts.error(errorMessage(error));
        this.loadUsers();
      },
    });
  }

  toggleStatus(user: UserResponse): void {
    this.busyId.set(user.id);
    this.usersService.updateStatus(user.id, { isActive: !user.isActive }).subscribe({
      next: (updated) => this.done(updated, `${updated.username} ${updated.isActive ? 'activado' : 'desactivado'}.`),
      error: (error: unknown) => this.fail(error),
    });
  }

  startEmail(user: UserResponse): void {
    this.editingEmailId.set(user.id);
    this.emailDraft.set(user.email ?? '');
  }

  saveEmail(user: UserResponse): void {
    this.busyId.set(user.id);
    this.usersService.updateEmail(user.id, this.emailDraft().trim() || null).subscribe({
      next: (updated) => {
        this.editingEmailId.set(null);
        this.done(updated, `Correo de ${updated.username} actualizado.`);
      },
      error: (error: unknown) => this.fail(error),
    });
  }

  issueResetLink(user: UserResponse): void {
    this.busyId.set(user.id);
    this.usersService.issuePasswordResetLink(user.id).subscribe({
      next: (link) => {
        this.busyId.set(null);
        this.resetLink.set(link);
      },
      error: (error: unknown) => this.fail(error),
    });
  }

  async copyLink(link: string): Promise<void> {
    try {
      await navigator.clipboard.writeText(link);
      this.toasts.success('Enlace copiado. Entrégalo en persona: vence en 30 minutos y solo sirve una vez.');
    } catch {
      this.toasts.error('No se pudo copiar automáticamente; selecciona el enlace y cópialo.');
    }
  }

  private done(updated: UserResponse, message: string): void {
    this.users.update((list) => list.map((user) => (user.id === updated.id ? updated : user)));
    this.busyId.set(null);
    this.toasts.success(message);
  }

  private fail(error: unknown): void {
    this.busyId.set(null);
    this.toasts.error(errorMessage(error));
  }
}
