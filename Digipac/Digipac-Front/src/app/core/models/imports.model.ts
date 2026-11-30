/** Coinciden con api/imports/{kind}. */
export type ImportKind = 'materials' | 'price-lists' | 'customers' | 'branches' | 'stock';

/** Nombre con el que se descarga la plantilla de cada importación. */
export const IMPORT_TEMPLATE_NAMES: Record<ImportKind, string> = {
  materials: 'plantilla-materiales.xlsx',
  'price-lists': 'plantilla-listas-de-precios.xlsx',
  customers: 'plantilla-clientes.xlsx',
  branches: 'plantilla-sucursales.xlsx',
  stock: 'plantilla-inventario-sucursales.xlsx',
};

export interface ImportRowError {
  row: number;
  column: string | null;
  message: string;
}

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
  errors: ImportRowError[];
  recognizedColumns: string[];
}

export const IMPORT_ACCEPTED_EXTENSIONS = ['.xlsx', '.csv'] as const;
export const IMPORT_MAX_BYTES = 10_000_000;

/** La API vuelve a validar. */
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
