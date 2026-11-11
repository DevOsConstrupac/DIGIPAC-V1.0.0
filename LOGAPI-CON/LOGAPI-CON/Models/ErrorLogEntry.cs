namespace LOGAPI_CON.Models;

/// <summary>Error técnico (API, interfaz, tiempo real o red) para el Health Dashboard de IT.</summary>
public sealed class ErrorLogEntry
{
    public long Id { get; set; }

    /// <summary>Primera vez que ocurrió (UTC, exacta al milisegundo).</summary>
    public DateTime OccurredAtUtc { get; set; }
    public DateTime LastOccurredAtUtc { get; set; }
    public int OccurrenceCount { get; set; } = 1;

    /// <summary>Api, Ui, Realtime o Network.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Dónde ocurrió: "POST /api/sales/orders", "SalesDashboardPage (/sales-dashboard)", "SignalR /hubs/notifications".</summary>
    public string Location { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ExceptionType { get; set; }
    public string? StackTrace { get; set; }
    public string? CorrelationId { get; set; }

    /// <summary>Versión de la API o del frontend que produjo el error.</summary>
    public string AppVersion { get; set; } = string.Empty;
    public string? UserId { get; set; }
    public string? Username { get; set; }
    public string? UserAgent { get; set; }
    public string? Url { get; set; }
    public int? StatusCode { get; set; }

    /// <summary>Huella para agrupar repeticiones del mismo error.</summary>
    public string Fingerprint { get; set; } = string.Empty;
}
