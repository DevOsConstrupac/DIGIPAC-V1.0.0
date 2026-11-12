namespace Digipac.Models;

public sealed class ErrorLogEntry
{
    public long Id { get; set; }

    public DateTime OccurredAtUtc { get; set; }
    public DateTime LastOccurredAtUtc { get; set; }
    public int OccurrenceCount { get; set; } = 1;

    public string Source { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ExceptionType { get; set; }
    public string? StackTrace { get; set; }
    public string? CorrelationId { get; set; }

    public string AppVersion { get; set; } = string.Empty;
    public string? UserId { get; set; }
    public string? Username { get; set; }
    public string? UserAgent { get; set; }
    public string? Url { get; set; }
    public int? StatusCode { get; set; }

    public string Fingerprint { get; set; } = string.Empty;
}
