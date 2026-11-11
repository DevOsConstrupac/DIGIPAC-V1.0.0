export type TelemetrySource = 'Device' | 'DriverApp';

/** Última posición GPS conocida de una unidad (REST y evento SignalR `vehiclePosition`). */
export interface VehiclePosition {
  vehicleId: number;
  vehicleName: string;
  licensePlate: string;
  loadId: number | null;
  latitude: number;
  longitude: number;
  speedKmh: number | null;
  headingDegrees: number | null;
  accuracyMeters: number | null;
  source: TelemetrySource;
  recordedAtUtc: string;
  /** Sin lecturas recientes (más de `staleAfterMinutes`). */
  isStale: boolean;
}

export interface TelemetryStatus {
  /** Hay llave de dispositivos configurada en el servidor (Telemetry:DeviceApiKey). */
  deviceIngestionConfigured: boolean;
  vehiclesWithDevice: number;
  activeVehicles: number;
  lastReadingAtUtc: string | null;
  staleAfterMinutes: number;
}

export interface VehiclePositionReading {
  deviceId?: string | null;
  vehicleId?: number | null;
  latitude: number;
  longitude: number;
  speedKmh?: number | null;
  headingDegrees?: number | null;
  accuracyMeters?: number | null;
  recordedAtUtc?: string | null;
}

export interface TelemetryIngestResult {
  accepted: number;
  rejected: number;
  errors: string[];
}
