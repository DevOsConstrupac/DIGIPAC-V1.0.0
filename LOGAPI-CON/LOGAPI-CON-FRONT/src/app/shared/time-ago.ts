/** "hace 5 min", "hace 3 h", "hace 2 d" a partir de una fecha UTC ISO. */
export function timeAgo(isoDate: string | null | undefined, now = Date.now()): string {
  if (!isoDate) {
    return '—';
  }

  const value = new Date(normalizeUtc(isoDate)).getTime();
  if (Number.isNaN(value)) {
    return '—';
  }

  const minutes = Math.max(0, Math.round((now - value) / 60000));
  if (minutes < 1) return 'justo ahora';
  if (minutes < 60) return `hace ${minutes} min`;

  const hours = Math.round(minutes / 60);
  if (hours < 24) return `hace ${hours} h`;

  const days = Math.round(hours / 24);
  return `hace ${days} d`;
}

/** Horas transcurridas (para resaltar tareas atrasadas). */
export function hoursSince(isoDate: string | null | undefined, now = Date.now()): number {
  if (!isoDate) return 0;
  const value = new Date(normalizeUtc(isoDate)).getTime();
  return Number.isNaN(value) ? 0 : Math.max(0, (now - value) / 3600000);
}

/** El backend serializa DateTime UTC sin "Z"; sin ella el navegador lo tomaría como hora local. */
export function normalizeUtc(isoDate: string): string {
  return /([zZ]|[+-]\d{2}:\d{2})$/.test(isoDate) ? isoDate : `${isoDate}Z`;
}
