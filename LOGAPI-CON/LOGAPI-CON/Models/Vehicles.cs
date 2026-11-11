namespace LOGAPI_CON.Models;

/// <summary>
/// Representa una unidad de transporte de la flota.
/// </summary>
public sealed class Vehicle
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Capacidad máxima expresada en kilogramos.
    /// </summary>
    public decimal Capacity { get; set; }

    public string Brand { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public string LicensePlate { get; set; } = string.Empty;

    /// <summary>
    /// Indica si la unidad está habilitada administrativamente.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Almacén o sucursal base de la unidad. Null = flota compartida (visible para todas).</summary>
    public int? WarehouseId { get; set; }

    /// <summary>
    /// Indica si la unidad puede recibir una nueva carga.
    /// </summary>
    public bool IsAvailable { get; set; } = true;

    /// <summary>
    /// Motivo operativo de indisponibilidad.
    /// </summary>
    public string? AvailabilityReason { get; set; }

    /// <summary>
    /// Carga activa que bloquea la disponibilidad de la unidad.
    /// </summary>
    public int? CurrentLoadId { get; set; }

    public DateTime? UnavailableSinceUtc { get; set; }

    /// <summary>Identificador del equipo GPS instalado (IMEI/serie). Null mientras no se instale.</summary>
    public string? GpsDeviceId { get; set; }

    public byte[] RowVersion { get; set; } = [];

}
