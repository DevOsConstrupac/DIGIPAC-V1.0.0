namespace Digipac.DTOs;

public sealed record ReportHeader(
    string ReportId,
    string Area,
    string Title,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    DateTime PreviousStart,
    DateTime PreviousEnd,
    DateTime GeneratedAtUtc,
    string GeneratedBy,
    string TimeZone);

public sealed record ReportKpi(string Key, string Label, decimal? Value, string Format, decimal? Previous, decimal? ChangePercent, string? Note = null);

public sealed record ReportTable(string Title, IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows, string? Note = null);

public sealed record ExecutiveReport(ReportHeader Header, IReadOnlyList<ReportKpi> Kpis, IReadOnlyList<ReportTable> Tables, IReadOnlyList<string> Notes);
