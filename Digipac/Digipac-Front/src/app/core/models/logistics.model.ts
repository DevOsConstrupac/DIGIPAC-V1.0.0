/** Espejo de LogisticsBoardService. */
export type LogisticsGroup = 'PendingRouting' | 'InTransit' | 'Delivered' | 'Incident';

export const LOGISTICS_GROUPS: readonly LogisticsGroup[] = ['PendingRouting', 'InTransit', 'Delivered', 'Incident'];

export interface LogisticsBoardItem {
  orderId: number;
  folio: string | null;
  customer: string;
  deliveryAddress: string;
  sector: string;
  weight: number;
  status: number;
  group: LogisticsGroup;
  isDelayed: boolean;
  isPriority: boolean;
  scheduledDate: string | null;
  stageEnteredAtUtc: string | null;
  loadId: number | null;
  vehicleName: string | null;
}

export interface LogisticsBoardCounts {
  pendingRouting: number;
  inTransit: number;
  delivered: number;
  incident: number;
  delayed: number;
}

export interface LogisticsBoardResponse {
  items: LogisticsBoardItem[];
  counts: LogisticsBoardCounts;
  deliveredDays: number;
  truncated: boolean;
}

export const LOGISTICS_CHIPS: Record<LogisticsGroup, { label: string; tone: 'amber' | 'blue' | 'emerald' | 'coral'; hint: string }> = {
  PendingRouting: { label: 'Pendientes de ruteo', tone: 'amber', hint: 'Validados por Logística y esperando una ruta' },
  InTransit: { label: 'En ruta / en tránsito', tone: 'blue', hint: 'En una carga: preparación, salida o camino al cliente' },
  Delivered: { label: 'Entregados', tone: 'emerald', hint: 'Entregados o cerrados en el periodo' },
  Incident: { label: 'Incidencias / retrasos', tone: 'coral', hint: 'Devueltos, entregas parciales o con fecha vencida' },
};

export function inGroup(item: LogisticsBoardItem, group: LogisticsGroup): boolean {
  return item.group === group || (group === 'Incident' && item.isDelayed);
}

export function filterBoard(items: readonly LogisticsBoardItem[], groups: ReadonlySet<LogisticsGroup>, text: string): LogisticsBoardItem[] {
  const terms = text.trim().toLowerCase().split(/\s+/).filter(Boolean);
  return items.filter((item) => {
    if (groups.size > 0 && ![...groups].some((group) => inGroup(item, group))) return false;
    if (terms.length === 0) return true;
    const haystack = [`#${item.orderId}`, item.folio ?? '', item.customer, item.deliveryAddress, item.sector, item.vehicleName ?? '']
      .join(' ')
      .toLowerCase();
    return terms.every((term) => haystack.includes(term));
  });
}
