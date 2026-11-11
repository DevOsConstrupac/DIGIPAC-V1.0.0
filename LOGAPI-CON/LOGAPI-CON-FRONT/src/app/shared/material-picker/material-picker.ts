import { Component, ElementRef, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { LucideAngularModule, Check, ChevronsUpDown, LoaderCircle, Search, X } from 'lucide-angular';
import { Material } from '../../core/models/inventory.model';

let nextId = 0;

/** Normaliza para buscar sin importar mayúsculas ni acentos («Tubería» = «tuberia»). */
function fold(value: string | null | undefined): string {
  return (value ?? '').normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();
}

/**
 * Selector de materiales con búsqueda (combobox accesible).
 *
 * Sustituye al `<select>` nativo: un catálogo con claves y descripciones largas desbordaba la
 * tarjeta o se cortaba sin aviso. Aquí cada opción muestra la clave en monoespaciada, la
 * descripción truncada con «…» (texto completo en el `title`) y la unidad alineada a la derecha.
 *
 * - Modo local (por defecto): filtra la lista `materials` recibida.
 * - Modo remoto (`remote`): emite `search` con el término y muestra lo que el padre devuelva.
 */
@Component({
  selector: 'app-material-picker',
  imports: [LucideAngularModule],
  host: {
    class: 'tw:relative tw:block tw:min-w-0',
    '(focusout)': 'onFocusOut($event)',
  },
  template: `
    <div class="picker__control tw:flex tw:items-center tw:gap-2 tw:min-h-10 tw:px-3 tw:rounded-control tw:border tw:border-line-strong tw:bg-surface-2 tw:text-fg"
         [class.picker__control--open]="open()">
      <lucide-icon [img]="selected() && !open() ? icons.Check : icons.Search" [size]="16" class="tw:shrink-0 tw:text-fg-subtle" aria-hidden="true" />
      <input #box
             class="picker__input tw:flex-1 tw:min-w-0 tw:truncate"
             type="text"
             role="combobox"
             autocomplete="off"
             aria-autocomplete="list"
             [attr.aria-label]="ariaLabel()"
             [attr.aria-expanded]="open()"
             [attr.aria-controls]="listId"
             [attr.aria-activedescendant]="activeIndex() >= 0 ? optionId(activeIndex()) : null"
             [placeholder]="placeholder()"
             [title]="selected() ? labelOf(selected()!) : ''"
             [value]="open() ? query() : (selected() ? labelOf(selected()!) : '')"
             [disabled]="disabled()"
             (focus)="openList()"
             (click)="openList()"
             (input)="onInput(box.value)"
             (keydown)="onKey($event)" />
      @if (loading()) {
        <lucide-icon [img]="icons.LoaderCircle" [size]="16" class="tw:shrink-0 tw:animate-spin tw:text-fg-subtle" aria-hidden="true" />
      } @else if (value() !== null && !disabled() && clearable()) {
        <button type="button" class="picker__clear tw:inline-flex tw:shrink-0 tw:rounded tw:p-0.5 tw:text-fg-subtle tw:hover:text-fg tw:hover:bg-hover"
                aria-label="Quitar material seleccionado" (mousedown)="$event.preventDefault()" (click)="clear()">
          <lucide-icon [img]="icons.X" [size]="15" aria-hidden="true" />
        </button>
      } @else {
        <lucide-icon [img]="icons.ChevronsUpDown" [size]="15" class="tw:shrink-0 tw:text-fg-subtle" aria-hidden="true" />
      }
    </div>

    @if (open()) {
      <div class="picker__panel tw:absolute tw:left-0 tw:top-full tw:z-50 tw:mt-1.5 tw:overflow-hidden tw:rounded-card tw:border tw:border-line tw:bg-surface tw:shadow-pop">
        <ul [id]="listId" role="listbox" class="tw:m-0 tw:max-h-80 tw:list-none tw:overflow-y-auto tw:p-1" [attr.aria-label]="ariaLabel()">
          @for (m of results(); track m.id; let i = $index) {
            <li role="option"
                [id]="optionId(i)"
                [attr.aria-selected]="m.id === value()"
                class="picker__option tw:grid tw:cursor-pointer tw:items-center tw:gap-3 tw:rounded-md tw:px-2.5 tw:py-2"
                [class.picker__option--active]="i === activeIndex()"
                [title]="labelOf(m)"
                (mousedown)="$event.preventDefault()"
                (mouseenter)="activeIndex.set(i)"
                (click)="pick(m)">
              <span class="tw:max-w-44 tw:truncate tw:font-mono tw:text-xs tw:font-medium tw:text-accent">{{ m.sourceKey }}</span>
              <span class="tw:min-w-0 tw:truncate tw:text-left tw:text-[length:calc(13px*var(--font-scale,1))] tw:text-fg">{{ m.description }}</span>
              <span class="tw:flex tw:items-center tw:gap-2 tw:whitespace-nowrap tw:text-[length:calc(11px*var(--font-scale,1))] tw:font-medium tw:uppercase tw:tracking-wide tw:text-fg-subtle">
                {{ m.unitOfMeasure }}
                @if (m.id === value()) {
                  <lucide-icon [img]="icons.Check" [size]="14" class="tw:text-accent" aria-hidden="true" />
                }
              </span>
            </li>
          } @empty {
            <li class="tw:px-3 tw:py-6 tw:text-center tw:text-[length:calc(13px*var(--font-scale,1))] tw:text-fg-subtle" role="presentation">
              {{ loading() ? 'Buscando…' : emptyText() }}
            </li>
          }
        </ul>
        @if (truncated()) {
          <p class="tw:m-0 tw:border-t tw:border-line tw:bg-surface-2 tw:px-3 tw:py-2 tw:text-[length:calc(11px*var(--font-scale,1))] tw:text-fg-subtle">
            Se muestran {{ limit() }} coincidencias. Escribe más para afinar la búsqueda.
          </p>
        }
      </div>
    }
  `,
  styles: `
    .picker__control {
      transition: border-color 0.15s ease, box-shadow 0.15s ease;
    }
    .picker__control:focus-within,
    .picker__control--open {
      border-color: var(--focus);
      box-shadow: 0 0 0 3px var(--accent-bg);
    }
    /* El input hereda el aspecto del contenedor (anula los estilos de campo de cada pantalla). */
    .picker__input,
    .picker__input:focus-visible {
      min-height: 0 !important;
      height: 38px;
      padding: 0 !important;
      border: 0 !important;
      outline: 0 !important;
      color: inherit;
      background: transparent !important;
      font: inherit;
      font-size: calc(14px * var(--font-scale, 1));
      text-align: left;
      text-overflow: ellipsis;
      box-shadow: none !important;
    }
    .picker__input:disabled { cursor: not-allowed; opacity: 0.6; }
    .picker__clear { border: 0; background: transparent; cursor: pointer; }
    /* El panel puede ser más ancho que una columna estrecha del formulario, sin salir de pantalla. */
    .picker__panel {
      width: max(100%, 26rem);
      max-width: min(42rem, calc(100vw - 32px));
    }
    .picker__option {
      grid-template-columns: auto minmax(0, 1fr) auto;
    }
    /* Menú desplegable 100 % opaco aunque el buscador viva dentro de una tarjeta de vidrio. */
    .picker__panel { z-index: var(--z-dropdown) !important; background: var(--surface-overlay) !important; box-shadow: var(--elevation-3) !important; }
    .picker__option--active { background: var(--surface-hover); }
    .picker__option[aria-selected='true'] { background: var(--accent-bg); }
  `,
})
export class MaterialPicker {
  readonly icons = { Check, ChevronsUpDown, LoaderCircle, Search, X };

  readonly materials = input<readonly Material[]>([]);
  /** Id del material elegido (enlace bidireccional: `[(value)]`). */
  readonly value = model<number | null>(null);
  readonly placeholder = input('Buscar por clave o descripción');
  readonly ariaLabel = input('Material');
  readonly emptyText = input('Sin coincidencias');
  readonly remote = input(false);
  readonly loading = input(false);
  readonly disabled = input(false);
  readonly clearable = input(true);
  /** Tras elegir, limpia la selección (útil para «agregar partida»). */
  readonly resetOnPick = input(false);
  readonly limit = input(60);

  /** Material elegido (objeto completo). */
  readonly picked = output<Material>();
  /** Modo remoto: término a consultar (con espera de 300 ms entre teclas). */
  readonly search = output<string>();

  readonly listId = `material-list-${++nextId}`;
  readonly open = signal(false);
  readonly query = signal('');
  readonly activeIndex = signal(-1);

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private searchTimer: ReturnType<typeof setTimeout> | null = null;
  /** Se recuerda el último material elegido por si la lista remota cambia después. */
  private readonly lastPicked = signal<Material | null>(null);

  readonly selected = computed(() => {
    const id = this.value();
    if (id === null) return null;
    const last = this.lastPicked();
    return this.materials().find((m) => m.id === id) ?? (last?.id === id ? last : null);
  });

  private readonly matches = computed(() => {
    const list = this.materials();
    if (this.remote()) return list;
    const terms = fold(this.query()).split(/\s+/).filter(Boolean);
    if (terms.length === 0) return list;
    return list.filter((m) => {
      const haystack = fold(`${m.sourceKey} ${m.partNumber} ${m.description} ${m.brand ?? ''} ${m.group}`);
      return terms.every((term) => haystack.includes(term));
    });
  });

  readonly results = computed(() => this.matches().slice(0, this.limit()));
  readonly truncated = computed(() => this.matches().length > this.limit());

  constructor() {
    // El índice activo nunca apunta fuera de los resultados visibles.
    effect(() => {
      const count = this.results().length;
      if (this.activeIndex() >= count) this.activeIndex.set(count - 1);
    });
  }

  labelOf(m: Material): string {
    return `${m.sourceKey} · ${m.description}`;
  }

  optionId(index: number): string {
    return `${this.listId}-opt-${index}`;
  }

  openList(): void {
    if (this.disabled() || this.open()) return;
    this.query.set('');
    this.open.set(true);
    const selectedIndex = this.results().findIndex((m) => m.id === this.value());
    this.activeIndex.set(selectedIndex >= 0 ? selectedIndex : 0);
  }

  close(): void {
    this.open.set(false);
    this.activeIndex.set(-1);
  }

  onInput(text: string): void {
    this.query.set(text);
    this.open.set(true);
    this.activeIndex.set(0);
    if (this.remote()) {
      if (this.searchTimer) clearTimeout(this.searchTimer);
      this.searchTimer = setTimeout(() => this.search.emit(text.trim()), 300);
    }
  }

  onKey(event: KeyboardEvent): void {
    const count = this.results().length;
    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        if (!this.open()) this.openList();
        else if (count) this.activeIndex.set((this.activeIndex() + 1) % count);
        break;
      case 'ArrowUp':
        event.preventDefault();
        if (count) this.activeIndex.set((this.activeIndex() - 1 + count) % count);
        break;
      case 'Enter': {
        const option = this.results()[this.activeIndex()];
        if (this.open() && option) {
          event.preventDefault();
          this.pick(option);
        } else if (this.remote()) {
          event.preventDefault();
          this.search.emit(this.query().trim());
        }
        break;
      }
      case 'Escape':
        if (this.open()) {
          event.preventDefault();
          this.close();
        }
        break;
      case 'Tab':
        this.close();
        break;
    }
  }

  pick(material: Material): void {
    this.lastPicked.set(material);
    this.picked.emit(material);
    this.value.set(this.resetOnPick() ? null : material.id);
    this.query.set('');
    this.close();
  }

  clear(): void {
    this.value.set(null);
    this.query.set('');
  }

  onFocusOut(event: FocusEvent): void {
    const next = event.relatedTarget as Node | null;
    if (!next || !this.host.nativeElement.contains(next)) this.close();
  }
}
