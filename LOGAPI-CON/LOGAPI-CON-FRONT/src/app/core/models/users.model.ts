export interface UserResponse {
  id: string;
  username: string;
  role: string;
  isActive: boolean;
  /** Correo de recuperación de contraseña (opcional). */
  email: string | null;
  /** Almacén o sucursal con la que opera (null = vista global o pendiente de asignar). */
  warehouseId: number | null;
  createdAtUtc: string;
}

export interface CreateUserRequest {
  username: string;
  password: string;
  role: string;
  email?: string | null;
  warehouseId?: number | null;
}

export interface UpdateUserRoleRequest{
  role: string;
}

export interface UpdateUserStatusRequest {
  isActive: boolean;
}

/** Qué puede hacer el usuario actual en el módulo (GET /api/Users/capabilities). */
export interface UserCapabilities {
  canCreate: boolean;
  canChangeRoles: boolean;
  canChangeStatus: boolean;
  canIssuePasswordReset: boolean;
  assignableRoles: string[];
}
