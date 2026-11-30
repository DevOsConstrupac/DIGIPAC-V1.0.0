namespace Digipac.Models;

public class RouteStop
{
    public int Sequence { get; set; }
    public int OrderId { get; set; }
    public string Customer { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public decimal Weight { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }

    /// <summary>Zona logística de la parada.</summary>
    public string? Zone { get; set; }

    /// <summary>true si las coordenadas del pedido no servían y se volvieron a geocodificar al planear.</summary>
    public bool Regeocoded { get; set; }
}
