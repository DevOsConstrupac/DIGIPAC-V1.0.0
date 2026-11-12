/** Lógica pura (sin DOM ni Chart.js) para poder probarla. */

export type ThemeMode = 'light' | 'dark';

const BLUE_RAMP = ['#cde2fb', '#9ec5f4', '#6da7ec', '#3987e5', '#256abf', '#184f95', '#104281'];

export const SERIES_COLOR: Record<ThemeMode, string> = { light: '#2a78d6', dark: '#3987e5' };

export const WEEKDAYS = ['Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb', 'Dom'] as const;

export interface HeatCell {
  day: number;
  hour: number;
  amount: number;
  orders: number;
  color: string | null;
  ink: 'dark' | 'light';
}

/** La intensidad usa la raíz cuadrada del monto relativo para que una hora pico no aplaste al resto. */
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

export function peakSlot(amount: number[][]): { day: number; hour: number; amount: number } | null {
  let best: { day: number; hour: number; amount: number } | null = null;
  amount.forEach((row, day) =>
    row.forEach((value, hour) => {
      if (value > 0 && (!best || value > best.amount)) best = { day, hour, amount: value };
    }),
  );
  return best;
}

/** "2026-11-08" (día local del navegador). */
export function isoDay(date: Date): string {
  const pad = (value: number) => String(value).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

export function defaultRange(today = new Date()): { from: string; to: string } {
  const from = new Date(today);
  from.setDate(from.getDate() - 29);
  return { from: isoDay(from), to: isoDay(today) };
}
