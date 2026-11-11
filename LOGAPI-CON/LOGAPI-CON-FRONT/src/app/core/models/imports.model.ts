/** Tipos de carga masiva (coinciden con `api/imports/{kind}`). */
export type ImportKind = 'materials' | 'price-lists';

export interface ImportRowError {
  /** Número de fila real del archivo (la fila 1 son los encabezados). */
  row: number;
  column: string | null;
  message: string;
}

/**
 * Resultado de una importación. Es "todo o nada": con errores no se guarda ninguna fila
 * (`applied = false`). Con `dryRun` solo se valida.
 */
export interface ImportReport {
  kind: ImportKind;
  fileName: string;
  dryRun: boolean;
  applied: boolean;
  totalRows: number;
  created: number;
  updated: number;
  unchanged: number;
  errorCount: number;
  /** Primeros 200 errores (`errorCount` trae el total). */
  errors: ImportRowError[];
  recognizedColumns: string[];
}

export const IMPORT_ACCEPTED_EXTENSIONS = ['.xlsx', '.csv'] as const;
export const IMPORT_MAX_BYTES = 10_000_000;

/** Validación previa en el navegador (la API vuelve a validar). Devuelve el motivo o `null` si es válido. */
export function validateImportFile(file: Pick<File, 'name' | 'size'> | null | undefined): string | null {
  if (!file) return 'Selecciona un archivo.';
  const name = file.name.toLowerCase();
  if (!IMPORT_ACCEPTED_EXTENSIONS.some((extension) => name.endsWith(extension))) {
    return 'Formato no válido: usa un archivo .xlsx (Excel) o .csv.';
  }
  if (file.size === 0) return 'El archivo está vacío.';
  if (file.size > IMPORT_MAX_BYTES) return 'El archivo excede el máximo de 10 MB.';
  return null;
}
