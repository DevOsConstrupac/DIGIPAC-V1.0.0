export interface ZoneClassification {
  zone: string;
  zoneName: string;
  outsideMerida: boolean;
  distanceFromCenterKm: number;
  distanceOutsideRingKm: number;
  surcharge: number;
}

export interface ZoneQuote {
  classification: ZoneClassification;
  latitude: number;
  longitude: number;
}
