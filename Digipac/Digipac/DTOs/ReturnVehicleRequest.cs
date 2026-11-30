using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

public sealed class ReturnVehicleRequest
{
    [Range(1, int.MaxValue)]
    public int? ReturnWarehouseId { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [StringLength(300)]
    public string? ReturnLocation
    {
        get => null;
        set
        {
            if (string.IsNullOrWhiteSpace(Notes))
            {
                Notes = value;
            }
        }
    }

    [Range(-90, 90)]
    public decimal? ReturnLatitude { get; set; }

    [Range(-180, 180)]
    public decimal? ReturnLongitude { get; set; }

    // ---- Etapa 4: lectura GPS del dispositivo y cierre previo.
    /// <summary>Precisión (m) de la lectura del dispositivo.</summary>
    [Range(0, 100_000)]
    public decimal? AccuracyMeters { get; set; }

    /// <summary>Momento de la lectura GPS según el dispositivo (UTC).</summary>
    public DateTime? CapturedAt { get; set; }

    /// <summary>Material que regresa sin entregar (obligatorio si quedan pedidos a bordo o entregas parciales).</summary>
    [StringLength(1000)]
    public string? UndeliveredNotes { get; set; }

    /// <summary>Pedidos que el operador confirma que regresan a bordo; deben coincidir con los que el sistema ve sin entregar.</summary>
    public List<int>? DeclaredReturnOrderIds { get; set; }

    /// <summary>Solo Supervisor: motivo para cerrar sin GPS válido o fuera de rango; levanta una incidencia.</summary>
    [StringLength(1000)]
    public string? OverrideReason { get; set; }
}

/// <summary>Punto de la lista de verificación del retorno.</summary>
public sealed record ReturnChecklistItem(string Code, string Label, bool Passed, string? Detail);

/// <summary>Pedido que sigue a bordo y regresará a Logística para reprogramarse.</summary>
public sealed record ReturnOnBoardOrder(int OrderId, string? Folio, string Customer, int Sequence, string Status);

/// <summary>Cierre previo del retorno: qué falta para registrarlo y si la lectura GPS requiere autorización del supervisor.</summary>
public sealed record ReturnChecklistResponse(
    int LoadId,
    int? ArrivalWarehouseId,
    string? ArrivalWarehouseName,
    IReadOnlyList<ReturnChecklistItem> Items,
    IReadOnlyList<ReturnOnBoardOrder> OnBoardOrders,
    bool UndeliveredNotesRequired,
    string GpsStatus,
    string GpsStatusLabel,
    decimal? DistanceMeters,
    decimal? AccuracyMeters,
    int MaxDistanceMeters,
    int MaxAccuracyMeters,
    bool RequiresOverride,
    bool CanOverride,
    bool Ready);
