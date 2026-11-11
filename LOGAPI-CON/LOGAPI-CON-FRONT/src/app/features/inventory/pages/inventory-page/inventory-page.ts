import { CommonModule } from '@angular/common';
import { ToastService } from '../../../../core/services/toast';
import { ChangeDetectorRef, Component, Injector, OnInit, afterNextRender, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { errorMessage } from '../../../../core/errors/app-error';
import { InventoryService } from '../../../../core/services/inventory';
import {
  InventoryDashboard,
  InventoryDashboardMaterial,
  InventoryMovementType,
  Material,
  MaterialCatalogStatus,
  MaterialUpdateRequest,
  WarehouseStock,
} from '../../../../core/models/inventory.model';
import { ImportReport } from '../../../../core/models/imports.model';
import { ImportDialog } from '../../../../shared/import-dialog/import-dialog';
import { StockLevelBar } from '../../../../shared/stock-level';
import { DEFAULT_PAGE_SIZE, Pager, paginate } from '../../../../shared/pager/pager';
import { prefersReducedMotion } from '../../../../shared/map-motion';
import { Auth } from '../../../../core/services/auth';
import { INVENTORY_WRITE_ROLES, hasAnyRole } from '../../../../core/security/access';

/** Duración de la animación de cierre del acordeón (igual que en inventory-levels.scss). */
export const ACCORDION_CLOSE_MS = 200;

@Component({
  selector: 'app-inventory-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, ImportDialog, StockLevelBar, Pager],
  templateUrl: './inventory-page.html',
  // Niveles de stock y obsoletos en hoja aparte (presupuesto por hoja de estilos).
  styleUrls: ['./inventory-page.scss', './inventory-levels.scss'],
})
export class InventoryPage implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly toasts = inject(ToastService);
  private readonly injector = inject(Injector);

  /** Alta, edición, baja, cargas masivas y ajustes: solo Administración, Dirección e IT (política InventoryWrite). */
  readonly canWrite = hasAnyRole(inject(Auth).getRole(), INVENTORY_WRITE_ROLES);

  materials: Material[] = [];
  stocks: WarehouseStock[] = [];
  dashboard: InventoryDashboard | null = null;
  dashboardError = '';
  search = '';
  purchasable: boolean | null = null;
  /** Ciclo de vida en el catálogo: Inventario administra también los obsoletos. */
  catalogStatus: MaterialCatalogStatus = 'Current';
  /** Modal de carga masiva del catálogo (.xlsx/.csv). */
  readonly showCatalogImport = signal(false);
  /** Captura del motivo al dar de baja un material. */
  readonly obsoleteDraft = signal<string | null>(null);
  activeTab: 'dashboard' | 'catalog' | 'stock' = 'dashboard';
  isLoading = false;
  errorMessage = '';
  importMessage = '';
  importWarnings: string[] = [];
  isImporting = false;
  selectedMaterial: Material | null = null;
  isEditing = false;
  isSaving = false;
  editForm: MaterialUpdateRequest = this.emptyMaterialForm();
  warehouseId = 1;
  adjustmentQuantity = 0;
  adjustmentUnitCost = 0;
  adjustmentType: InventoryMovementType = 'AdjustmentIncrease';

  /** Paginación en memoria: el DOM solo recibe 50 filas (configurable) del catálogo y de existencias. */
  readonly catalogPage = signal(1);
  readonly catalogPageSize = signal(DEFAULT_PAGE_SIZE);
  readonly stockPage = signal(1);
  readonly stockPageSize = signal(DEFAULT_PAGE_SIZE);
  /** Ficha que se está cerrando (anima su colapso antes de retirarla del DOM). */
  readonly closingId = signal<number | null>(null);
  private closeTimer: ReturnType<typeof setTimeout> | null = null;

  ngOnInit(): void {
    this.load();
  }

  importWorkbook(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.isImporting = true;
    this.importMessage = '';
    this.importWarnings = [];

    this.inventoryService.importWorkbook(file).subscribe({
      next: (result) => {
        this.isImporting = false;
        this.importMessage = `${result.message} Materiales actualizados: ${result.updated}. Existencias: ${result.stocks}. Ignorados: ${result.ignored}.`;
        // Filas no aplicadas y su motivo (antes se descartaban).
        this.importWarnings = result.warnings ?? [];
        this.load();
      },
      error: (error: unknown) => {
        this.isImporting = false;
        // Mensaje específico de la API (columna faltante, archivo dañado, extensión…).
        this.errorMessage = error instanceof HttpErrorResponse
          ? errorMessage(error)
          : 'No fue posible importar el Excel. Verifica columnas, formato .xlsx y permisos.';
        this.cdr.detectChanges();
      },
    });

    input.value = '';
  }

  load(): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.inventoryService.getMaterials(this.search, this.purchasable, this.catalogStatus).subscribe({
      next: (items) => {
        this.materials = items;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: (error: unknown) => {
        this.isLoading = false;
        this.errorMessage =
          error instanceof HttpErrorResponse && error.status === 403
            ? 'No tienes permisos para consultar el inventario.'
            : 'No fue posible cargar el catálogo de inventario.';
        this.cdr.detectChanges();
      },
    });

    this.inventoryService.getStocks().subscribe({
      next: (items) => {
        this.stocks = items;
        this.cdr.detectChanges();
      },
      error: () => {
        this.stocks = [];
        this.cdr.detectChanges();
      },
    });

    this.inventoryService.getDashboard().subscribe({
      next: (dashboard) => {
        this.dashboard = dashboard;
        this.dashboardError = '';
        this.cdr.detectChanges();
      },
      error: () => {
        this.dashboard = null;
        this.dashboardError = 'No fue posible cargar los indicadores de inventario.';
        this.cdr.detectChanges();
      },
    });
  }

  materialClass(material: Material): string {
    if (material.isService) return 'tag service';
    if (!material.isPurchasable) return 'tag restricted';
    return 'tag purchasable';
  }

  materialLabel(material: Material): string {
    if (material.isService) return 'Servicio';
    return material.isPurchasable ? 'Comprable' : 'No comprable';
  }

  /** Filtros del catálogo: siempre regresan a la primera página. */
  applyFilters(): void {
    this.catalogPage.set(1);
    this.load();
  }

  pagedMaterials(): Material[] {
    return paginate(this.materials, this.catalogPage(), this.catalogPageSize());
  }

  pagedStocks(): WarehouseStock[] {
    return paginate(this.stocks, this.stockPage(), this.stockPageSize());
  }

  /**
   * Abre (o cierra) la ficha como acordeón debajo de su propia fila. La fila pulsada se queda donde
   * estaba en pantalla: si al cerrar otra ficha de arriba el contenido se recorre, se compensa el scroll.
   */
  selectMaterial(material: Material, event?: Event): void {
    if (this.selectedMaterial?.id === material.id && this.closingId() === null) {
      this.collapse();
      return;
    }

    const row = event?.currentTarget instanceof HTMLElement ? event.currentTarget : null;
    const before = row?.getBoundingClientRect().top ?? null;

    this.clearCloseTimer();
    this.closingId.set(null);
    this.obsoleteDraft.set(null);
    this.selectedMaterial = material;
    this.isEditing = false;
    this.editForm = this.toMaterialForm(material);
    this.adjustmentUnitCost = material.unitCost;

    if (row && before !== null) {
      afterNextRender(() => {
        const delta = row.getBoundingClientRect().top - before;
        if (Math.abs(delta) > 1) window.scrollBy({ top: delta, behavior: 'instant' });
      }, { injector: this.injector });
    }
  }

  /** Colapsa la ficha abierta con animación (inmediato con «reducir movimiento»). */
  collapse(): void {
    const material = this.selectedMaterial;
    if (!material) return;
    this.cancelObsolete();
    this.isEditing = false;

    if (prefersReducedMotion()) {
      this.selectedMaterial = null;
      this.closingId.set(null);
      return;
    }

    this.closingId.set(material.id);
    this.clearCloseTimer();
    this.closeTimer = setTimeout(() => {
      this.closeTimer = null;
      if (this.selectedMaterial?.id === material.id) this.selectedMaterial = null;
      this.closingId.set(null);
    }, ACCORDION_CLOSE_MS);
  }

  onRowKey(material: Material, event: Event): void {
    event.preventDefault();
    this.selectMaterial(material, event);
  }

  private clearCloseTimer(): void {
    if (this.closeTimer !== null) clearTimeout(this.closeTimer);
    this.closeTimer = null;
  }

  selectedStock(): WarehouseStock | undefined {
    return this.selectedMaterial
      ? this.stocks.find(
          (stock) =>
            stock.materialId === this.selectedMaterial?.id &&
            stock.warehouseId === this.warehouseId,
        )
      : undefined;
  }

  beginEdit(): void {
    if (this.selectedMaterial) {
      this.isEditing = true;
    }
  }

  cancelEdit(): void {
    if (this.selectedMaterial) {
      this.editForm = this.toMaterialForm(this.selectedMaterial);
    }
    this.isEditing = false;
  }

  saveMaterial(): void {
    if (!this.selectedMaterial) return;

    this.isSaving = true;
    this.errorMessage = '';

    this.inventoryService.updateMaterial(this.selectedMaterial.id, this.editForm).subscribe({
      next: (material) => {
        this.selectedMaterial = material;
        this.isEditing = false;
        this.isSaving = false;
        this.toasts.success('Ficha de material actualizada correctamente.');
        this.load();
      },
      error: () => {
        this.isSaving = false;
        this.toasts.error('No fue posible actualizar la ficha del material.');
        this.cdr.detectChanges();
      },
    });
  }

  adjustSelectedStock(): void {
    if (!this.selectedMaterial || this.adjustmentQuantity <= 0 || this.warehouseId <= 0) {
      this.errorMessage = 'Indica almacén y una cantidad mayor que cero.';
      return;
    }

    this.isSaving = true;

    this.inventoryService
      .adjustStock({
        warehouseId: this.warehouseId,
        materialId: this.selectedMaterial.id,
        movementType: this.adjustmentType,
        quantity: this.adjustmentQuantity,
        unitCost: this.adjustmentUnitCost,
        notes: 'Captura desde Inventario',
      })
      .subscribe({
        next: () => {
          this.isSaving = false;
          this.adjustmentQuantity = 0;
          this.toasts.success('Existencia actualizada correctamente.');
          this.load();
        },
        error: () => {
          this.isSaving = false;
          this.toasts.error('No fue posible actualizar la existencia. Verifica almacén y permisos.');
          this.cdr.detectChanges();
        },
      });
  }

  onCatalogImported(report: ImportReport): void {
    this.toasts.success(`Catálogo actualizado: ${report.created} altas y ${report.updated} actualizaciones.`);
    this.load();
  }

  beginObsolete(): void {
    this.obsoleteDraft.set('');
  }

  cancelObsolete(): void {
    this.obsoleteDraft.set(null);
  }

  /** Baja lógica: deja de venderse y comprarse; conserva existencias, kardex y precios. */
  confirmObsolete(): void {
    const material = this.selectedMaterial;
    const reason = this.obsoleteDraft()?.trim() ?? '';
    if (!material) return;
    if (reason.length < 5) {
      this.toasts.warning('Indica el motivo de la baja (al menos 5 caracteres).');
      return;
    }

    this.isSaving = true;
    this.inventoryService.markObsolete(material.id, reason).subscribe({
      next: (updated) => {
        this.isSaving = false;
        this.obsoleteDraft.set(null);
        this.selectedMaterial = updated;
        this.toasts.success(`${updated.sourceKey} se marcó como obsoleto. Ya no aparece en ventas ni compras.`);
        this.load();
      },
      error: (error: unknown) => {
        this.isSaving = false;
        this.toasts.error(errorMessage(error));
        this.cdr.detectChanges();
      },
    });
  }

  reactivateMaterial(): void {
    const material = this.selectedMaterial;
    if (!material) return;

    this.isSaving = true;
    this.inventoryService.reactivate(material.id).subscribe({
      next: (updated) => {
        this.isSaving = false;
        this.selectedMaterial = updated;
        this.toasts.success(`${updated.sourceKey} se reincorporó al catálogo.`);
        this.load();
      },
      error: (error: unknown) => {
        this.isSaving = false;
        this.toasts.error(errorMessage(error));
        this.cdr.detectChanges();
      },
    });
  }

  /** Niveles del material en el tablero (para la barra de la pestaña Existencias). */
  dashboardLevels(materialId: number): InventoryDashboardMaterial | undefined {
    return this.dashboard?.materials.find((item) => item.materialId === materialId);
  }

  /** Tablero ordenado por urgencia: primero lo crítico. */
  levelMaterials(): InventoryDashboardMaterial[] {
    const rank: Record<InventoryDashboardMaterial['status'], number> = { BelowMinimum: 0, NearMinimum: 1, AboveMaximum: 2, Healthy: 3 };
    return [...(this.dashboard?.materials ?? [])].sort((a, b) => rank[a.status] - rank[b.status]).slice(0, 60);
  }

  private toMaterialForm(material: Material): MaterialUpdateRequest {
    return {
      sourceKey: material.sourceKey,
      partNumber: material.partNumber,
      barcode: material.barcode,
      group: material.group,
      brand: material.brand,
      description: material.description,
      unitOfMeasure: material.unitOfMeasure,
      currency: material.currency,
      unitCost: material.unitCost,
      suggestedPrice: material.suggestedPrice,
      taxRate: material.taxRate,
      satCode: material.satCode,
      weightKg: material.weightKg,
      isActive: material.isActive,
      isService: material.isService,
      isFinishedProduct: material.isFinishedProduct,
      isPurchasable: material.isPurchasable,
      isSellable: material.isSellable,
      isInventoryTracked: material.isInventoryTracked,
      minimumStock: material.minimumStock,
      reorderPoint: material.reorderPoint,
      maximumStock: material.maximumStock,
    };
  }

  private emptyMaterialForm(): MaterialUpdateRequest {
    return {
      sourceKey: '',
      partNumber: '',
      barcode: null,
      group: '',
      brand: null,
      description: '',
      unitOfMeasure: 'PZA',
      currency: 'MXN',
      unitCost: 0,
      suggestedPrice: 0,
      taxRate: 16,
      satCode: null,
      weightKg: null,
      isActive: true,
      isService: false,
      isFinishedProduct: false,
      isPurchasable: true,
      isSellable: true,
      isInventoryTracked: true,
      minimumStock: 0,
      reorderPoint: 0,
      maximumStock: 0,
    };
  }

  chartMaterials(): InventoryDashboardMaterial[] {
    return this.dashboard?.materials.slice(0, 40) ?? [];
  }

  chartWidth(): number {
    return Math.max(1100, this.chartMaterials().length * 96);
  }

  chartMaxValue(): number {
    const materials = this.chartMaterials();
    return Math.max(
      1,
      ...materials.flatMap((item) => [
        item.availableQuantity,
        item.minimumStock,
        item.maximumStock,
      ]),
    );
  }

  chartX(index: number): number {
    return 70 + index * 96;
  }

  chartY(value: number): number {
    return 300 - (Math.max(0, value) / this.chartMaxValue()) * 250;
  }

  chartBarHeight(value: number): number {
    return 300 - this.chartY(value);
  }

  statusLabel(status: InventoryDashboardMaterial['status']): string {
    return {
      BelowMinimum: 'Debajo del mínimo',
      NearMinimum: 'Cerca del mínimo',
      AboveMaximum: 'Sobre el máximo',
      Healthy: 'Nivel saludable',
    }[status];
  }

  statusClass(status: InventoryDashboardMaterial['status']): string {
    return `status-${status.toLowerCase()}`;
  }
}
