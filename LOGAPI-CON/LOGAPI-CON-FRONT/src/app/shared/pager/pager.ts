import { DecimalPipe } from '@angular/common';
import { Component, computed, input, model } from '@angular/core';

export const PAGE_SIZES: readonly number[] = [25, 50, 100, 200];
export const DEFAULT_PAGE_SIZE = 50;

/** Total de páginas (mínimo 1). */
export function pageCount(total: number, size: number): number {
  return Math.max(1, Math.ceil(Math.max(0, total) / Math.max(1, size)));
}

/** Página dentro de rango [1, páginas]. */
export function clampPage(page: number, total: number, size: number): number {
  return Math.min(Math.max(1, Math.floor(page) || 1), pageCount(total, size));
}

/** Solo los elementos de la página: el DOM nunca recibe el catálogo completo. */
export function paginate<T>(items: readonly T[], page: number, size: number): T[] {
  const current = clampPage(page, items.length, size);
  return items.slice((current - 1) * size, current * size);
}

/**
 * Números visibles alrededor de la página actual, con 1 y la última siempre presentes;
 * `null` marca un salto («…»). Ej. página 7 de 20 → [1, null, 5, 6, 7, 8, 9, null, 20].
 */
export function pageWindow(page: number, pages: number, radius = 2): (number | null)[] {
  const result: (number | null)[] = [];
  const start = Math.max(2, page - radius);
  const end = Math.min(pages - 1, page + radius);
  result.push(1);
  if (start > 2) result.push(null);
  for (let value = start; value <= end; value++) result.push(value);
  if (end < pages - 1) result.push(null);
  if (pages > 1) result.push(pages);
  return result;
}

/**
 * Paginador reutilizable: primera/anterior/números/siguiente/última, salto directo y tamaño de página.
 * `page` y `pageSize` son `model()`: el padre los enlaza con `[(page)]` y `[(pageSize)]`.
 */
@Component({
  selector: 'app-pager',
  imports: [DecimalPipe],
  template: `
    <nav class="pager" [attr.aria-label]="label()">
      <span class="pager__range" aria-live="polite">
        @if (total() > 0) {
          {{ from() | number }}–{{ to() | number }} de {{ total() | number }}
        } @else {
          Sin resultados
        }
      </span>

      <div class="pager__pages">
        <button type="button" class="pager__btn" (click)="go(1)" [disabled]="current() === 1" aria-label="Primera página">«</button>
        <button type="button" class="pager__btn" (click)="go(current() - 1)" [disabled]="current() === 1" aria-label="Página anterior">‹</button>
        @for (item of windowPages(); track $index) {
          @if (item === null) {
            <span class="pager__gap" aria-hidden="true">…</span>
          } @else {
            <button type="button" class="pager__btn" [class.pager__btn--on]="item === current()"
              [attr.aria-current]="item === current() ? 'page' : null" (click)="go(item)">{{ item }}</button>
          }
        }
        <button type="button" class="pager__btn" (click)="go(current() + 1)" [disabled]="current() === pages()" aria-label="Página siguiente">›</button>
        <button type="button" class="pager__btn" (click)="go(pages())" [disabled]="current() === pages()" aria-label="Última página">»</button>
      </div>

      <label class="pager__field">
        Ir a
        <input type="number" min="1" [max]="pages()" [value]="current()"
          (keydown.enter)="go($any($event.target).valueAsNumber)" (change)="go($any($event.target).valueAsNumber)" />
      </label>
      <label class="pager__field">
        Por página
        <select (change)="resize($any($event.target).value)">
          @for (size of sizes(); track size) {
            <option [value]="size" [selected]="size === pageSize()">{{ size }}</option>
          }
        </select>
      </label>
    </nav>
  `,
  styles: `
    :host { display: block; }
    .pager { display: flex; flex-wrap: wrap; align-items: center; gap: 10px 16px; padding: 12px 0; color: var(--text-subtle); font-size: 0.85rem; }
    .pager__range { margin-right: auto; font-variant-numeric: tabular-nums; }
    .pager__pages { display: flex; flex-wrap: wrap; gap: 4px; }
    .pager__btn {
      min-width: 34px; height: 34px; padding: 0 8px; border: 1px solid var(--border); border-radius: var(--radius-sm);
      color: var(--text-muted); background: var(--surface); font: inherit; font-variant-numeric: tabular-nums; cursor: pointer;
      transition: border-color 0.2s ease, background-color 0.2s ease, color 0.2s ease;
    }
    .pager__btn:hover:not(:disabled) { border-color: var(--border-strong); color: var(--text); }
    .pager__btn:focus-visible { outline: 2px solid var(--focus); outline-offset: 2px; }
    .pager__btn:disabled { opacity: 0.45; cursor: default; }
    .pager__btn--on { border-color: var(--accent); color: var(--text); background: var(--accent-bg); font-weight: 600; }
    .pager__gap { align-self: center; padding: 0 4px; }
    .pager__field { display: inline-flex; align-items: center; gap: 6px; }
    .pager__field input { width: 64px; }
    @media (prefers-reduced-motion: reduce) { .pager__btn { transition: none; } }
  `,
})
export class Pager {
  readonly total = input.required<number>();
  readonly page = model(1);
  readonly pageSize = model(DEFAULT_PAGE_SIZE);
  readonly sizes = input<readonly number[]>(PAGE_SIZES);
  readonly label = input('Paginación');

  readonly pages = computed(() => pageCount(this.total(), this.pageSize()));
  readonly current = computed(() => clampPage(this.page(), this.total(), this.pageSize()));
  readonly from = computed(() => (this.current() - 1) * this.pageSize() + 1);
  readonly to = computed(() => Math.min(this.total(), this.current() * this.pageSize()));
  readonly windowPages = computed(() => pageWindow(this.current(), this.pages()));

  go(page: number): void {
    if (!Number.isFinite(page)) return;
    this.page.set(clampPage(page, this.total(), this.pageSize()));
  }

  /** Cambiar el tamaño conserva el primer elemento visible. */
  resize(value: string): void {
    const size = Number(value);
    if (!size || size === this.pageSize()) return;
    const firstIndex = (this.current() - 1) * this.pageSize();
    this.pageSize.set(size);
    this.page.set(clampPage(Math.floor(firstIndex / size) + 1, this.total(), size));
  }
}
