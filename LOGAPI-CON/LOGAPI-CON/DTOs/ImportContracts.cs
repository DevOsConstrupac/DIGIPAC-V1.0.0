namespace LOGAPI_CON.DTOs;

/// <summary>Error de una fila del archivo (número de fila real de Excel/CSV, columna y motivo).</summary>
public sealed record ImportRowError(int Row, string? Column, string Message);

/// <summary>
/// Resultado de una importación masiva. La carga es "todo o nada": si hay errores no se guarda ninguna fila
/// (<see cref="Applied"/> = false) y el reporte indica qué corregir. Con <see cref="DryRun"/> solo se valida.
/// </summary>
public sealed record ImportReport(
    string Kind,
    string FileName,
    bool DryRun,
    bool Applied,
    int TotalRows,
    int Created,
    int Updated,
    int Unchanged,
    int ErrorCount,
    IReadOnlyList<ImportRowError> Errors,
    IReadOnlyList<string> RecognizedColumns);

/// <summary>Acumulador de errores con tope (se cuentan todos, se listan los primeros 200).</summary>
public sealed class ImportErrorList
{
    public const int MaxListed = 200;
    private readonly List<ImportRowError> _items = [];

    public int Count { get; private set; }
    public IReadOnlyList<ImportRowError> Items => _items;

    public void Add(int row, string? column, string message)
    {
        Count++;
        if (_items.Count < MaxListed) _items.Add(new ImportRowError(row, column, message));
    }
}
