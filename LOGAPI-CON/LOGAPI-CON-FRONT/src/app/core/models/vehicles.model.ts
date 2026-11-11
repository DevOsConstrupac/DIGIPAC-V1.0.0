export interface Vehicle {
  id: number;
  name: string;
  capacity: number;
  brand: string;
  model: string;
  licensePlate: string;
  /** Disponible para recibir una carga (candado operativo). */
  isAvailable: boolean;
  /** Alta administrativa. Una unidad dada de baja no se asigna aunque esté libre. */
  isActive: boolean;
  /** Carga activa que bloquea la unidad (se libera al registrar su retorno). */
  currentLoadId: number | null;
  availabilityReason: string | null;
  unavailableSinceUtc: string | null;
  /** Identificador del equipo GPS instalado (null = sin dispositivo). */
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
  /** Alta/baja administrativa. Si se omite, no cambia. */
  isActive?: boolean | null;
  /** Equipo GPS: null/omitido = sin cambio, '' = quitar. */
  gpsDeviceId?: string | null;
}
