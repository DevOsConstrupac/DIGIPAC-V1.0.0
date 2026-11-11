import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { errorMessage } from '../../core/errors/app-error';
import { CustomerSummary } from '../../core/models/customers.model';
import { Material } from '../../core/models/inventory.model';
import {
  PriceListDetail,
  PriceListSummary,
  PriceQuote,
  SavePriceListRequest,
} from '../../core/models/price-lists.model';
import { WarehouseSummary } from '../../core/models/warehouses.model';
import { CustomersService } from '../../core/services/customers';
import { InventoryService } from '../../core/services/inventory';
import { PriceListsService } from '../../core/services/price-lists';
import { WarehousesService } from '../../core/services/warehouses';
import { ToastService } from '../../core/services/toast';
import { localDateIso } from '../../shared/dates';
import { MaterialPicker } from '../../shared/material-picker/material-picker';
import { ImportDialog } from '../../shared/import-dialog/import-dialog';
import { ImportReport } from '../../core/models/imports.model';

/** Partida editable (material + precio + cantidad mínima para escalas por volumen). */
interface EditableItem {
  materialId: number;
  label: string;
  unitOfMeasure: string;
  suggestedPrice: number | null;
  unitPrice: number;
  minQuantity: number;
}

interface EditorState {
  id: number | null;
  rowVersion: string | null;
  code: string;
  name: string;
  description: string;
  currency: string;
  warehouseId: number | null;
  customerId: number | null;
  seasonName: string;
  validFrom: string;
  validTo: string;
  priority: number;
  isActive: boolean;
  items: EditableItem[];
}

const EMPTY_EDITOR: EditorState = {
  id: null, rowVersion: null, code: '', name: '', description: '', currency: 'MXN', warehouseId: null,
  customerId: null, seasonName: '', validFrom: '', validTo: '', priority: 0, isActive: true, items: [],
};

/**
 * Listas de precios (exclusivo de Administrador, Dueño e IT; la ruta y la API lo restringen).
 * El precio vigente se resuelve en cascada: cliente → sucursal/almacén → temporada → general → precio
 * sugerido del material. Aquí se consultan, editan y simulan cotizaciones.
 */
@Component({
  selector: 'app-price-lists-page',
  imports: [FormsModule, RouterLink, DatePipe, DecimalPipe, CurrencyPipe, MaterialPicker, ImportDialog],
  templateUrl: './price-lists-page.html',
  styleUrl: './price-lists-page.scss',
})
export class PriceListsPage implements OnInit {
  private readonly priceLists = inject(PriceListsService);
  private readonly warehousesService = inject(WarehousesService);
  private readonly customersService = inject(CustomersService);
  private readonly inventory = inject(InventoryService);
  private readonly toasts = inject(ToastService);

  readonly lists = signal<PriceListSummary[]>([]);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly customers = signal<CustomerSummary[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  /** Modal de carga masiva de precios y escalas por volumen. */
  readonly showImport = signal(false);

  search = '';
  warehouseFilter: number | null = null;
  customerFilter: number | null = null;
  includeInactive = false;

  // ------------------------------------------------------------- Editor
  readonly editor = signal<EditorState | null>(null);
  readonly saving = signal(false);
  readonly editorError = signal<string | null>(null);
  readonly materialResults = signal<Material[]>([]);
  readonly searchingMaterials = signal(false);

  // ------------------------------------------------------------- Simulador de precio
  readonly quoteMaterials = signal<Material[]>([]);
  readonly searchingQuoteMaterials = signal(false);
  quoteMaterialId: number | null = null;
  quoteQuantity = 1;
  quoteWarehouseId: number | null = null;
  quoteCustomerId: number | null = null;
  quoteDate = localDateIso();
  readonly quote = signal<PriceQuote | null>(null);
  readonly quoteError = signal<string | null>(null);

  readonly activeCount = computed(() => this.lists().filter((list) => list.isActive && list.isCurrentlyValid).length);

  ngOnInit(): void {
    this.load();
    this.warehousesService.getAll().subscribe({ next: (items) => this.warehouses.set(items), error: () => undefined });
    this.customersService.getAll().subscribe({ next: (items) => this.customers.set(items), error: () => undefined });
  }

  onImported(report: ImportReport): void {
    this.toasts.success(`Precios importados: ${report.created} escalas nuevas y ${report.updated} actualizadas.`);
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.priceLists
      .getAll({
        search: this.search,
        warehouseId: this.warehouseFilter,
        customerId: this.customerFilter,
        includeInactive: this.includeInactive,
      })
      .subscribe({
        next: (lists) => {
          this.lists.set(lists);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.error.set(errorMessage(error));
          this.loading.set(false);
        },
      });
  }

  scopeLabel(list: PriceListSummary): string {
    if (list.customerName) return `Cliente · ${list.customerName}`;
    if (list.warehouseName) return `Sucursal · ${list.warehouseName}`;
    if (list.seasonName) return `Temporada · ${list.seasonName}`;
    return 'General';
  }

  // ------------------------------------------------------------- Editor

  newList(): void {
    this.editorError.set(null);
    this.materialResults.set([]);
    this.editor.set({ ...EMPTY_EDITOR, items: [] });
  }

  open(list: PriceListSummary): void {
    this.editorError.set(null);
    this.materialResults.set([]);
    this.priceLists.getById(list.id).subscribe({
      next: (detail) => this.editor.set(this.toEditor(detail)),
      error: (error: unknown) => this.error.set(errorMessage(error)),
    });
  }

  close(): void {
    this.editor.set(null);
  }

  patch(changes: Partial<EditorState>): void {
    const current = this.editor();
    if (current) this.editor.set({ ...current, ...changes });
  }

  findMaterials(search: string): void {
    const term = search.trim();
    if (!term) {
      this.materialResults.set([]);
      return;
    }
    this.searchingMaterials.set(true);
    this.inventory.getMaterials(term).subscribe({
      next: (materials) => {
        this.materialResults.set(materials.filter((item) => item.isSellable !== false).slice(0, 40));
        this.searchingMaterials.set(false);
      },
      error: () => this.searchingMaterials.set(false),
    });
  }

  addItem(material: Material): void {
    const current = this.editor();
    if (!current) return;
    this.editor.set({
      ...current,
      items: [...current.items, {
        materialId: material.id,
        label: `${material.sourceKey} · ${material.description}`,
        unitOfMeasure: material.unitOfMeasure,
        suggestedPrice: material.suggestedPrice,
        unitPrice: material.suggestedPrice,
        minQuantity: 1,
      }],
    });
  }

  updateItem(index: number, changes: Partial<EditableItem>): void {
    const current = this.editor();
    if (!current) return;
    this.editor.set({ ...current, items: current.items.map((item, i) => (i === index ? { ...item, ...changes } : item)) });
  }

  removeItem(index: number): void {
    const current = this.editor();
    if (!current) return;
    this.editor.set({ ...current, items: current.items.filter((_, i) => i !== index) });
  }

  save(): void {
    const state = this.editor();
    if (!state) return;

    const problem = this.validate(state);
    if (problem) {
      this.editorError.set(problem);
      return;
    }

    const request: SavePriceListRequest = {
      code: state.code.trim(),
      name: state.name.trim(),
      description: state.description.trim() || null,
      currency: state.currency.trim() || 'MXN',
      warehouseId: state.warehouseId,
      customerId: state.customerId,
      seasonName: state.seasonName.trim() || null,
      validFrom: state.validFrom || null,
      validTo: state.validTo || null,
      priority: Number(state.priority) || 0,
      isActive: state.isActive,
      rowVersion: state.rowVersion,
      items: state.items.map((item) => ({
        materialId: item.materialId,
        unitPrice: Number(item.unitPrice),
        minQuantity: Number(item.minQuantity),
      })),
    };

    this.saving.set(true);
    this.editorError.set(null);
    const call = state.id === null ? this.priceLists.create(request) : this.priceLists.update(state.id, request);

    call.subscribe({
      next: (detail) => {
        this.saving.set(false);
        this.editor.set(this.toEditor(detail));
        this.toasts.success(`Lista ${detail.summary.code} guardada.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.editorError.set(errorMessage(error));
      },
    });
  }

  private validate(state: EditorState): string | null {
    if (!state.code.trim() || !state.name.trim()) return 'Captura la clave y el nombre de la lista.';
    if ((state.validFrom && !state.validTo) || (!state.validFrom && state.validTo)) {
      return 'Una temporada necesita fecha de inicio y de fin.';
    }
    if (state.validFrom && state.validTo && state.validFrom > state.validTo) {
      return 'La fecha de inicio no puede ser posterior a la de fin.';
    }
    if (state.priority < 0 || state.priority > 1000) return 'La prioridad va de 0 a 1000.';
    if (state.items.some((item) => !(Number(item.unitPrice) >= 0) || !(Number(item.minQuantity) > 0))) {
      return 'Cada partida necesita un precio de 0 o más y una cantidad mínima mayor a 0.';
    }
    const keys = state.items.map((item) => `${item.materialId}|${Number(item.minQuantity)}`);
    if (new Set(keys).size !== keys.length) return 'Hay partidas repetidas (mismo material y cantidad mínima).';
    return null;
  }

  private toEditor(detail: PriceListDetail): EditorState {
    const s = detail.summary;
    return {
      id: s.id,
      rowVersion: detail.rowVersion,
      code: s.code,
      name: s.name,
      description: detail.description ?? '',
      currency: s.currency,
      warehouseId: s.warehouseId,
      customerId: s.customerId,
      seasonName: s.seasonName ?? '',
      validFrom: s.validFrom?.slice(0, 10) ?? '',
      validTo: s.validTo?.slice(0, 10) ?? '',
      priority: s.priority,
      isActive: s.isActive,
      items: detail.items.map((item) => ({
        materialId: item.materialId,
        label: `${item.materialSourceKey} · ${item.materialDescription}`,
        unitOfMeasure: item.unitOfMeasure,
        suggestedPrice: item.suggestedPrice,
        unitPrice: item.unitPrice,
        minQuantity: item.minQuantity,
      })),
    };
  }

  // ------------------------------------------------------------- Simulador

  findQuoteMaterials(search: string): void {
    const term = search.trim();
    if (!term) {
      this.quoteMaterials.set([]);
      return;
    }
    this.searchingQuoteMaterials.set(true);
    this.inventory.getMaterials(term).subscribe({
      next: (materials) => {
        this.quoteMaterials.set(materials.slice(0, 40));
        this.searchingQuoteMaterials.set(false);
      },
      error: () => {
        this.quoteMaterials.set([]);
        this.searchingQuoteMaterials.set(false);
      },
    });
  }

  runQuote(): void {
    this.quote.set(null);
    this.quoteError.set(null);
    if (!this.quoteMaterialId) {
      this.quoteError.set('Busca y selecciona un material.');
      return;
    }
    if (!(this.quoteQuantity > 0)) {
      this.quoteError.set('La cantidad debe ser mayor a 0.');
      return;
    }

    this.priceLists
      .quote({
        materialId: this.quoteMaterialId,
        quantity: this.quoteQuantity,
        warehouseId: this.quoteWarehouseId,
        customerId: this.quoteCustomerId,
        date: this.quoteDate || null,
      })
      .subscribe({
        next: (quote) => this.quote.set(quote),
        error: (error: unknown) => this.quoteError.set(errorMessage(error)),
      });
  }
}
