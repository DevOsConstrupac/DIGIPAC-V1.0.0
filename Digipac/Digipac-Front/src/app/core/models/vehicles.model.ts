export interface Vehicle {
  id: number;
  name: string;
  capacity: number;
  brand: string;
  model: string;
  licensePlate: string;
  isAvailable: boolean;
  isActive: boolean;
  currentLoadId: number | null;
  availabilityReason: string | null;
  unavailableSinceUtc: string | null;
  gpsDeviceId?: string | null;
}

export interface CreateVehicleRequest {
  name: string;
  capacity: number;
  brand: string;
  model: string;
  licensePlate: string;
  isAvailable: boolean;
}

export interface UpdateVehicleRequest {
  name: string;
  capacity: number;
  brand: string;
  model: string;
  licensePlate: string;
  reason: string;
  isAvailable: boolean;
  isActive?: boolean | null;
  /** null/omitido = sin cambio; '' = quitar. */
  gpsDeviceId?: string | null;
}
