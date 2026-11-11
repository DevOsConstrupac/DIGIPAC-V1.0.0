export interface LoginRequest { username: string; password: string; }
export interface LoginResponse {
  accessToken: string;
  tokenType: string;
  expiresAtUtc: string;
  username: string;
  role: string;
}

/** GET /api/Auth/me: identidad y alcance por sucursal. */
export interface CurrentUser {
  username: string;
  role: string;
  warehouseId: number | null;
  warehouseName: string | null;
  isGlobal: boolean;
  isUnassigned: boolean;
}

/** "Olvidé mi contraseña": usuario o correo registrado. */
export interface PasswordResetRequest { identifier: string; }
/** El backend responde lo mismo exista o no la cuenta. */
export interface PasswordResetAccepted { message: string; }
export interface PasswordResetTokenInfo { username: string; expiresAtUtc: string; }
export interface PasswordResetConfirm { token: string; newPassword: string; }
/** Enlace que IT/Dirección entrega en persona (cuentas sin correo). */
export interface PasswordResetLink { username: string; link: string; expiresAtUtc: string; }

/** Mismas reglas que valida el backend (PasswordResetService). */
export const PASSWORD_MIN_LENGTH = 12;
export const PASSWORD_MAX_LENGTH = 128;
