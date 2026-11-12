namespace Digipac.Models;

public sealed class WorkflowNotification
{
    public long Id { get; set; }
    public string RecipientUserId { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public string? Link { get; set; }

    public string? Department { get; set; }

    public bool IsRead { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}
