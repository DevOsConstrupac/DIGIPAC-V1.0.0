import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, input, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { FileDown, LucideAngularModule } from 'lucide-angular';
import { errorMessage } from '../../core/errors/app-error';
import { ReportArea, reportAreaLabels } from '../../core/models/executive-report.model';
import { ExecutiveReportsService } from '../../core/services/executive-reports';
import { ToastService } from '../../core/services/toast';
import { Spinner } from '../spinner/spinner';
import type { TDocumentDefinitions } from 'pdfmake/interfaces';
import { ReportPdfOptions, buildReportDocument, reportDigest, reportFileName } from './report-pdf';

export type ReportPreset = 'last30' | 'last90' | 'thisMonth' | 'lastMonth' | 'custom';

const iso = (date: Date) =>
  `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;

/** null = lo decide la API (últimos 30 días). */
export function presetRange(preset: ReportPreset, today = new Date()): { from: string | null; to: string | null } {
  const y = today.getFullYear();
  const m = today.getMonth();
  switch (preset) {
    case 'last90': {
      const from = new Date(today);
      from.setDate(from.getDate() - 89);
      return { from: iso(from), to: iso(today) };
    }
    case 'thisMonth': return { from: iso(new Date(y, m, 1)), to: iso(today) };
    case 'lastMonth': return { from: iso(new Date(y, m - 1, 1)), to: iso(new Date(y, m, 0)) };
    default: return { from: null, to: null };
  }
}

@Component({
  selector: 'app-report-button',
  imports: [LucideAngularModule, Spinner],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'report-button',
    '(document:keydown.escape)': 'open.set(false)',
    '(document:click)': 'onDocumentClick($event)',
  },
  template: `
    <button type="button" class="btn" (click)="toggle()" [disabled]="busy()"
            [attr.aria-expanded]="open()" aria-haspopup="dialog" [attr.aria-label]="'Generar reporte PDF de ' + areaLabel()">
      @if (busy()) {
        <app-spinner size="sm" [inline]="true" [hideLabel]="true" label="Generando reporte" />
        Generando…
      } @else {
        <lucide-icon [img]="icon" [size]="16" aria-hidden="true" />
        Reporte PDF
      }
    </button>

    @if (open()) {
      <div class="report-button__panel overlay-surface" role="dialog" [attr.aria-label]="'Reporte ejecutivo de ' + areaLabel()">
        <p class="report-button__title">Reporte ejecutivo · {{ areaLabel() }}</p>
        <fieldset>
          <legend>Periodo</legend>
          @for (option of presets; track option.value) {
            <label class="report-button__option">
              <input type="radio" name="report-preset" [value]="option.value" [checked]="preset() === option.value"
                     (change)="preset.set(option.value)" />
              {{ option.label }}
            </label>
          }
        </fieldset>
        @if (preset() === 'custom') {
          <div class="report-button__dates">
            <label class="field"><span>Desde</span>
              <input type="date" [value]="from()" (change)="from.set($any($event.target).value)" /></label>
            <label class="field"><span>Hasta</span>
              <input type="date" [value]="to()" (change)="to.set($any($event.target).value)" /></label>
          </div>
        }
        <p class="report-button__hint">Compara contra el periodo anterior de igual duración. Incluye constancia de auditoría.</p>
        <button type="button" class="btn btn--primary btn--sm" (click)="generate()" [disabled]="!canGenerate()">
          Generar PDF
        </button>
      </div>
    }
  `,
  styles: `
    :host { position: relative; display: inline-flex; }
    .report-button__panel {
      position: absolute; right: 0; top: calc(100% + 6px); z-index: 30; width: 280px; padding: 14px;
      display: grid; gap: 10px; border: 1px solid var(--border-strong); border-radius: var(--radius-md);
      background: var(--surface-solid); box-shadow: var(--shadow-lg);
    }
    .report-button__title { margin: 0; font-weight: 600; }
    fieldset { margin: 0; padding: 0; border: 0; display: grid; gap: 6px; }
    legend { margin-bottom: 4px; font-size: var(--text-xs, 0.75rem); color: var(--text-subtle); }
    .report-button__option { display: flex; align-items: center; gap: 8px; cursor: pointer; }
    .report-button__dates { display: grid; grid-template-columns: 1fr 1fr; gap: 8px; }
    .report-button__hint { margin: 0; font-size: var(--text-xs, 0.75rem); color: var(--text-subtle); }
    /* Móvil: el botón puede quedar a la izquierda (Inventario) y un panel anclado a la derecha se salía de la pantalla. */
    @media (max-width: 640px) {
      .report-button__panel {
        position: fixed; left: 16px; right: 16px; top: auto; bottom: 16px; width: auto;
        max-height: calc(100dvh - 32px); overflow-y: auto; z-index: 60;
      }
      .report-button__dates { grid-template-columns: 1fr; }
      .report-button__panel .btn { min-height: 44px; }
    }
  `,
})
export class ReportButton {
  private readonly reports = inject(ExecutiveReportsService);
  private readonly toasts = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly area = input.required<ReportArea>();

  protected readonly icon = FileDown;
  protected readonly open = signal(false);
  protected readonly busy = signal(false);
  protected readonly preset = signal<ReportPreset>('last30');
  protected readonly from = signal('');
  protected readonly to = signal('');
  protected readonly areaLabel = computed(() => reportAreaLabels[this.area()]);
  protected readonly presets: { value: ReportPreset; label: string }[] = [
    { value: 'last30', label: 'Últimos 30 días' },
    { value: 'last90', label: 'Últimos 90 días' },
    { value: 'thisMonth', label: 'Mes en curso' },
    { value: 'lastMonth', label: 'Mes anterior' },
    { value: 'custom', label: 'Personalizado' },
  ];
  protected readonly canGenerate = computed(() =>
    !this.busy() && (this.preset() !== 'custom' || (!!this.from() && !!this.to() && this.from() <= this.to())));

  protected toggle(): void {
    this.open.update((value) => !value);
  }

  protected onDocumentClick(event: MouseEvent): void {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node)) this.open.set(false);
  }

  async generate(): Promise<void> {
    if (!this.canGenerate()) return;
    const range = this.preset() === 'custom' ? { from: this.from(), to: this.to() } : presetRange(this.preset());

    this.open.set(false);
    this.busy.set(true);
    try {
      const report = await firstValueFrom(this.reports.get(this.area(), range.from, range.to));
      const [digest, engine, photos] = await Promise.all([reportDigest(report), loadPdfMake(), loadPhotos()]);
      const blob = await renderPdf(engine, buildReportDocument(report, { digest, fonts: engine.families, photos }));
      saveBlob(blob, reportFileName(report));
      this.toasts.success(`Reporte ${report.header.reportId} generado.`);
    } catch (error: unknown) {
      this.toasts.error(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

type PdfMakeStatic = typeof import('pdfmake/build/pdfmake');
type FontFiles = Record<string, { normal: string; bold: string; italics: string; bolditalics: string }>;
interface PdfEngine {
  pdfMake: PdfMakeStatic;
  vfs: Record<string, string>;
  fonts: FontFiles;
  families: NonNullable<ReportPdfOptions['fonts']>;
}

let enginePromise: Promise<PdfEngine> | null = null;
let photosPromise: Promise<ReportPdfOptions['photos']> | null = null;

const ROBOTO_FLEX_FILES = {
  'RobotoFlex-Light.ttf': 'fonts/roboto-flex/RobotoFlex-Light.ttf',
  'RobotoFlex-Regular.ttf': 'fonts/roboto-flex/RobotoFlex-Regular.ttf',
  'RobotoFlex-SemiBold.ttf': 'fonts/roboto-flex/RobotoFlex-SemiBold.ttf',
  'RobotoFlex-Bold.ttf': 'fonts/roboto-flex/RobotoFlex-Bold.ttf',
} as const;

/**
 * El vfs y las fuentes se pasan como argumentos de createPdf: asignarlos a pdfMake.vfs no sirve en pdfmake 0.2.x,
 * porque vfs_fonts registra su propio sistema de archivos con prioridad y sin Roboto Flex.
 */
function loadPdfMake(): Promise<PdfEngine> {
  enginePromise ??= Promise.all([import('pdfmake/build/pdfmake'), import('pdfmake/build/vfs_fonts')]).then(async ([pdfModule, fontsModule]) => {
    const pdfMake = ((pdfModule as { default?: PdfMakeStatic }).default ?? pdfModule) as PdfMakeStatic;
    const bundled = fontsModule as unknown as { default?: unknown; pdfMake?: { vfs?: unknown }; vfs?: unknown };
    const defaultExport = bundled.default as { pdfMake?: { vfs?: unknown } } | undefined;
    const vfs: Record<string, string> = {
      ...((defaultExport?.pdfMake?.vfs ?? bundled.pdfMake?.vfs ?? bundled.vfs ?? bundled.default) as Record<string, string>),
    };
    const fonts: FontFiles = {
      Roboto: { normal: 'Roboto-Regular.ttf', bold: 'Roboto-Medium.ttf', italics: 'Roboto-Italic.ttf', bolditalics: 'Roboto-MediumItalic.ttf' },
    };

    try {
      const entries = await Promise.all(Object.entries(ROBOTO_FLEX_FILES).map(async ([name, url]) => [name, await fetchBase64(url)] as const));
      for (const [name, data] of entries) vfs[name] = data;
      fonts['RobotoFlex'] = { normal: 'RobotoFlex-Regular.ttf', bold: 'RobotoFlex-Bold.ttf', italics: 'RobotoFlex-Regular.ttf', bolditalics: 'RobotoFlex-Bold.ttf' };
      fonts['RobotoFlexLight'] = { normal: 'RobotoFlex-Light.ttf', bold: 'RobotoFlex-SemiBold.ttf', italics: 'RobotoFlex-Light.ttf', bolditalics: 'RobotoFlex-SemiBold.ttf' };
      return { pdfMake, vfs, fonts, families: { body: 'RobotoFlex', light: 'RobotoFlexLight' } };
    } catch {
      // Sin los archivos (despliegue incompleto) el reporte sale igual, con la Roboto de pdfmake.
      return { pdfMake, vfs, fonts, families: { body: 'Roboto', light: 'Roboto' } };
    }
  }).catch((error: unknown) => {
    enginePromise = null; // Permite reintentar si falló la descarga del módulo.
    throw error;
  });
  return enginePromise;
}

async function fetchBase64(url: string): Promise<string> {
  const response = await fetch(url);
  if (!response.ok) throw new Error(`HTTP ${response.status} al cargar ${url}`);
  const bytes = new Uint8Array(await response.arrayBuffer());
  let binary = '';
  for (let i = 0; i < bytes.length; i += 0x8000) binary += String.fromCharCode(...bytes.subarray(i, i + 0x8000));
  return btoa(binary);
}

/**
 * pdfmake lanza sus errores dentro de callbacks asíncronos sin rechazar la promesa: se escuchan los errores
 * globales durante la generación para no mostrar un falso «Reporte generado».
 */
function renderPdf(engine: PdfEngine, doc: TDocumentDefinitions): Promise<Blob> {
  return new Promise<Blob>((resolve, reject) => {
    const fail = (reason: unknown) => {
      cleanup();
      reject(reason instanceof Error ? reason : new Error(`No se pudo generar el PDF: ${String(reason)}`));
    };
    const onError = (event: ErrorEvent) => { event.preventDefault(); fail(event.error ?? event.message); };
    const timer = setTimeout(() => fail('tiempo de espera agotado'), 60_000);
    const cleanup = () => { clearTimeout(timer); window.removeEventListener('error', onError); };
    window.addEventListener('error', onError);
    try {
      engine.pdfMake.createPdf(doc, undefined, engine.fonts, engine.vfs).getBlob((blob: Blob) => { cleanup(); resolve(blob); });
    } catch (error: unknown) {
      fail(error);
    }
  });
}

function saveBlob(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.rel = 'noopener';
  document.body.appendChild(link);
  link.click();
  link.remove();
  setTimeout(() => URL.revokeObjectURL(url), 30_000);
}

function loadPhotos(): Promise<ReportPdfOptions['photos']> {
  photosPromise ??= new Promise<HTMLImageElement>((resolve, reject) => {
    const image = new Image();
    image.onload = () => resolve(image);
    image.onerror = () => reject(new Error('Imagen no disponible'));
    image.src = 'portada.jfif';
  }).then((image) => ({ cover: grayscaleCrop(image, 400, 540), side: grayscaleCrop(image, 260, 400) }))
    .catch(() => undefined);
  return photosPromise;
}

function grayscaleCrop(image: HTMLImageElement, width: number, height: number): string | undefined {
  const scale = 2;
  const canvas = document.createElement('canvas');
  canvas.width = width * scale;
  canvas.height = height * scale;
  const context = canvas.getContext('2d');
  if (!context) return undefined;

  const ratio = Math.max(canvas.width / image.naturalWidth, canvas.height / image.naturalHeight);
  const w = image.naturalWidth * ratio;
  const h = image.naturalHeight * ratio;
  context.drawImage(image, (canvas.width - w) / 2, (canvas.height - h) / 2, w, h);

  const pixels = context.getImageData(0, 0, canvas.width, canvas.height);
  const data = pixels.data;
  for (let i = 0; i < data.length; i += 4) {
    const luma = 0.2126 * data[i] + 0.7152 * data[i + 1] + 0.0722 * data[i + 2];
    const value = Math.max(0, Math.min(255, ((luma - 128) * 1.15 + 128) * 0.6)); // contraste +15 %, brillo 60 %
    data[i] = data[i + 1] = data[i + 2] = value;
  }
  context.putImageData(pixels, 0, 0);
  return canvas.toDataURL('image/jpeg', 0.82);
}
