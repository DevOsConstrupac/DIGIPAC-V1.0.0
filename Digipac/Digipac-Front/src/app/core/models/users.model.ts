export interface UserResponse {
  id: string;
  username: string;
  role: string;
  isActive: boolean;
  email: string | null;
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

export interface UserCapabilities {
  canCreate: boolean;
  canChangeRoles: boolean;
  canChangeStatus: boolean;
  canIssuePasswordReset: boolean;
  assignableRoles: string[];
}
