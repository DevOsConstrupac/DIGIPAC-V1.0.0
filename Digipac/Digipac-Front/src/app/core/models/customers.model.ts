export interface CustomerSummary {
  id: number;
  customerCode: string;
  legalName: string;
  taxId: string | null;
  contactName: string;
  phone: string;
  defaultDeliveryAddress: string;
  defaultSector: string | null;
  isActive: boolean;
}
