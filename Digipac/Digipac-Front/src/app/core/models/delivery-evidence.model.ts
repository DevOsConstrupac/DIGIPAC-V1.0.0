export interface DeliveryEvidence {
  id: number;
  orderId: number;
  evidenceType: string;
  originalFileName: string;
  contentType: string;
  fileSize: number;
  comments: string | null;
  uploadedByUserId: string;
  uploadedAtUtc: string;
  /** Etapa 3: huella SHA-256 y datos de captura (null en evidencias anteriores o sin GPS). */
  sha256?: string | null;
  latitude?: number | null;
  longitude?: number | null;
  accuracyMeters?: number | null;
  deviceCapturedAtUtc?: string | null;
  loadId?: number | null;
  stopSequence?: number | null;
  consolidationId?: number | null;
}

export type EvidenceType = 'Delivery' | 'Material' | 'Signature' | 'Facade' | 'Other';

export const evidenceTypeLabels: Record<EvidenceType, string> = {
  Delivery: 'Entrega',
  Material: 'Material',
  Signature: 'Firma o acuse',
  Facade: 'Fachada u obra',
  Other: 'Otra',
};

/** Posición y hora que el dispositivo informa al tomar la foto. */
export interface EvidenceCapture {
  latitude: number | null;
  longitude: number | null;
  accuracyMeters: number | null;
  capturedAt: string | null;
}

export interface EvidenceWaiver { incidentId: number; folio: string; orderId: number; reason: string; raisedAtUtc: string; }

/** Estado de la regla de evidencia de la entrega en curso (Etapa 3). */
export interface EvidencePolicyStatus {
  required: boolean;
  deliveryMethod: 'Delivery' | 'Pickup';
  deliveryMethodLabel: string;
  hasDeliveryPhoto: boolean;
  photosSinceStage: number;
  waiverIncidentId: number | null;
  waiverFolio: string | null;
  satisfied: boolean;
}
