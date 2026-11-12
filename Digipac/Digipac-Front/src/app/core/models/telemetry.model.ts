export type TelemetrySource = 'Device' | 'DriverApp';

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
  isStale: boolean;
}

export interface TelemetryStatus {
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
