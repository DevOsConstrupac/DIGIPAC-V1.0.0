export interface LoginRequest { username: string; password: string; }
export interface LoginResponse {
  accessToken: string;
  tokenType: string;
  expiresAtUtc: string;
  username: string;
  role: string;
}

export interface CurrentUser {
  username: string;
  role: string;
  warehouseId: number | null;
  warehouseName: string | null;
  isGlobal: boolean;
  isUnassigned: boolean;
}

export interface PasswordResetRequest { identifier: string; }
export interface PasswordResetAccepted { message: string; }
export interface PasswordResetTokenInfo { username: string; expiresAtUtc: string; }
export interface PasswordResetConfirm { token: string; newPassword: string; }
export interface PasswordResetLink { username: string; link: string; expiresAtUtc: string; }

/** Mismas reglas que PasswordResetService. */
export const PASSWORD_MIN_LENGTH = 12;
export const PASSWORD_MAX_LENGTH = 128;
