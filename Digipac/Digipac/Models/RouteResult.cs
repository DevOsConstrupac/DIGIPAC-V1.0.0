namespace Digipac.Models;

public class RouteResult
{
    public double TotalDistance { get; set; }
    public double Duration { get; set; }
    public string Polyline { get; set; } = string.Empty;

    public List<int> OptimizedStopOrder { get; set; } = [];
}
