namespace LOGAPI_CON.Models;

public class RouteResult
{
    public double TotalDistance { get; set; }
    public double Duration { get; set; }
    public string Polyline { get; set; } = string.Empty;

    /// <summary>
    /// Orden óptimo de las paradas intermedias devuelto por Google
    /// (índices sobre la lista de paradas enviada). Vacío si no hubo optimización.
    /// </summary>
    public List<int> OptimizedStopOrder { get; set; } = [];
}
