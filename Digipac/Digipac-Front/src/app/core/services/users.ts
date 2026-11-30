import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import { PasswordResetLink } from '../models/auth.models';
import {
  CreateUserRequest,
  UserCapabilities,
  UserDepartmentOption,
  UpdateUserRoleRequest,
  UpdateUserStatusRequest,
  UserResponse,
} from '../models/users.model';

@Injectable({
  providedIn: 'root',
})
export class UsersService {
  private readonly http = inject(HttpClient);

  private readonly endpoint =
    `${environment.apiBaseUrl}/Users`;

  getAll(): Observable<UserResponse[]> {
    return this.http.get<UserResponse[]>(
      this.endpoint,
    );
  }

  create(
    request: CreateUserRequest,
  ): Observable<UserResponse> {
    return this.http.post<UserResponse>(
      this.endpoint,
      request,
    );
  }

  updateRole(
    id: string,
    request: UpdateUserRoleRequest,
  ): Observable<UserResponse> {
    return this.http.put<UserResponse>(
      `${this.endpoint}/${id}/role`,
      request,
    );
  }

  getCapabilities(): Observable<UserCapabilities> {
    return this.http.get<UserCapabilities>(`${this.endpoint}/capabilities`);
  }

  updateEmail(id: string, email: string | null): Observable<UserResponse> {
    return this.http.put<UserResponse>(`${this.endpoint}/${id}/email`, { email });
  }

  updateWarehouse(id: string, warehouseId: number | null): Observable<UserResponse> {
    return this.http.put<UserResponse>(`${this.endpoint}/${id}/warehouse`, { warehouseId });
  }

  departments(): Observable<UserDepartmentOption[]> {
    return this.http.get<UserDepartmentOption[]>(`${this.endpoint}/departments`);
  }

  updateDepartment(id: string, departmentId: number | null): Observable<UserResponse> {
    return this.http.put<UserResponse>(`${this.endpoint}/${id}/department`, { departmentId });
  }

  issuePasswordResetLink(id: string): Observable<PasswordResetLink> {
    return this.http.post<PasswordResetLink>(`${this.endpoint}/${id}/password-reset-link`, {});
  }

  updateStatus(
    id: string,
    request: UpdateUserStatusRequest,
  ): Observable<UserResponse> {
    return this.http.patch<UserResponse>(
      `${this.endpoint}/${id}/status`,
      request,
    );
  }
}
