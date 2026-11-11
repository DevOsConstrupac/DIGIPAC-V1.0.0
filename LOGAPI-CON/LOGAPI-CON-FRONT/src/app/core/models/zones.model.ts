/** Zonificación logística de Mérida (`ZonesController`). */
export interface ZoneClassification {
  /** CENTRO, N, NE, E, SE, S, SO, O, NO o FUERA. */
  zone: string;
  zoneName: string;
  outsideMerida: boolean;
  distanceFromCenterKm: number;
  distanceOutsideRingKm: number;
  /** Cargo extra por entrega fuera del Anillo Periférico (MXN). */
  surcharge: number;
}

export interface ZoneQuote {
  classification: ZoneClassification;
  latitude: number;
  longitude: number;
}
