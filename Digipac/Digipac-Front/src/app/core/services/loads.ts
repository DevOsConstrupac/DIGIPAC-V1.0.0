import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map, of, switchMap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AssignLoadRequest, DriverOption, Load, LoadRoute, ReturnChecklist, ReturnVehicleRequest } from '../models/loads.model';
import { ReturnDestinationPrompt } from './return-destination-prompt';

@Injectable({
  providedIn: 'root',
})
export class LoadsService {
  private readonly http = inject(HttpClient);
  private readonly prompt = inject(ReturnDestinationPrompt);
  private readonly endpoint = `${environment.apiBaseUrl}/Loads`;

  getAll(): Observable<Load[]> {
    return this.http.get<Load[]>(this.endpoint);
  }

  assign(request: AssignLoadRequest): Observable<Load> {
    const withDestination$: Observable<AssignLoadRequest> = request.returnWarehouseId
      ? of(request)
      : this.prompt
          .ask(
            '¿A dónde regresa la unidad?',
            'Indica la sucursal o almacén al que la unidad debe regresar al terminar sus entregas. ' +
              'No quedará disponible para otra carga hasta que se registre su llegada.',
          )
          .pipe(map((returnWarehouseId) => ({ ...request, returnWarehouseId })));

    return withDestination$.pipe(switchMap((body) => this.http.post<Load>(`${this.endpoint}/assign`, body)));
  }

  getRoute(loadId: number): Observable<LoadRoute> {
    return this.http.get<LoadRoute>(`${this.endpoint}/${loadId}/route`);
  }

  getDrivers(): Observable<DriverOption[]> {
    return this.http.get<DriverOption[]>(`${this.endpoint}/drivers`);
  }

  registerReturn(loadId: number, request: ReturnVehicleRequest): Observable<Load> {
    return this.http.post<Load>(`${this.endpoint}/${loadId}/return`, request);
  }

  /** Cierre previo del retorno (Etapa 4): paradas, material no entregado y lectura GPS, sin guardar nada. */
  returnChecklist(loadId: number, request: ReturnVehicleRequest): Observable<ReturnChecklist> {
    return this.http.post<ReturnChecklist>(`${this.endpoint}/${loadId}/return/checklist`, request);
  }
}
