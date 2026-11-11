import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map, of, switchMap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PlanRouteRequest, PlanRouteResponse } from '../models/routes.model';
import { ReturnDestinationPrompt } from './return-destination-prompt';

@Injectable({
  providedIn: 'root',
})
export class RoutesService {
  private readonly http = inject(HttpClient);
  private readonly prompt = inject(ReturnDestinationPrompt);
  private readonly endpoint = `${environment.apiBaseUrl}/Route`;

  /**
   * Planeación automática. El destino de retorno es obligatorio: si la pantalla no lo envía,
   * se solicita al usuario antes de llamar a la API.
   */
  plan(request: PlanRouteRequest): Observable<PlanRouteResponse> {
    const withDestination$: Observable<PlanRouteRequest> = request.returnWarehouseId
      ? of(request)
      : this.prompt
          .ask(
            '¿A dónde regresan las unidades?',
            'Todas las unidades de esta planeación deberán regresar a la sucursal o almacén que elijas. ' +
              'La unidad no quedará disponible hasta que se registre su llegada.',
          )
          .pipe(map((returnWarehouseId) => ({ ...request, returnWarehouseId })));

    return withDestination$.pipe(
      switchMap((body) => this.http.post<PlanRouteResponse>(`${this.endpoint}/plan`, body)),
    );
  }
}
