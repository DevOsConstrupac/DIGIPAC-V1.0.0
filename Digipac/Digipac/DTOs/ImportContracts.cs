namespace Digipac.DTOs;

public sealed record ImportRowError(int Row, string? Column, string Message);

/// <summary>Todo o nada: si hay errores no se guarda ninguna fila.</summary>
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
