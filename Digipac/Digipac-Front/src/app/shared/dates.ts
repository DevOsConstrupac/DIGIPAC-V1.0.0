/** Día LOCAL en YYYY-MM-DD. No usar new Date().toISOString(): en UTC-6 da el día siguiente después de las 18:00. */
export function localDateIso(date: Date = new Date()): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}
