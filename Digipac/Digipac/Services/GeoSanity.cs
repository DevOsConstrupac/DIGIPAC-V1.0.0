namespace Digipac.Services;

/// <summary>
/// Filtro de coordenadas antes de rutear. Un pedido con (0,0), fuera de la península o con el punto «por defecto» que
/// ponen los formularios (centro de Mérida o el centro del mapa) hacía que Google trazara un rodeo hacia ese punto falso
/// y el pin quedara encima de otro o en el océano. Esas coordenadas se tratan como ausentes y se vuelve a geocodificar
/// la dirección.
/// </summary>
public static class GeoSanity
{
    /// <summary>Península de Yucatán con margen (Campeche, Yucatán y Quintana Roo).</summary>
    public const double MinLatitude = 17.5, MaxLatitude = 21.9, MinLongitude = -92.6, MaxLongitude = -86.5;

    /// <summary>Radio (≈ 25 m) para considerar que una coordenada es un marcador por defecto.</summary>
    public const double PlaceholderRadiusKm = 0.025;

    /// <summary>Centros por defecto de los mapas y del geocodificador (Plaza Grande, centro de los mapas del front, centroide de Mérida).</summary>
    public static readonly IReadOnlyList<GeoPoint> Placeholders =
    [
        MeridaZoning.Center,
        new(20.9674, -89.5926),
        new(20.97, -89.62),
    ];

    public static bool IsUsable(decimal? latitude, decimal? longitude) => Problem(latitude, longitude) is null;

    public static bool IsUsable(GeoPoint point) => Problem((decimal)point.Latitude, (decimal)point.Longitude) is null;

    public static bool IsPlaceholder(GeoPoint point) =>
        Placeholders.Any(placeholder => MeridaZoning.DistanceKm(placeholder, point) <= PlaceholderRadiusKm);

    /// <summary>Motivo legible de por qué no se usa una coordenada (null = es válida).</summary>
    public static string? Problem(decimal? latitude, decimal? longitude)
    {
        if (latitude is null || longitude is null) return "sin coordenadas";
        var point = new GeoPoint((double)latitude, (double)longitude);
        if (Math.Abs(point.Latitude) < 0.0001 && Math.Abs(point.Longitude) < 0.0001) return "coordenadas (0,0)";
        if (point.Latitude is < MinLatitude or > MaxLatitude || point.Longitude is < MinLongitude or > MaxLongitude)
            return "coordenadas fuera de la península de Yucatán";
        return IsPlaceholder(point) ? "punto por defecto del mapa (no es la dirección real)" : null;
    }
}
