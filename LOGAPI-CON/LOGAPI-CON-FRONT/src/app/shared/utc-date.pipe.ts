import { formatDate } from '@angular/common';
import { LOCALE_ID, Pipe, PipeTransform, inject } from '@angular/core';
import { normalizeUtc } from './time-ago';

/**
 * Formatea un INSTANTE guardado en UTC (createdAtUtc, uploadedAtUtc, changedAt…) en la hora local
 * del navegador. Si la API lo envía sin zona ("2026-11-07T22:00:00"), se interpreta como UTC en lugar
 * de hora local, que es lo que haría el pipe `date` y mostraría horas corridas 6 h.
 *
 * Para días de calendario (scheduledDate, routeDate, rescheduledDate) se sigue usando `date`.
 */
@Pipe({ name: 'utcDate', standalone: true })
export class UtcDatePipe implements PipeTransform {
  private readonly locale = inject(LOCALE_ID);

  transform(value: string | Date | null | undefined, format = 'dd/MM/yyyy HH:mm'): string {
    if (!value) {
      return '';
    }

    const date = value instanceof Date ? value : new Date(normalizeUtc(value));
    return Number.isNaN(date.getTime()) ? '' : formatDate(date, format, this.locale);
  }
}
