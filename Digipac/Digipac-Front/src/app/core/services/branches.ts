import { HttpClient, HttpInterceptorFn } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { isOneOf } from '../security/access';
import { Auth } from './auth';

export interface Branch {
  id: number; code: string; name: string; address: string; city: string | null; state: string | null; postalCode: string | null;
  latitude: number | null; longitude: number | null; invoiceSerie: string | null; mainWarehouseId: number | null; mainWarehouseName: string | null;
  isActive: boolean; assignedUsers: number; stockItems: number; salesToday: number; openCashCuts: number;
  /** Prefijo de folios: MER-VENTA-000123. */
  folioPrefix?: string | null;
}

export interface SaveBranchRequest {
  code: string; name: string; address: string; city: string | null; state: string | null; postalCode: string | null;
  latitude: number | null; longitude: number | null; invoiceSerie: string; mainWarehouseId: number | null; createMainWarehouse: boolean; isActive: boolean;
  /** Vacío: se conserva el actual o se sugiere uno a partir de la clave. */
  folioPrefix?: string | null;
}

export interface BranchContextOption { id: number; code: string; name: string; operatingWarehouseId: number; isActive: boolean; }
export interface BranchContextResponse { canSwitch: boolean; currentBranchId: number | null; branches: BranchContextOption[]; }

/** Mismo nombre que UserScope.ContextHeader en la API. */
export const BRANCH_CONTEXT_HEADER = 'X-Branch-Context';

/** Roles con alcance global (AppRoles.GlobalScope): los únicos que pueden elegir sucursal de trabajo. */
export const GLOBAL_SCOPE_ROLES: readonly string[] = ['IT', 'Administrator', 'Direction', 'Accounting'];

const STORAGE_KEY = 'digipac.branchContext';

function readStored(): BranchContextOption | null {
  try {
    const raw = sessionStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as BranchContextOption) : null;
  } catch {
    return null;
  }
}

/** Sucursal de trabajo elegida por un rol global; vive en la sesión del navegador y se borra al cerrar sesión. */
@Injectable({ providedIn: 'root' })
export class BranchContext {
  private readonly auth = inject(Auth);
  readonly current = signal<BranchContextOption | null>(readStored());

  canSwitch(): boolean {
    return isOneOf(this.auth.getRole(), GLOBAL_SCOPE_ROLES);
  }

  select(branch: BranchContextOption | null): void {
    this.current.set(branch);
    try {
      if (branch) sessionStorage.setItem(STORAGE_KEY, JSON.stringify(branch));
      else sessionStorage.removeItem(STORAGE_KEY);
    } catch {
      /* sin almacenamiento: el contexto dura lo que la pestaña */
    }
  }

  /** Encabezado a enviar (solo roles globales con sucursal elegida). */
  header(): string | null {
    const branch = this.current();
    return branch && this.canSwitch() ? String(branch.id) : null;
  }

  static clear(): void {
    try {
      sessionStorage.removeItem(STORAGE_KEY);
    } catch {
      /* nada que limpiar */
    }
  }
}

@Injectable({ providedIn: 'root' })
export class BranchesService {
  private readonly http = inject(HttpClient);
  private readonly api = `${environment.apiBaseUrl}/branches`;

  list(includeInactive = true): Observable<Branch[]> { return this.http.get<Branch[]>(this.api, { params: { includeInactive } }); }
  context(): Observable<BranchContextResponse> { return this.http.get<BranchContextResponse>(`${this.api}/context`); }
  save(request: SaveBranchRequest, id: number | null): Observable<Branch> {
    return id === null ? this.http.post<Branch>(this.api, request) : this.http.put<Branch>(`${this.api}/${id}`, request);
  }
}

/** Envía la sucursal de trabajo a la API: los módulos operativos filtran y validan contra ella. */
export const branchContextInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith(environment.apiBaseUrl) || request.headers.has(BRANCH_CONTEXT_HEADER)) return next(request);
  const header = inject(BranchContext).header();
  return next(header ? request.clone({ setHeaders: { [BRANCH_CONTEXT_HEADER]: header } }) : request);
};
