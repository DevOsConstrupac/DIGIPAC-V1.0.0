namespace Digipac.Models;

public sealed class DeliveryEvidence
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string EvidenceType { get; set; } = "Delivery";
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string? Comments { get; set; }
    public string UploadedByUserId { get; set; } = string.Empty;
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;

    // ---- Migración 014: trazabilidad de la foto (todas opcionales; las evidencias anteriores quedan en null).

    /// <summary>Huella SHA-256 (hex, minúsculas) del archivo guardado: detecta alteraciones y duplicados.</summary>
    public string? Sha256 { get; set; }
    /// <summary>Posición del dispositivo al capturar y su precisión en metros.</summary>
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public decimal? AccuracyMeters { get; set; }
    /// <summary>Hora que reporta el dispositivo al capturar (la del servidor es <see cref="UploadedAtUtc"/>).</summary>
    public DateTime? DeviceCapturedAtUtc { get; set; }
    /// <summary>Carga, número de parada y consolidado vigentes del pedido al subir la foto.</summary>
    public int? LoadId { get; set; }
    public int? StopSequence { get; set; }
    public int? ConsolidationId { get; set; }
    /// <summary>Estatus del pedido al subir la foto.</summary>
    public string? OrderStatusAtUpload { get; set; }
}
