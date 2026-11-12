import type { Content, ContentTable, TableCell, TDocumentDefinitions } from 'pdfmake/interfaces';
import { ExecutiveReport, LOWER_IS_BETTER, ReportKpi, ReportTable, reportAreaLabels } from '../../core/models/executive-report.model';

export const REPORT_PALETTE = {
  page: '#0A0B0F',
  surface: '#14161D',
  surfaceAlt: '#101218',
  line: '#2A2E39',
  text: '#F5F5F7',
  muted: '#9AA0AC',
  crimson: '#C8102E',
  crimsonSoft: '#E23B4E',
  crimsonDeep: '#5C0716',
  headerFill: '#2A0D14',
  good: '#2FBF71',
  bad: '#FF6B6B',
} as const;

const C = REPORT_PALETTE;

export const SLIDE = { width: 960, height: 540 } as const;
const W = SLIDE.width;
const H = SLIDE.height;
const X0 = 56;
const X1 = W - 56;
const CONTENT_W = X1 - X0;

const KPIS_PER_SLIDE = 4;
const VARIATIONS_PER_SLIDE = 6;
const ROWS_PER_SLIDE = 8;
const NOTES_PER_SLIDE = 6;
const DONUT_COLORS = ['#C8102E', '#E8566A', '#8E0B20', '#F3A0AA', '#5C0716', '#6B7280'];

const currency = new Intl.NumberFormat('es-MX', { style: 'currency', currency: 'MXN', maximumFractionDigits: 2 });
const integer = new Intl.NumberFormat('es-MX', { maximumFractionDigits: 0 });
const decimal = new Intl.NumberFormat('es-MX', { minimumFractionDigits: 1, maximumFractionDigits: 1 });
const ratio = new Intl.NumberFormat('es-MX', { maximumFractionDigits: 2 });

/** ---- Formato y tendencias */

export function formatKpiValue(kpi: Pick<ReportKpi, 'value' | 'format'>, value: number | null = kpi.value): string {
  if (value === null || value === undefined) return 'N/D';
  switch (kpi.format) {
    case 'currency': return currency.format(value);
    case 'percent': return `${decimal.format(value)} %`;
    case 'hours': return `${decimal.format(value)} h`;
    case 'ratio': return `${ratio.format(value)}×`;
    default: return integer.format(value);
  }
}

export interface Trend {
  direction: 'up' | 'down' | 'flat' | 'none';
  /** true = mejora, false = empeora, null = sin juicio (sin base o sin cambio). */
  good: boolean | null;
  label: string;
}

export function trendOf(kpi: ReportKpi): Trend {
  if (kpi.value === null) return { direction: 'none', good: null, label: 'Dato no disponible' };
  if (kpi.changePercent === null) {
    return { direction: 'none', good: null, label: kpi.previous === null ? 'Sin comparativo' : 'Sin base en el periodo anterior' };
  }
  if (kpi.changePercent === 0) return { direction: 'flat', good: null, label: 'Sin cambio vs. periodo anterior' };

  const up = kpi.changePercent > 0;
  const good = LOWER_IS_BETTER.has(kpi.key) ? !up : up;
  return { direction: up ? 'up' : 'down', good, label: `${signedPercent(kpi.changePercent)} vs. periodo anterior` };
}

function signedPercent(value: number): string {
  return `${value > 0 ? '+' : ''}${decimal.format(value)} %`;
}

/** Sin pasar por zonas horarias: son fechas de negocio. */
export function businessDate(value: string): string {
  const [y, m, d] = value.slice(0, 10).split('-');
  return `${d}/${m}/${y}`;
}

function localDateTime(utc: string, timeZone: string): string {
  const date = new Date(/Z|[+-]\d\d:\d\d$/.test(utc) ? utc : `${utc}Z`);
  try {
    return date.toLocaleString('es-MX', { timeZone, dateStyle: 'long', timeStyle: 'short' });
  } catch {
    return date.toLocaleString('es-MX', { dateStyle: 'long', timeStyle: 'short' });
  }
}

export function parseCell(cell: string): number | null {
  const compact = (cell ?? '').trim().replace(/MXN|[$\s,]/g, '').replace(/\u2212/g, '-');
  const match = /^([-+]?\d+(?:\.\d+)?)(%|h|×|d)?$/.exec(compact);
  return match ? Number(match[1]) : null;
}

/** ---- Análisis de tablas para las gráficas */

type ColumnKind = 'currency' | 'percent' | 'number';

interface ChartPoint { label: string; value: number; display: string }

export interface TableChart {
  bars?: { column: string; kind: ColumnKind; points: ChartPoint[]; total: number; count: number };
  donut?: { column: string; points: ChartPoint[] };
}

function columnKind(table: ReportTable, index: number): ColumnKind | null {
  const cells = table.rows.map((row) => row[index] ?? '').filter((cell) => cell.trim() && cell.trim() !== '—');
  if (!cells.length) return null;
  const numeric = cells.filter((cell) => parseCell(cell) !== null);
  if (numeric.length / cells.length < 0.6) return null;
  if (numeric.every((cell) => /\$/.test(cell))) return 'currency';
  if (numeric.every((cell) => /%\s*$/.test(cell))) return 'percent';
  return 'number';
}

export function chartForTable(table: ReportTable): TableChart | null {
  if (table.rows.length < 1 || table.columns.length < 2) return null;
  const candidates = table.columns
    .map((column, index) => ({ column, index, kind: index === 0 ? null : columnKind(table, index) }))
    .filter((c): c is { column: string; index: number; kind: ColumnKind } =>
      c.kind !== null && !/variaci|anterior|cambio/i.test(c.column));
  if (!candidates.length) return null;

  const points = (index: number): ChartPoint[] => table.rows
    .map((row) => ({ label: row[0] ?? '', value: parseCell(row[index] ?? '') ?? 0, display: row[index] ?? '' }));

  const result: TableChart = {};
  const share = candidates.find((c) => c.kind === 'percent' && /particip|%/i.test(c.column))
    ?? candidates.find((c) => c.kind === 'percent' && sharesSumToWhole(points(c.index)));
  if (share && table.rows.length >= 2 && sharesSumToWhole(points(share.index))) {
    const sorted = points(share.index).sort((a, b) => b.value - a.value);
    const head = sorted.slice(0, 5);
    const rest = sorted.slice(5).reduce((sum, p) => sum + p.value, 0);
    result.donut = {
      column: share.column,
      points: rest > 0 ? [...head, { label: 'Otros', value: rest, display: `${decimal.format(rest)} %` }] : head,
    };
  }

  const metric = candidates.find((c) => c.kind === 'currency')
    ?? candidates.find((c) => c.kind === 'number')
    ?? (result.donut ? undefined : candidates.find((c) => c.kind === 'percent'));
  if (metric) {
    const all = points(metric.index);
    result.bars = {
      column: metric.column,
      kind: metric.kind,
      points: [...all].sort((a, b) => b.value - a.value).slice(0, 8),
      total: all.reduce((sum, p) => sum + p.value, 0),
      count: all.length,
    };
  }
  return result.bars || result.donut ? result : null;
}

function sharesSumToWhole(points: ChartPoint[]): boolean {
  const sum = points.reduce((total, p) => total + p.value, 0);
  return points.every((p) => p.value >= 0) && sum >= 80 && sum <= 120;
}

/** ---- Primitivas de dibujo */

interface Fonts { body: string; light: string }

function svg(x: number, y: number, w: number, h: number, body: string): Content {
  return {
    svg: `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">${body}</svg>`,
    width: w, height: h, absolutePosition: { x, y },
  } as Content;
}

function box(x: number, y: number, w: number, content: Content | Content[]): Content {
  return { columns: [{ width: w, stack: Array.isArray(content) ? content : [content] }], absolutePosition: { x, y } } as Content;
}

function rect(x: number, y: number, w: number, h: number, color: string, r = 0): Content {
  return { canvas: [{ type: 'rect', x: 0, y: 0, w, h, r, color }], absolutePosition: { x, y } } as Content;
}

function hline(x: number, y: number, w: number, color: string = C.line, width = 0.6): Content {
  return { canvas: [{ type: 'line', x1: 0, y1: 0, x2: w, y2: 0, lineWidth: width, lineColor: color }], absolutePosition: { x, y } } as Content;
}

function pill(x: number, y: number, label: string, fill: string = C.crimson): Content[] {
  const text = label.toUpperCase();
  const w = Math.round(text.length * 6.4 + 28);
  return [
    rect(x, y, w, 20, fill, 10),
    box(x, y + 6, w, { text, fontSize: 7.5, bold: true, characterSpacing: 1.3, color: '#FFFFFF', alignment: 'center' }),
  ];
}

function slideHeading(fonts: Fonts, tag: string, title: string, subtitle?: string): Content[] {
  return [
    ...pill(X0, 66, tag),
    box(X0, 96, subtitle ? 560 : CONTENT_W, { text: title, font: fonts.light, fontSize: title.length > 38 ? 26 : 32, color: C.text, lineHeight: 1.0 }),
    ...(subtitle ? [box(X1 - 280, 104, 280, { text: subtitle, fontSize: 8.5, color: C.muted, alignment: 'right', lineHeight: 1.25 })] : []),
  ];
}

function glow(cx: number, cy: number, r: number, id: string, strength = 1): string {
  return `<defs><radialGradient id="${id}" cx="50%" cy="50%" r="50%" fx="38%" fy="34%">`
    + `<stop offset="0" stop-color="#F0314E" stop-opacity="${0.95 * strength}"/>`
    + `<stop offset="0.45" stop-color="#B00D29" stop-opacity="${0.85 * strength}"/>`
    + `<stop offset="0.8" stop-color="#4A0613" stop-opacity="${0.55 * strength}"/>`
    + `<stop offset="1" stop-color="#0A0B0F" stop-opacity="0"/></radialGradient></defs>`
    + `<circle cx="${cx}" cy="${cy}" r="${r}" fill="url(#${id})"/>`;
}

function dotGrid(x: number, y: number, cols: number, rows: number, gap = 13): string {
  let dots = '';
  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) dots += `<circle cx="${x + c * gap}" cy="${y + r * gap}" r="1.5"/>`;
  }
  return `<g fill="#FFFFFF" fill-opacity="0.38">${dots}</g>`;
}

function asterisk(cx: number, cy: number, r: number, opacity = 0.7): string {
  const arms = [0, 45, 90, 135].map((deg) => {
    const rad = (deg * Math.PI) / 180;
    const dx = (Math.cos(rad) * r).toFixed(2);
    const dy = (Math.sin(rad) * r).toFixed(2);
    return `M${cx - Number(dx)} ${cy - Number(dy)} L${cx + Number(dx)} ${cy + Number(dy)}`;
  }).join(' ');
  return `<path d="${arms}" stroke="#FFFFFF" stroke-opacity="${opacity}" stroke-width="1.6" stroke-linecap="round" fill="none"/>`;
}

function cross(cx: number, cy: number, r: number, opacity = 0.55): string {
  return `<path d="M${cx - r} ${cy - r} L${cx + r} ${cy + r} M${cx + r} ${cy - r} L${cx - r} ${cy + r}" stroke="#FFFFFF" stroke-opacity="${opacity}" stroke-width="1.4" stroke-linecap="round"/>`;
}

function arrowIcon(x: number, y: number, direction: 'right' | 'up' | 'down' = 'right'): Content {
  const rotate = direction === 'up' ? -45 : direction === 'down' ? 45 : 0;
  return svg(x, y, 24, 24,
    `<circle cx="12" cy="12" r="12" fill="${C.crimson}"/>`
    + `<g transform="rotate(${rotate} 12 12)"><path d="M7 12 H16.5 M12.8 8.2 L16.8 12 L12.8 15.8" stroke="#FFFFFF" stroke-width="1.8" fill="none" stroke-linecap="round" stroke-linejoin="round"/></g>`);
}

function photoPanel(x: number, y: number, w: number, h: number, photo: string | undefined, id: string): Content[] {
  const veil = svg(x, y, w, h,
    `<defs><linearGradient id="${id}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#0A0B0F" stop-opacity="0"/>`
    + `<stop offset="0.65" stop-color="#3A0610" stop-opacity="0.35"/><stop offset="1" stop-color="#0A0B0F" stop-opacity="0.85"/></linearGradient></defs>`
    + `<rect width="${w}" height="${h}" fill="url(#${id})"/>`);
  if (photo) return [{ image: photo, width: w, height: h, absolutePosition: { x, y } } as Content, veil];

  let rings = '';
  for (let i = 0; i < 9; i++) rings += `<circle cx="${w * 0.72}" cy="${h * 0.3}" r="${30 + i * 26}" fill="none" stroke="#FFFFFF" stroke-opacity="${0.16 - i * 0.014}"/>`;
  return [svg(x, y, w, h,
    `<rect width="${w}" height="${h}" fill="${C.surface}"/>${rings}${glow(w * 0.72, h * 0.3, w * 0.42, `${id}g`, 0.9)}`
    + `${dotGrid(18, h - 74, 6, 4)}`), veil];
}

/** ---- Fondo de cada diapositiva */

type SlideKind = 'cover' | 'kpis' | 'variation' | 'chart' | 'table' | 'highlights' | 'audit' | 'notes';

interface Slide { kind: SlideKind; content: Content[] }

const DECOR: Record<SlideKind, string> = {
  cover: glow(-40, 600, 330, 'a') + glow(470, -70, 120, 'b', 0.85) + dotGrid(X0, 466, 8, 3) + asterisk(470, 120, 13),
  kpis: glow(1010, -30, 210, 'a') + glow(-60, 590, 150, 'b', 0.7) + dotGrid(800, 480, 8, 2) + cross(X1 - 6, 74, 6),
  variation: glow(1000, 560, 260, 'a') + glow(-40, -40, 110, 'b', 0.6) + dotGrid(X0, 472, 7, 2) + asterisk(X1 - 12, 76, 11),
  chart: glow(-70, -60, 170, 'a', 0.85) + glow(1010, 560, 200, 'b') + dotGrid(X0, 476, 6, 2) + cross(X1 - 6, 74, 6),
  table: glow(1000, -40, 150, 'a', 0.8) + dotGrid(X0, 476, 6, 2) + cross(X1 - 6, 74, 5),
  highlights: glow(-60, 580, 230, 'a') + glow(990, -20, 120, 'b', 0.7) + dotGrid(800, 478, 8, 2) + asterisk(X1 - 12, 88, 11),
  audit: glow(1010, 580, 220, 'a', 0.85) + dotGrid(X0, 482, 7, 2) + asterisk(X1 - 12, 76, 11),
  notes: glow(1010, 580, 180, 'a', 0.7) + dotGrid(X0, 482, 7, 2),
};

function slideChrome(kind: SlideKind, page: number, total: number, breadcrumb: string, year: string, folio: string): Content[] {
  return [
    { canvas: [{ type: 'rect', x: 0, y: 0, w: W, h: H, color: C.page }], absolutePosition: { x: 0, y: 0 } } as Content,
    svg(0, 0, W, H, DECOR[kind]),
    box(X0, 22, 640, { text: breadcrumb, fontSize: 7, characterSpacing: 1.6, color: C.muted }),
    box(X1 - 200, 22, 200, { text: year, fontSize: 7, characterSpacing: 1.6, color: C.muted, alignment: 'right' }),
    hline(X0, 38, CONTENT_W, C.crimson, 0.9),
    box(X0, H - 28, 560, { text: `Folio ${folio}   ·   Confidencial, uso interno`, fontSize: 6.5, color: C.muted, characterSpacing: 0.4 }),
    box(X1 - 120, H - 30, 120, {
      text: [{ text: String(page).padStart(2, '0'), color: C.text, bold: true }, { text: ` / ${String(total).padStart(2, '0')}`, color: C.muted }],
      fontSize: 8, alignment: 'right',
    }),
  ];
}

/** ---- Diapositivas */

function coverSlide(report: ExecutiveReport, fonts: Fonts, photo?: string): Slide {
  const h = report.header;
  const area = reportAreaLabels[h.area] ?? h.area;
  const meta: [string, string][] = [
    ['Folio', h.reportId],
    ['Generado por', h.generatedBy],
    ['Generado el', localDateTime(h.generatedAtUtc, h.timeZone)],
  ];
  return {
    kind: 'cover',
    content: [
      ...photoPanel(560, 0, 400, H, photo, 'cv'),
      svg(500, 0, 120, H, `<defs><linearGradient id="fd" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="${C.page}" stop-opacity="1"/><stop offset="1" stop-color="${C.page}" stop-opacity="0"/></linearGradient></defs><rect width="120" height="${H}" fill="url(#fd)"/>`),
      ...pill(X0, 128, area),
      box(X0, 166, 480, { text: h.title, font: fonts.light, fontSize: h.title.length > 34 ? 38 : 46, color: C.text, lineHeight: 1.02 }),
      box(X0, 300, 460, {
        text: [
          { text: 'Periodo  ', color: C.muted },
          { text: `${businessDate(h.periodStart)} – ${businessDate(h.periodEnd)}`, color: C.text, bold: true },
        ],
        fontSize: 12,
      }),
      box(X0, 320, 460, {
        text: `Comparado con ${businessDate(h.previousStart)} – ${businessDate(h.previousEnd)} (periodo anterior de igual duración)`,
        fontSize: 9, color: C.muted,
      }),
      hline(X0, 372, 440, C.line),
      ...meta.flatMap(([label, value], i): Content[] => [
        box(X0 + i * 150, 386, 140, [
          { text: label.toUpperCase(), fontSize: 6.5, characterSpacing: 1.2, color: C.muted },
          { text: value, fontSize: 8.5, color: C.text, margin: [0, 4, 0, 0] },
        ]),
      ]),
    ],
  };
}

function kpiCard(kpi: ReportKpi, x: number, y: number, w: number, h: number, fonts: Fonts, id: string): Content[] {
  const available = kpi.value !== null;
  const trend = trendOf(kpi);
  const top = available ? '#E3223F' : '#2A2E39';
  const mid = available ? '#9E0C24' : '#1A1D25';
  const value = formatKpiValue(kpi);
  const status = trend.good === null ? { text: 'SIN JUICIO', color: C.muted } : trend.good ? { text: 'MEJORA', color: C.good } : { text: 'ATENCIÓN', color: C.bad };
  const statusW = status.text.length * 6 + 22;

  return [
    svg(x, y, w, h,
      `<defs><linearGradient id="${id}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${top}"/>`
      + `<stop offset="0.5" stop-color="${mid}"/><stop offset="1" stop-color="#16070B"/></linearGradient></defs>`
      + `<rect width="${w}" height="${h}" rx="18" fill="url(#${id})"/>`
      + `<rect x="0.5" y="0.5" width="${w - 1}" height="${h - 1}" rx="18" fill="none" stroke="#FFFFFF" stroke-opacity="0.08"/>`
      + `<line x1="22" y1="30" x2="22" y2="${h * 0.42}" stroke="#FFFFFF" stroke-opacity="0.55" stroke-width="1"/>`
      + `<circle cx="22" cy="26" r="4" fill="#FFFFFF"/>`),
    box(x + 36, y + 21, w - 54, { text: kpi.label.toUpperCase(), fontSize: 7.5, bold: true, characterSpacing: 1, color: '#FFFFFF', lineHeight: 1.2 }),
    box(x + 22, y + h * 0.5, w - 40, { text: value, font: fonts.light, fontSize: value.length > 12 ? 20 : value.length > 8 ? 25 : 32, color: '#FFFFFF' }),
    box(x + 22, y + h * 0.5 + 40, w - 40, { text: trend.label, fontSize: 8, color: '#FFFFFF', opacity: 0.85, lineHeight: 1.2 }),
    box(x + 22, y + h * 0.5 + 70, w - 40, {
      text: kpi.previous !== null && available ? `Anterior: ${formatKpiValue(kpi, kpi.previous)}` : kpi.note ?? ' ',
      fontSize: 7.5, color: '#FFFFFF', opacity: 0.7, lineHeight: 1.2,
    }),
    rect(x + 22, y + h - 38, statusW, 18, '#0A0B0F', 9),
    box(x + 22, y + h - 33, statusW, { text: status.text, fontSize: 6.5, bold: true, characterSpacing: 1, color: status.color, alignment: 'center' }),
  ];
}

function kpiSlides(report: ExecutiveReport, fonts: Fonts): Slide[] {
  const slides: Slide[] = [];
  const pages = Math.ceil(report.kpis.length / KPIS_PER_SLIDE);
  const perSlide = Math.ceil(report.kpis.length / Math.max(pages, 1));
  for (let i = 0; i < report.kpis.length; i += perSlide) {
    const chunk = report.kpis.slice(i, i + perSlide);
    const gap = 18;
    const w = (CONTENT_W - gap * (perSlide - 1)) / perSlide;
    const page = Math.floor(i / perSlide);
    slides.push({
      kind: 'kpis',
      content: [
        ...slideHeading(fonts, 'Resumen', pages > 1 ? `Indicadores clave · ${page + 1}/${pages}` : 'Indicadores clave',
          'Valores del periodo actual contra el periodo anterior de igual duración.'),
        ...chunk.flatMap((kpi, j) => kpiCard(kpi, X0 + j * (w + gap), 168, w, 300, fonts, `k${j}`)),
      ],
    });
  }
  return slides;
}

function variationSlides(report: ExecutiveReport, fonts: Fonts): Slide[] {
  const withChange = report.kpis.filter((kpi) => kpi.value !== null && kpi.changePercent !== null);
  if (!withChange.length) return [];
  const sorted = [...withChange].sort((a, b) => Math.abs(a.changePercent!) - Math.abs(b.changePercent!));
  const max = Math.max(...sorted.map((kpi) => Math.abs(kpi.changePercent!)), 1);
  const slides: Slide[] = [];

  for (let i = 0; i < sorted.length; i += VARIATIONS_PER_SLIDE) {
    const chunk = sorted.slice(i, i + VARIATIONS_PER_SLIDE);
    const rowH = Math.min(52, 300 / chunk.length);
    const barX = 236;
    const barMax = 360;
    slides.push({
      kind: 'variation',
      content: [
        ...slideHeading(fonts, 'Comparativo', 'Variación vs. periodo anterior',
          'Magnitud del cambio de cada indicador. El color del punto indica si el cambio es favorable.'),
        ...chunk.flatMap((kpi, j): Content[] => {
          const y = 172 + j * rowH;
          const change = kpi.changePercent!;
          const trend = trendOf(kpi);
          const barW = Math.max(18, (Math.abs(change) / max) * barMax);
          const dot = trend.good === null ? C.muted : trend.good ? C.good : C.bad;
          return [
            box(X0, y + 2, 170, { text: signedPercent(change), font: fonts.light, fontSize: 24, color: C.text }),
            svg(barX, y + 6, barW, 22,
              `<defs><linearGradient id="v${j}" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#6E0A1C"/><stop offset="1" stop-color="${C.crimson}"/></linearGradient></defs>`
              + `<rect width="${barW}" height="22" rx="3" fill="url(#v${j})"/>`),
            svg(barX + barW + 14, y + 13, 8, 8, `<circle cx="4" cy="4" r="4" fill="${dot}"/>`),
            box(barX + barW + 28, y + 5, X1 - (barX + barW + 28), [
              { text: kpi.label, fontSize: 10, color: C.text },
              { text: `Anterior ${formatKpiValue(kpi, kpi.previous)}   ·   Actual ${formatKpiValue(kpi)}`, fontSize: 7.5, color: C.muted, margin: [0, 2, 0, 0] },
            ]),
            ...(j < chunk.length - 1 ? [hline(X0, y + rowH - 4, CONTENT_W, '#1C1F28', 0.5)] : []),
          ];
        }),
      ],
    });
  }
  return slides;
}

function barChart(chart: NonNullable<TableChart['bars']>, x: number, y: number, w: number, h: number): Content[] {
  const n = chart.points.length;
  const rowH = Math.min(36, h / n);
  const labelW = Math.min(150, w * 0.34);
  const valueW = 90;
  const trackW = w - labelW - valueW - 12;
  const max = Math.max(...chart.points.map((p) => p.value), 0) || 1;
  const items: Content[] = [];
  chart.points.forEach((point, i) => {
    const cy = y + i * rowH;
    const barW = Math.max(3, (Math.max(point.value, 0) / max) * trackW);
    items.push(
      box(x, cy + rowH / 2 - 6, labelW - 10, { text: point.label, fontSize: 8.5, color: C.text, noWrap: true }),
      svg(x + labelW, cy + rowH / 2 - 7, trackW, 14,
        `<defs><linearGradient id="b${i}" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#6E0A1C"/><stop offset="1" stop-color="${i === 0 ? C.crimsonSoft : C.crimson}"/></linearGradient></defs>`
        + `<rect width="${trackW}" height="14" rx="2" fill="#FFFFFF" fill-opacity="0.05"/>`
        + `<rect width="${barW}" height="14" rx="2" fill="url(#b${i})"/>`),
      box(x + labelW + barW + 8, cy + rowH / 2 - 6, valueW, { text: point.display, fontSize: 8.5, color: i === 0 ? C.text : C.muted, bold: i === 0 }),
    );
  });
  return items;
}

function donutPath(cx: number, cy: number, r: number, inner: number, start: number, end: number): string {
  const p = (radius: number, angle: number) => `${(cx + radius * Math.cos(angle)).toFixed(2)} ${(cy + radius * Math.sin(angle)).toFixed(2)}`;
  const large = end - start > Math.PI ? 1 : 0;
  return `M${p(r, start)} A${r} ${r} 0 ${large} 1 ${p(r, end)} L${p(inner, end)} A${inner} ${inner} 0 ${large} 0 ${p(inner, start)} Z`;
}

function donutChart(chart: NonNullable<TableChart['donut']>, x: number, y: number, w: number, fonts: Fonts): Content[] {
  const size = Math.min(w, 170);
  const r = size / 2;
  const inner = r * 0.62;
  const total = chart.points.reduce((sum, p) => sum + p.value, 0) || 1;
  let angle = -Math.PI / 2;
  let paths = '';
  chart.points.forEach((point, i) => {
    const sweep = (point.value / total) * Math.PI * 2;
    const end = angle + Math.min(sweep, Math.PI * 2 - 0.0001);
    if (sweep > 0) paths += `<path d="${donutPath(r, r, r, inner, angle, end)}" fill="${DONUT_COLORS[i % DONUT_COLORS.length]}" stroke="${C.page}" stroke-width="1.5"/>`;
    angle += sweep;
  });
  const ox = x + (w - size) / 2;
  const leader = chart.points[0];
  return [
    svg(ox, y, size, size, paths),
    box(ox, y + r - 16, size, { text: leader ? leader.display : '', font: fonts.light, fontSize: 18, color: C.text, alignment: 'center' }),
    box(ox + 20, y + r + 6, size - 40, { text: leader ? leader.label : '', fontSize: 7, color: C.muted, alignment: 'center', noWrap: true }),
    ...chart.points.flatMap((point, i): Content[] => [
      rect(x, y + size + 16 + i * 15, 8, 8, DONUT_COLORS[i % DONUT_COLORS.length], 2),
      box(x + 14, y + size + 15 + i * 15, w - 70, { text: point.label, fontSize: 7.5, color: C.text, noWrap: true }),
      box(x + w - 56, y + size + 15 + i * 15, 56, { text: point.display, fontSize: 7.5, color: C.muted, alignment: 'right' }),
    ]),
  ];
}

function insightsFor(chart: TableChart): string[] {
  const lines: string[] = [];
  const bars = chart.bars;
  if (bars && bars.points.length) {
    const [first] = bars.points;
    const last = bars.points[bars.points.length - 1];
    lines.push(`${first.label} encabeza ${bars.column.toLowerCase()} con ${first.display}.`);
    if (bars.kind !== 'percent' && bars.total > 0 && bars.count > 3) {
      const top3 = bars.points.slice(0, 3).reduce((sum, p) => sum + Math.max(p.value, 0), 0);
      lines.push(`Los 3 primeros concentran ${decimal.format((top3 / bars.total) * 100)} % del total.`);
    }
    if (bars.kind === 'currency') lines.push(`Total del periodo: ${currency.format(bars.total)}.`);
    else if (bars.kind === 'number') lines.push(`Total del periodo: ${integer.format(bars.total)}.`);
    if (bars.points.length > 1) lines.push(`Menor valor mostrado: ${last.label} (${last.display}).`);
  }
  if (chart.donut?.points.length) {
    const lead = chart.donut.points[0];
    lines.push(`${lead.label} tiene la mayor ${chart.donut.column.toLowerCase()}: ${lead.display}.`);
  }
  return lines.slice(0, 4);
}

function insightList(lines: string[], x: number, y: number, w: number): Content[] {
  return lines.flatMap((line, i): Content[] => {
    const cy = y + i * 62;
    return [
      arrowIcon(x, cy, 'right'),
      box(x + 36, cy + 3, w - 36, { text: line, fontSize: 9, color: C.text, lineHeight: 1.25 }),
      hline(x, cy + 50, w, C.line, 0.5),
    ];
  });
}

function chartSlide(table: ReportTable, chart: TableChart, fonts: Fonts): Slide {
  const insights = insightsFor(chart);
  const chartX = 316;
  const chartW = X1 - chartX;
  const content: Content[] = [
    ...slideHeading(fonts, 'Análisis', table.title,
      chart.bars ? `Gráfica de ${chart.bars.column.toLowerCase()}${chart.bars.count > chart.bars.points.length ? ` · ${chart.bars.points.length} principales de ${chart.bars.count}` : ''}.` : undefined),
    ...insightList(insights, X0, 172, 228),
  ];
  if (chart.bars && chart.donut) {
    content.push(...barChart(chart.bars, chartX, 176, chartW - 230, 290));
    content.push(...donutChart(chart.donut, X1 - 196, 168, 196, fonts));
  } else if (chart.bars) {
    content.push(...barChart(chart.bars, chartX, 176, chartW, 290));
  } else if (chart.donut) {
    content.push(...donutChart(chart.donut, chartX + (chartW - 260) / 2, 160, 260, fonts));
  }
  return { kind: 'chart', content };
}

export function reportTable(table: ReportTable, rows: string[][] = table.rows): ContentTable {
  const numericColumn = table.columns.map((_, index) => index > 0 && columnKind({ ...table, rows: table.rows }, index) !== null);
  const header: TableCell[] = table.columns.map((column, index) => ({
    text: column.toUpperCase(), color: C.muted, bold: true, fontSize: 7, characterSpacing: 0.8,
    alignment: numericColumn[index] ? 'right' : 'left', margin: [6, 4, 6, 7],
  }));
  const body: TableCell[][] = rows.length
    ? rows.map((row) => row.map((cell, index): TableCell => ({
        text: cell, color: index === 0 ? C.text : '#C9CDD5', fontSize: 9,
        alignment: numericColumn[index] ? 'right' : 'left', margin: [6, 7, 6, 7],
      })))
    : [[
        { text: 'Sin registros en el periodo.', colSpan: table.columns.length, color: C.muted, italics: true, fontSize: 9, margin: [6, 12, 6, 12] },
        ...Array.from({ length: table.columns.length - 1 }, (): TableCell => ({ text: '' })),
      ]];

  return {
    table: {
      headerRows: 1,
      widths: table.columns.map((_, index) => (index === flexibleColumn(table, numericColumn) ? '*' : 'auto')),
      body: [header, ...body],
    },
    layout: {
      hLineWidth: (i: number) => (i === 0 ? 0 : i === 1 ? 1.2 : 0.5),
      hLineColor: (i: number) => (i === 1 ? C.crimson : C.line),
      vLineWidth: () => 0,
      fillColor: () => null,
    },
  } as ContentTable;
}

function flexibleColumn(table: ReportTable, numericColumn: boolean[]): number {
  let best = 0;
  let bestLength = -1;
  table.columns.forEach((column, index) => {
    if (numericColumn[index]) return;
    const cells = table.rows.map((row) => (row[index] ?? '').length);
    const average = cells.length ? cells.reduce((sum, n) => sum + n, 0) / cells.length : column.length;
    if (average > bestLength) { best = index; bestLength = average; }
  });
  return best;
}

/** Filas por diapositiva según lo largo del texto, para que ninguna tabla se salga del lienzo. */
function rowsPerSlide(table: ReportTable): number {
  const longest = Math.max(0, ...table.rows.flat().map((cell) => (cell ?? '').length));
  return longest > 110 ? 5 : longest > 75 ? 6 : ROWS_PER_SLIDE;
}

function tableSlides(table: ReportTable, fonts: Fonts): Slide[] {
  const chunks: string[][][] = [];
  const size = rowsPerSlide(table);
  for (let i = 0; i < Math.max(table.rows.length, 1); i += size) chunks.push(table.rows.slice(i, i + size));
  return chunks.map((rows, i): Slide => ({
    kind: 'table',
    content: [
      ...slideHeading(fonts, 'Detalle', chunks.length > 1 ? `${table.title} · ${i + 1}/${chunks.length}` : table.title,
        `${table.rows.length} ${table.rows.length === 1 ? 'registro' : 'registros'} en el periodo.`),
      box(X0, 160, CONTENT_W, reportTable(table, rows)),
      ...(table.note && i === chunks.length - 1 ? [box(X0, 470, CONTENT_W, { text: table.note, fontSize: 7.5, italics: true, color: C.muted })] : []),
    ],
  }));
}

interface Highlight { title: string; detail: string; direction: 'right' | 'up' | 'down' }

function highlightsFor(report: ExecutiveReport, charts: { table: ReportTable; chart: TableChart }[]): Highlight[] {
  const items: Highlight[] = [];
  const judged = report.kpis.filter((kpi) => kpi.value !== null && kpi.changePercent !== null && kpi.changePercent !== 0);
  const best = judged.filter((kpi) => trendOf(kpi).good).sort((a, b) => Math.abs(b.changePercent!) - Math.abs(a.changePercent!))[0];
  const worst = judged.filter((kpi) => trendOf(kpi).good === false).sort((a, b) => Math.abs(b.changePercent!) - Math.abs(a.changePercent!))[0];
  if (best) items.push({ title: `Mejora: ${best.label}`, detail: `${trendOf(best).label}. Actual ${formatKpiValue(best)}, antes ${formatKpiValue(best, best.previous)}.`, direction: 'up' });
  if (worst) items.push({ title: `Atención: ${worst.label}`, detail: `${trendOf(worst).label}. Actual ${formatKpiValue(worst)}, antes ${formatKpiValue(worst, worst.previous)}.`, direction: 'down' });
  for (const { table, chart } of charts.slice(0, 2)) {
    const lead = chart.bars?.points[0];
    if (lead) items.push({ title: table.title, detail: `${lead.label} encabeza ${chart.bars!.column.toLowerCase()} con ${lead.display}.`, direction: 'right' });
  }
  const missing = report.kpis.filter((kpi) => kpi.value === null).map((kpi) => kpi.label);
  if (missing.length) items.push({ title: 'Datos no disponibles', detail: missing.join(', ') + '.', direction: 'right' });
  for (const note of report.notes) {
    if (items.length >= 5) break;
    items.push({ title: 'Nota', detail: note, direction: 'right' });
  }
  return items.slice(0, 5);
}

function highlightsSlide(report: ExecutiveReport, charts: { table: ReportTable; chart: TableChart }[], fonts: Fonts, photo?: string): Slide {
  const items = highlightsFor(report, charts);
  const listX = 360;
  const listW = X1 - listX;
  return {
    kind: 'highlights',
    content: [
      ...photoPanel(X0, 70, 260, 400, photo, 'hl'),
      ...pill(X0 + 18, 420, 'Hallazgos'),
      box(X0 + 18, 444, 230, { text: 'Lo más relevante del periodo', font: fonts.light, fontSize: 14, color: '#FFFFFF' }),
      box(listX, 70, listW, { text: 'Lo más relevante', font: fonts.light, fontSize: 30, color: C.text }),
      ...(items.length
        ? items.flatMap((item, i): Content[] => {
            const y = 132 + i * 66;
            return [
              arrowIcon(listX, y + 2, item.direction),
              box(listX + 40, y, listW - 40, [
                { text: item.title, fontSize: 11, color: C.text },
                { text: item.detail, fontSize: 8.5, color: C.muted, margin: [0, 3, 0, 0], lineHeight: 1.2 },
              ]),
              hline(listX, y + 54, listW, C.line, 0.5),
            ];
          })
        : [box(listX, 140, listW, { text: 'Sin variaciones relevantes en el periodo.', fontSize: 10, color: C.muted })]),
    ],
  };
}

function auditNotes(report: ExecutiveReport): string[] {
  return [...report.kpis.filter((kpi) => kpi.note).map((kpi) => `${kpi.label}: ${kpi.note}`), ...report.notes];
}

function notesList(notes: string[], x: number, y: number, w: number): Content {
  return box(x, y, w, {
    ul: notes.map((note) => ({ text: note, color: '#C9CDD5', fontSize: 8, margin: [0, 0, 0, 6], lineHeight: 1.2 })),
    markerColor: C.crimson,
  } as Content);
}

function auditSlides(report: ExecutiveReport, digest: string, fonts: Fonts): Slide[] {
  const h = report.header;
  const rows: [string, string][] = [
    ['Folio del reporte', h.reportId],
    ['Área', reportAreaLabels[h.area] ?? h.area],
    ['Periodo analizado', `${businessDate(h.periodStart)} – ${businessDate(h.periodEnd)}`],
    ['Periodo comparativo', `${businessDate(h.previousStart)} – ${businessDate(h.previousEnd)}`],
    ['Generado por', h.generatedBy],
    ['Fecha de generación', `${localDateTime(h.generatedAtUtc, h.timeZone)} (${h.timeZone})`],
    ['Huella SHA-256 de los datos', digest || 'No disponible en este navegador'],
    ['Fuente', 'API Digipac · cálculo en servidor sobre los registros operativos vigentes'],
  ];
  const notes = auditNotes(report);
  const first = notes.slice(0, NOTES_PER_SLIDE);
  const slides: Slide[] = [{
    kind: 'audit',
    content: [
      ...slideHeading(fonts, 'Auditoría', 'Constancia de auditoría'),
      box(X0, 160, 520, {
        table: {
          widths: [140, '*'],
          body: rows.map(([key, value]): TableCell[] => [
            { text: key.toUpperCase(), color: C.muted, fontSize: 6.5, bold: true, characterSpacing: 0.8, margin: [0, 7, 8, 7] },
            { text: value, color: C.text, fontSize: 8.5, margin: [0, 6, 0, 6] },
          ]),
        },
        layout: { hLineWidth: (i: number) => (i === 0 ? 0 : 0.5), hLineColor: () => C.line, vLineWidth: () => 0 },
      } as Content),
      box(612, 160, X1 - 612, { text: 'Metodología y notas', fontSize: 11, color: C.text }),
      hline(612, 180, X1 - 612, C.crimson, 0.9),
      notesList(first.length ? first : ['Sin notas adicionales.'], 612, 192, X1 - 612),
      box(X0, 452, CONTENT_W, {
        text: 'Para verificar la integridad, vuelva a generar el reporte con el mismo periodo: la huella coincide si los datos no cambiaron.',
        fontSize: 7.5, italics: true, color: C.muted,
      }),
    ],
  }];
  for (let i = NOTES_PER_SLIDE; i < notes.length; i += NOTES_PER_SLIDE * 2) {
    slides.push({
      kind: 'notes',
      content: [
        ...slideHeading(fonts, 'Auditoría', 'Metodología y notas (continuación)'),
        notesList(notes.slice(i, i + NOTES_PER_SLIDE * 2), X0, 160, CONTENT_W),
      ],
    });
  }
  return slides;
}

/** ---- Documento */

export interface ReportPdfOptions {
  digest?: string;
  fonts?: { body: string; light?: string };
  photos?: { cover?: string; side?: string };
}

export function buildReportDocument(report: ExecutiveReport, options: ReportPdfOptions = {}): TDocumentDefinitions {
  const h = report.header;
  const area = reportAreaLabels[h.area] ?? h.area;
  const fonts: Fonts = { body: options.fonts?.body ?? 'Roboto', light: options.fonts?.light ?? options.fonts?.body ?? 'Roboto' };
  const charts = report.tables
    .map((table) => ({ table, chart: chartForTable(table) }))
    .filter((entry): entry is { table: ReportTable; chart: TableChart } => entry.chart !== null);

  const slides: Slide[] = [
    coverSlide(report, fonts, options.photos?.cover),
    ...kpiSlides(report, fonts),
    ...variationSlides(report, fonts),
    ...report.tables.flatMap((table) => {
      const chart = charts.find((entry) => entry.table === table)?.chart;
      return [...(chart ? [chartSlide(table, chart, fonts)] : []), ...tableSlides(table, fonts)];
    }),
    highlightsSlide(report, charts, fonts, options.photos?.side),
    ...auditSlides(report, options.digest ?? '', fonts),
  ];

  const breadcrumb = ['CONSTRUPAC', 'DIGIPAC', area, 'REPORTE EJECUTIVO'].map((part) => part.toUpperCase()).join('   |   ');
  const year = h.periodEnd.slice(0, 4);

  return {
    pageSize: { width: W, height: H },
    pageOrientation: 'landscape',
    pageMargins: [0, 0, 0, 0],
    info: {
      title: `${h.title} · ${h.reportId}`,
      author: 'Digipac',
      subject: `${area} · ${businessDate(h.periodStart)} – ${businessDate(h.periodEnd)}`,
      creator: 'Digipac · motor de reportes ejecutivos',
      keywords: `digipac, reporte, ${h.area}, ${h.reportId}`,
    },
    background: (page: number) => slideChrome(slides[page - 1]?.kind ?? 'table', page, slides.length, breadcrumb, year, h.reportId),
    defaultStyle: { font: fonts.body, color: C.text, fontSize: 9, lineHeight: 1.15 },
    content: slides.map((slide, i) => ({ stack: slide.content, ...(i > 0 ? { pageBreak: 'before' as const } : {}) })),
  };
}

export function reportFileName(report: ExecutiveReport): string {
  const area = (reportAreaLabels[report.header.area] ?? report.header.area)
    .normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/[^A-Za-z0-9]+/g, '-').replace(/^-|-$/g, '');
  return `Digipac_${area}_${report.header.periodStart.slice(0, 10)}_a_${report.header.periodEnd.slice(0, 10)}_${report.header.reportId}.pdf`;
}

/** Cadena vacía si el navegador no soporta Web Crypto. */
export async function reportDigest(report: ExecutiveReport): Promise<string> {
  const subtle = globalThis.crypto?.subtle;
  if (!subtle) return '';
  const bytes = new TextEncoder().encode(JSON.stringify(report));
  const hash = await subtle.digest('SHA-256', bytes);
  return Array.from(new Uint8Array(hash), (b) => b.toString(16).padStart(2, '0')).join('');
}
