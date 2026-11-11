/**
 * Lógica pura del dashboard de ventas (sin DOM ni Chart.js) para poder probarla.
 * Colores: paleta de referencia validada (azul secuencial, pasos 100→650) en claro y oscuro.
 */

export type ThemeMode = 'light' | 'dark';

/** Rampa secuencial azul (claro: de claro a oscuro). */
const BLUE_RAMP = ['#cde2fb', '#9ec5f4', '#6da7ec', '#3987e5', '#256abf', '#184f95', '#104281'];

/** Serie única (barras): azul de la paleta categórica, paso validado por modo. */
export const SERIES_COLOR: Record<ThemeMode, string> = { light: '#2a78d6', dark: '#3987e5' };

export const WEEKDAYS = ['Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb', 'Dom'] as const;

export interface HeatCell {
  day: number;
  hour: number;
  amount: number;
  orders: number;
  /** null = sin ventas (celda neutra). */
  color: string | null;
  /** Texto oscuro o claro según el fondo. */
  ink: 'dark' | 'light';
}

/**
 * Celdas del mapa de calor. La intensidad usa la raíz cuadrada del monto relativo, para que una hora
 * pico no aplaste al resto. En oscuro la rampa se invierte: más monto = más claro sobre fondo oscuro.
 */
export function heatCells(amount: number[][], orders: number[][], mode: ThemeMode): HeatCell[] {
  const max = Math.max(0, ...amount.flat());
  const ramp = mode === 'dark' ? [...BLUE_RAMP].reverse() : BLUE_RAMP;
  const cells: HeatCell[] = [];

  for (let day = 0; day < 7; day++) {
    for (let hour = 0; hour < 24; hour++) {
      const value = amount[day]?.[hour] ?? 0;
      if (value <= 0 || max <= 0) {
        cells.push({ day, hour, amount: 0, orders: orders[day]?.[hour] ?? 0, color: null, ink: mode === 'dark' ? 'light' : 'dark' });
        continue;
      }

      const step = Math.min(ramp.length - 1, Math.floor(Math.sqrt(value / max) * ramp.length));
      // Los primeros pasos de la rampa (lado de la superficie) llevan texto del mismo modo que la superficie.
      const nearSurface = step < 3;
      cells.push({
        day,
        hour,
        amount: value,
        orders: orders[day]?.[hour] ?? 0,
        color: ramp[step],
        ink: mode === 'dark' ? (nearSurface ? 'light' : 'dark') : nearSurface ? 'dark' : 'light',
      });
    }
  }

  return cells;
}

/** Hora pico (día y hora con más monto) para el resumen textual. */
export function peakSlot(amount: number[][]): { day: number; hour: number; amount: number } | null {
  let best: { day: number; hour: number; amount: number } | null = null;
  amount.forEach((row, day) =>
    row.forEach((value, hour) => {
      if (value > 0 && (!best || value > best.amount)) best = { day, hour, amount: value };
    }),
  );
  return best;
}

/** "2026-11-08" para los filtros (día local del navegador). */
export function isoDay(date: Date): string {
  const pad = (value: number) => String(value).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/** Rango por defecto: últimos 30 días incluyendo hoy. */
export function defaultRange(today = new Date()): { from: string; to: string } {
  const from = new Date(today);
  from.setDate(from.getDate() - 29);
  return { from: isoDay(from), to: isoDay(today) };
}
