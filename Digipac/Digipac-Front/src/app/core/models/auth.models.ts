import { SessionPolicy, TimeClockClientPolicy } from './time-clock.model';

export interface LoginRequest { username: string; password: string; }
export interface LoginResponse {
  accessToken: string;
  tokenType: string;
  expiresAtUtc: string;
  username: string;
  role: string;
  /** Política de renovación y límite de jornada (API 1.2.0+; ausente en sesiones de versiones anteriores). */
  session?: SessionPolicy | null;
  timeClock?: TimeClockClientPolicy | null;
}

export type LogoutReason = 'Logout' | 'Idle' | 'Limit';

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
