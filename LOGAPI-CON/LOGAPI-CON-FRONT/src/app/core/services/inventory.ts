import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  InventoryDashboard,
  InventoryMovementType,
  Material,
  MaterialImportResult,
  MaterialUpdateRequest,
  WarehouseStock,
  MaterialCatalogStatus,
} from '../models/inventory.model';

@Injectable({ providedIn: 'root' })
export class InventoryService {
  private readonly http = inject(HttpClient);
  private readonly materialsEndpoint = `${environment.apiBaseUrl}/materials`;
  private readonly inventoryEndpoint = `${environment.apiBaseUrl}/inventory`;

  /** `status` omitido = vigentes (sin obsoletos), igual que el catálogo de venta. */
  getMaterials(search = '', purchasable: boolean | null = null, status: MaterialCatalogStatus | null = null): Observable<Material[]> {
    let params = new HttpParams().set('active', 'true');
    if (status) params = params.set('status', status);
    if (search.trim()) params = params.set('search', search.trim());
    if (purchasable !== null) params = params.set('purchasable', String(purchasable));
    return this.http.get<Material[]>(this.materialsEndpoint, { params });
  }

  getStocks(warehouseId: number | null = null): Observable<WarehouseStock[]> {
    let params = new HttpParams();
    if (warehouseId !== null) params = params.set('warehouseId', String(warehouseId));
    return this.http.get<WarehouseStock[]>(`${this.inventoryEndpoint}/stocks`, { params });
  }

  getDashboard(warehouseId: number | null = null): Observable<InventoryDashboard> {
    let params = new HttpParams();
    if (warehouseId !== null) params = params.set('warehouseId', String(warehouseId));
    return this.http.get<InventoryDashboard>(`${this.inventoryEndpoint}/dashboard`, { params });
  }

  /** Baja lógica (obsoleto). La API la rechaza si el material tiene compras abiertas. */
  markObsolete(id: number, reason: string): Observable<Material> {
    return this.http.post<Material>(`${this.materialsEndpoint}/${id}/obsolete`, { reason });
  }

  reactivate(id: number): Observable<Material> {
    return this.http.post<Material>(`${this.materialsEndpoint}/${id}/reactivate`, {});
  }

  updateMaterial(id: number, request: MaterialUpdateRequest): Observable<Material> {
    return this.http.put<Material>(`${this.materialsEndpoint}/${id}`, request);
  }

  adjustStock(request: {
    warehouseId: number;
    materialId: number;
    movementType: InventoryMovementType;
    quantity: number;
    unitCost: number;
    notes?: string;
  }): Observable<WarehouseStock> {
    const movementEnumMap: Record<InventoryMovementType, number> = {
      AdjustmentIncrease: 6,
      AdjustmentDecrease: 7
    };

    const payload = {
      warehouseId: request.warehouseId,
      materialId: request.materialId,
      movementType: movementEnumMap[request.movementType] ?? 6,
      quantity: request.quantity,
      unitCost: request.unitCost,
      notes: request.notes ?? ''
    };

    return this.http.post<WarehouseStock>(`${this.inventoryEndpoint}/adjustments`, payload);
  }

  importWorkbook(file: File): Observable<MaterialImportResult> {
    const form = new FormData();
    form.append('file', file, file.name);
    return this.http.post<MaterialImportResult>(`${this.materialsEndpoint}/import`, form);
  }
}
