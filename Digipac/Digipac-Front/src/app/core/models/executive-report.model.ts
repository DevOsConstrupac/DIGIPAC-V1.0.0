export type ReportArea = 'it' | 'sales' | 'logistics' | 'purchasing';

export type KpiFormat = 'number' | 'currency' | 'percent' | 'hours' | 'ratio';

export interface ReportHeader {
  reportId: string;
  area: ReportArea;
  title: string;
  periodStart: string;
  periodEnd: string;
  previousStart: string;
  previousEnd: string;
  generatedAtUtc: string;
  generatedBy: string;
  timeZone: string;
}

export interface ReportKpi {
  key: string;
  label: string;
  /** null = no disponible (el sistema no captura el dato o no hubo base). */
  value: number | null;
  format: KpiFormat;
  previous: number | null;
  changePercent: number | null;
  note?: string | null;
}

export interface ReportTable {
  title: string;
  columns: string[];
  rows: string[][];
  note?: string | null;
}

export interface ExecutiveReport {
  header: ReportHeader;
  kpis: ReportKpi[];
  tables: ReportTable[];
  notes: string[];
}

export const reportAreaLabels: Record<ReportArea, string> = {
  it: 'IT y mesa de ayuda',
  sales: 'Ventas',
  logistics: 'Logística e inventarios',
  purchasing: 'Compras',
};

/** Indicadores donde bajar es bueno: la flecha se colorea al revés. */
export const LOWER_IS_BETTER = new Set([
  'tickets_active', 'mttr_hours', 'critical_open', 'receivable', 'low_stock',
  'transfer_hours', 'route_hours', 'pending_approval', 'pending_amount',
]);
