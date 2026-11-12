import { ExecutiveReport, ReportKpi } from '../../core/models/executive-report.model';
import { presetRange } from './report-button';
import {
  REPORT_PALETTE, SLIDE, buildReportDocument, businessDate, chartForTable, formatKpiValue, parseCell, reportDigest, reportFileName, trendOf,
} from './report-pdf';

const kpi = (over: Partial<ReportKpi>): ReportKpi => ({
  key: 'revenue', label: 'Ingresos', value: 100, format: 'number', previous: 80, changePercent: 25, ...over,
});

const report: ExecutiveReport = {
  header: {
    reportId: 'RPT-SALES-1', area: 'sales', title: 'Reporte ejecutivo de ventas',
    periodStart: '2026-10-10T00:00:00', periodEnd: '2026-11-08T00:00:00',
    previousStart: '2026-09-10T00:00:00', previousEnd: '2026-10-09T00:00:00',
    generatedAtUtc: '2026-11-08T18:00:00Z', generatedBy: 'admin', timeZone: 'America/Merida',
  },
  kpis: [kpi({}), kpi({ key: 'lead_conversion', label: 'Conversión de prospectos', value: null, previous: null, changePercent: null, note: 'No disponible' })],
  tables: [{ title: 'Ventas por sucursal', columns: ['Sucursal', 'Ventas'], rows: [['Centro', '3']] }],
  notes: ['Nota general'],
};

describe('formatKpiValue', () => {
  it('da formato por tipo de indicador y marca N/D lo no disponible', () => {
    expect(formatKpiValue({ value: 1500.5, format: 'currency' })).toContain('1,500.50');
    expect(formatKpiValue({ value: 33.333, format: 'percent' })).toBe('33.3 %');
    expect(formatKpiValue({ value: 4, format: 'hours' })).toBe('4.0 h');
    expect(formatKpiValue({ value: 1.256, format: 'ratio' })).toBe('1.26×');
    expect(formatKpiValue({ value: 1234, format: 'number' })).toBe('1,234');
    expect(formatKpiValue({ value: null, format: 'currency' })).toBe('N/D');
  });
});

describe('trendOf', () => {
  it('una subida es buena salvo en indicadores donde bajar es mejor', () => {
    expect(trendOf(kpi({ changePercent: 25 }))).toMatchObject({ direction: 'up', good: true });
    expect(trendOf(kpi({ key: 'mttr_hours', changePercent: 25 }))).toMatchObject({ direction: 'up', good: false });
    expect(trendOf(kpi({ key: 'low_stock', changePercent: -10 }))).toMatchObject({ direction: 'down', good: true });
  });

  it('sin dato, sin base o sin cambio no emite juicio', () => {
    expect(trendOf(kpi({ value: null })).good).toBeNull();
    expect(trendOf(kpi({ changePercent: null, previous: 0 })).label).toBe('Sin base en el periodo anterior');
    expect(trendOf(kpi({ changePercent: null, previous: null })).label).toBe('Sin comparativo');
    expect(trendOf(kpi({ changePercent: 0 })).direction).toBe('flat');
  });
});

describe('buildReportDocument', () => {
  it('arma diapositivas 16:9 con lienzo oscuro, regla carmesí, metadatos y constancia de auditoría', () => {
    const doc = buildReportDocument(report, { digest: 'abc123' });
    const json = JSON.stringify(doc.content);

    expect(doc.pageSize).toEqual({ width: SLIDE.width, height: SLIDE.height });
    expect(doc.pageMargins).toEqual([0, 0, 0, 0]);
    expect(doc.info?.author).toBe('Digipac');
    expect(doc.info?.title).toContain('RPT-SALES-1');
    const background = (doc.background as unknown as (page: number) => { canvas?: { color?: string; lineColor?: string }[] }[])(1);
    expect(background[0].canvas?.[0].color).toBe(REPORT_PALETTE.page);
    expect(JSON.stringify(background)).toContain(REPORT_PALETTE.crimson);
    expect(json).toContain('Constancia de auditoría');
    expect(json).toContain('abc123');
    expect(json).toContain('Conversión de prospectos: No disponible');
    expect(json).toContain('Ventas por sucursal');
    expect(json).toContain('Indicadores clave');
  });

  it('cada diapositiva es una página: portada, indicadores, variación, gráfica + detalle, hallazgos y auditoría', () => {
    const doc = buildReportDocument(report);
    const slides = doc.content as { pageBreak?: string }[];
    expect(slides.length).toBe(7);
    expect(slides[0].pageBreak).toBeUndefined();
    expect(slides.slice(1).every((slide) => slide.pageBreak === 'before')).toBe(true);
  });

  it('usa las familias tipográficas recibidas (Roboto Flex) y Roboto por omisión', () => {
    expect(buildReportDocument(report).defaultStyle?.font).toBe('Roboto');
    const doc = buildReportDocument(report, { fonts: { body: 'RobotoFlex', light: 'RobotoFlexLight' } });
    expect(doc.defaultStyle?.font).toBe('RobotoFlex');
    expect(JSON.stringify(doc.content)).toContain('RobotoFlexLight');
  });

  it('una tabla sin filas muestra «Sin registros en el periodo.»', () => {
    const doc = buildReportDocument({ ...report, tables: [{ title: 'Vacía', columns: ['A', 'B', 'C'], rows: [] }] });
    expect(JSON.stringify(doc.content)).toContain('Sin registros en el periodo.');
  });
});

describe('gráficas desde las tablas', () => {
  it('interpreta las celdas formateadas por la API', () => {
    expect(parseCell('$1,234.50')).toBe(1234.5);
    expect(parseCell('45.3 %')).toBe(45.3);
    expect(parseCell('-3.8 %')).toBe(-3.8);
    expect(parseCell('3.5 h')).toBe(3.5);
    expect(parseCell('1.26×')).toBe(1.26);
    expect(parseCell('—')).toBeNull();
    expect(parseCell('Centro')).toBeNull();
  });

  it('elige el importe para barras, la participación para la dona e ignora la variación', () => {
    const chart = chartForTable({
      title: 'Ventas por sucursal',
      columns: ['Sucursal', 'Ventas', 'Ingresos', 'Participación', 'Variación'],
      rows: [['Centro', '3', '$600.00', '60.0 %', '+10.0 %'], ['Norte', '2', '$400.00', '40.0 %', '-5.0 %']],
    });
    expect(chart?.bars?.column).toBe('Ingresos');
    expect(chart?.bars?.points.map((p) => p.label)).toEqual(['Centro', 'Norte']);
    expect(chart?.bars?.total).toBe(1000);
    expect(chart?.donut?.column).toBe('Participación');
  });

  it('una tabla sin columnas numéricas no genera gráfica', () => {
    expect(chartForTable({ title: 'Pendientes', columns: ['Folio', 'Título'], rows: [['A-1', 'Revisar']] })).toBeNull();
  });
});

describe('utilidades del reporte', () => {
  it('fechas de negocio sin desfase de zona horaria y nombre de archivo legible', () => {
    expect(businessDate('2026-10-10T00:00:00')).toBe('10/10/2026');
    expect(reportFileName(report)).toBe('Digipac_Ventas_2026-10-10_a_2026-11-08_RPT-SALES-1.pdf');
  });

  it('la huella SHA-256 es estable para los mismos datos', async () => {
    const [a, b] = await Promise.all([reportDigest(report), reportDigest(structuredClone(report))]);
    expect(a).toMatch(/^[0-9a-f]{64}$/);
    expect(a).toBe(b);
  });

  it('los periodos del menú se calculan desde hoy', () => {
    const today = new Date(2026, 10, 8);
    expect(presetRange('last30', today)).toEqual({ from: null, to: null });
    expect(presetRange('last90', today)).toEqual({ from: '2026-08-11', to: '2026-11-08' });
    expect(presetRange('thisMonth', today)).toEqual({ from: '2026-11-01', to: '2026-11-08' });
    expect(presetRange('lastMonth', today)).toEqual({ from: '2026-10-01', to: '2026-10-31' });
  });
});
