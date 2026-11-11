namespace LOGAPI_CON.Models;

/// <summary>
/// Notificación personal. Se genera una por usuario del departamento que recibe la tarea.
/// </summary>
public sealed class WorkflowNotification
{
    public long Id { get; set; }
    public string RecipientUserId { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    /// <summary>Ruta del frontend a la que lleva la notificación.</summary>
    public string? Link { get; set; }

    /// <summary>Rol/departamento que originó el aviso.</summary>
    public string? Department { get; set; }

    public bool IsRead { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}
