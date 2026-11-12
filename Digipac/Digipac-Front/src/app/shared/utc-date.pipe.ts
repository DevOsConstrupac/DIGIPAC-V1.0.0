import { formatDate } from '@angular/common';
import { LOCALE_ID, Pipe, PipeTransform, inject } from '@angular/core';
import { normalizeUtc } from './time-ago';

/**
 * Para instantes UTC. Si la API los envía sin zona, se interpretan como UTC (el pipe date los correría 6 h).
 * Para días de calendario se sigue usando date.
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
