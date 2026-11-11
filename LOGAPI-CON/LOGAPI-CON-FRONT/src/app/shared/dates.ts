/**
 * Día de calendario LOCAL en formato YYYY-MM-DD (para <input type="date"> y fechas operativas).
 *
 * No usar `new Date().toISOString().slice(0, 10)`: toISOString convierte a UTC y en Mérida (UTC-6)
 * a partir de las 18:00 devuelve la fecha del día siguiente.
 */
export function localDateIso(date: Date = new Date()): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}
