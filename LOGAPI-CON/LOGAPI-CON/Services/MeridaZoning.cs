using System.Globalization;

namespace LOGAPI_CON.Services;

public readonly record struct GeoPoint(double Latitude, double Longitude);

/// <summary>Zona logística con su geometría (para el mapa) y radio de operación sugerido.</summary>
public sealed record LogisticsZone(
    string Code,
    string Name,
    double FromBearing,
    double ToBearing,
    double InnerRadiusKm,
    double OuterRadiusKm,
    double SuggestedRadiusKm,
    GeoPoint Hub);

public sealed record ZoneClassification(
    string Zone,
    string ZoneName,
    bool OutsideMerida,
    double DistanceFromCenterKm,
    double DistanceOutsideRingKm,
    decimal Surcharge);

public sealed record OutsideMeridaFee(decimal BaseFee, decimal PerKm);

/// <summary>
/// División logística de Mérida dentro del Anillo Periférico (Lic. Manuel Berzunza):
/// <list type="bullet">
/// <item><b>Centro</b>: hasta 2.5 km de la Plaza Grande (Centro Histórico y primer cuadro).</item>
/// <item><b>Ocho sectores</b> por rumbo desde la Plaza Grande, de 45° cada uno, entre los 2.5 km y el periférico:
/// Norte, Noreste, Este, Sureste, Sur, Suroeste, Oeste y Noroeste.</item>
/// <item><b>Fuera de Mérida</b>: todo lo que queda fuera del periférico. Aplica un cargo extra parametrizable
/// (<c>Logistics:OutsideMerida</c>): cuota base + cuota por km de distancia al periférico.</item>
/// </list>
/// El trazo del periférico es una aproximación de 16 vértices sobre el anillo (error típico &lt; 400 m);
/// puede reemplazarse con un trazo exacto en <c>Logistics:PeriferricoPolygon</c> ("lat,lng;lat,lng;…").
/// Radio sugerido de cada sector = mitad de su ancho radial (centro → periférico − 2.5 km), es decir, el radio
/// del círculo que una unidad cubre desde el punto medio del sector sin cruzar a otro.
/// </summary>
public sealed class MeridaZoning
{
    public const string CentroCode = "CENTRO";
    public const string OutsideCode = "FUERA";
    public const string OutsideName = "Fuera de Mérida";
    public const double CentroRadiusKm = 2.5;

    /// <summary>Plaza Grande (Catedral de Mérida).</summary>
    public static readonly GeoPoint Center = new(20.96705, -89.62375);

    /// <summary>Anillo Periférico aproximado, en sentido horario desde el norte.</summary>
    public static readonly IReadOnlyList<GeoPoint> DefaultPeriferico =
    [
        new(21.0435, -89.6245), // Norte · Prolongación Paseo de Montejo
        new(21.0400, -89.6000), // Norte · Altabrisa
        new(21.0300, -89.5780), // Noreste · salida a Cholul
        new(21.0120, -89.5600), // Noreste · salida a Motul
        new(20.9900, -89.5520), // Oriente · salida a Cancún
        new(20.9620, -89.5560), // Oriente · Kanasín
        new(20.9380, -89.5680), // Sureste · salida a Tecoh
        new(20.9160, -89.5940), // Sur · San José Tecoh
        new(20.9050, -89.6250), // Sur · Dzununcán
        new(20.9080, -89.6570), // Sur · Aeropuerto
        new(20.9220, -89.6850), // Suroeste · salida a Umán
        new(20.9520, -89.7010), // Poniente · Susulá
        new(20.9850, -89.7020), // Poniente · salida a Hunucmá
        new(21.0150, -89.6880), // Noroeste · Caucel
        new(21.0350, -89.6650), // Noroeste · Francisco de Montejo
        new(21.0440, -89.6450), // Norte · Dzityá
    ];

    private static readonly (string Code, string Name)[] Sectors =
    [
        ("N", "Norte"), ("NE", "Noreste"), ("E", "Este"), ("SE", "Sureste"),
        ("S", "Sur"), ("SO", "Suroeste"), ("O", "Oeste"), ("NO", "Noroeste"),
    ];

    private readonly IReadOnlyList<GeoPoint> _ring;
    private readonly OutsideMeridaFee _fee;

    public MeridaZoning(IReadOnlyList<GeoPoint>? ring = null, OutsideMeridaFee? fee = null)
    {
        _ring = ring is { Count: >= 3 } ? ring : DefaultPeriferico;
        _fee = fee ?? new OutsideMeridaFee(150m, 12m);
        Zones = BuildZones();
    }

    public static MeridaZoning FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection("Logistics:OutsideMerida");
        var fee = new OutsideMeridaFee(
            section.GetValue("BaseFee", 150m),
            section.GetValue("PerKm", 12m));
        return new MeridaZoning(ParsePolygon(configuration["Logistics:PerifericoPolygon"]), fee);
    }

    public IReadOnlyList<GeoPoint> Ring => _ring;
    public OutsideMeridaFee Fee => _fee;
    public IReadOnlyList<LogisticsZone> Zones { get; }

    public bool IsInsideRing(GeoPoint point)
    {
        // Ray casting sobre el polígono del periférico.
        var inside = false;
        for (int i = 0, j = _ring.Count - 1; i < _ring.Count; j = i++)
        {
            var a = _ring[i];
            var b = _ring[j];
            if ((a.Latitude > point.Latitude) != (b.Latitude > point.Latitude) &&
                point.Longitude < (b.Longitude - a.Longitude) * (point.Latitude - a.Latitude) / (b.Latitude - a.Latitude) + a.Longitude)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    public ZoneClassification Classify(GeoPoint point)
    {
        var fromCenter = DistanceKm(Center, point);

        if (!IsInsideRing(point))
        {
            var outside = DistanceToRingKm(point);
            var surcharge = decimal.Round(_fee.BaseFee + _fee.PerKm * (decimal)Math.Round(outside, 1), 2, MidpointRounding.AwayFromZero);
            return new ZoneClassification(OutsideCode, OutsideName, true, Math.Round(fromCenter, 2), Math.Round(outside, 2), surcharge);
        }

        if (fromCenter <= CentroRadiusKm)
        {
            return new ZoneClassification(CentroCode, "Centro", false, Math.Round(fromCenter, 2), 0, 0m);
        }

        var sector = Sectors[SectorIndex(Bearing(Center, point))];
        return new ZoneClassification(sector.Code, sector.Name, false, Math.Round(fromCenter, 2), 0, 0m);
    }

    /// <summary>Todos los puntos dentro del periférico: la ruta debe resolverse por el interior de la ciudad.</summary>
    public bool AllInside(IEnumerable<GeoPoint> points) => points.All(IsInsideRing);

    /// <summary>Fracción del trazo que sale del periférico (0 = todo por dentro).</summary>
    public double OutsideFraction(IReadOnlyList<GeoPoint> path) =>
        path.Count == 0 ? 0 : path.Count(point => !IsInsideRing(point)) / (double)path.Count;

    public static double DistanceKm(GeoPoint a, GeoPoint b)
    {
        const double earthKm = 6371.0088;
        var dLat = ToRad(b.Latitude - a.Latitude);
        var dLng = ToRad(b.Longitude - a.Longitude);
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRad(a.Latitude)) * Math.Cos(ToRad(b.Latitude)) * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        return 2 * earthKm * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }

    public static double Bearing(GeoPoint from, GeoPoint to)
    {
        var lat1 = ToRad(from.Latitude);
        var lat2 = ToRad(to.Latitude);
        var dLng = ToRad(to.Longitude - from.Longitude);
        var y = Math.Sin(dLng) * Math.Cos(lat2);
        var x = Math.Cos(lat1) * Math.Sin(lat2) - Math.Sin(lat1) * Math.Cos(lat2) * Math.Cos(dLng);
        return (Math.Atan2(y, x) * 180 / Math.PI + 360) % 360;
    }

    /// <summary>Decodifica un "encoded polyline" de Google (algoritmo público de Google Maps).</summary>
    public static IReadOnlyList<GeoPoint> DecodePolyline(string? encoded)
    {
        var points = new List<GeoPoint>();
        if (string.IsNullOrEmpty(encoded))
        {
            return points;
        }

        int index = 0, lat = 0, lng = 0;
        while (index < encoded.Length)
        {
            lat += NextValue(encoded, ref index);
            if (index >= encoded.Length) break;
            lng += NextValue(encoded, ref index);
            points.Add(new GeoPoint(lat / 1e5, lng / 1e5));
        }

        return points;
    }

    public static GeoPoint? ParsePoint(string? value)
    {
        var parts = value?.Split(',', StringSplitOptions.TrimEntries);
        return parts is { Length: 2 } &&
               double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) &&
               double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var lng) &&
               lat is >= -90 and <= 90 && lng is >= -180 and <= 180
            ? new GeoPoint(lat, lng)
            : null;
    }

    private static IReadOnlyList<GeoPoint>? ParsePolygon(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var points = value.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(ParsePoint).ToList();
        return points.All(point => point is not null) && points.Count >= 3 ? points.Select(point => point!.Value).ToList() : null;
    }

    private IReadOnlyList<LogisticsZone> BuildZones()
    {
        var zones = new List<LogisticsZone>
        {
            new(CentroCode, "Centro", 0, 360, 0, CentroRadiusKm, CentroRadiusKm, Center),
        };

        for (var i = 0; i < Sectors.Length; i++)
        {
            var mid = i * 45.0;
            var outer = RingRadiusKm(mid);
            var radius = Math.Round((outer - CentroRadiusKm) / 2, 1);
            var hub = Destination(Center, mid, CentroRadiusKm + radius);
            zones.Add(new LogisticsZone(Sectors[i].Code, Sectors[i].Name, (mid - 22.5 + 360) % 360, (mid + 22.5) % 360,
                CentroRadiusKm, Math.Round(outer, 1), radius, hub));
        }

        return zones;
    }

    /// <summary>Distancia del centro al periférico siguiendo un rumbo (búsqueda binaria sobre el polígono).</summary>
    private double RingRadiusKm(double bearing)
    {
        double low = 0, high = 25;
        for (var step = 0; step < 40; step++)
        {
            var mid = (low + high) / 2;
            if (IsInsideRing(Destination(Center, bearing, mid))) low = mid; else high = mid;
        }

        return low;
    }

    private double DistanceToRingKm(GeoPoint point)
    {
        var best = double.MaxValue;
        for (int i = 0, j = _ring.Count - 1; i < _ring.Count; j = i++)
        {
            best = Math.Min(best, DistanceToSegmentKm(point, _ring[j], _ring[i]));
        }

        return best;
    }

    private static double DistanceToSegmentKm(GeoPoint p, GeoPoint a, GeoPoint b)
    {
        // Proyección equirectangular local (suficiente a escala de ciudad).
        var kx = 111.320 * Math.Cos(ToRad(p.Latitude));
        const double ky = 110.574;
        double ax = (a.Longitude - p.Longitude) * kx, ay = (a.Latitude - p.Latitude) * ky;
        double bx = (b.Longitude - p.Longitude) * kx, by = (b.Latitude - p.Latitude) * ky;
        double dx = bx - ax, dy = by - ay;
        var lengthSquared = dx * dx + dy * dy;
        var t = lengthSquared == 0 ? 0 : Math.Clamp(-(ax * dx + ay * dy) / lengthSquared, 0, 1);
        double cx = ax + t * dx, cy = ay + t * dy;
        return Math.Sqrt(cx * cx + cy * cy);
    }

    private static GeoPoint Destination(GeoPoint origin, double bearingDeg, double distanceKm)
    {
        const double earthKm = 6371.0088;
        var delta = distanceKm / earthKm;
        var theta = ToRad(bearingDeg);
        var lat1 = ToRad(origin.Latitude);
        var lng1 = ToRad(origin.Longitude);
        var lat2 = Math.Asin(Math.Sin(lat1) * Math.Cos(delta) + Math.Cos(lat1) * Math.Sin(delta) * Math.Cos(theta));
        var lng2 = lng1 + Math.Atan2(Math.Sin(theta) * Math.Sin(delta) * Math.Cos(lat1), Math.Cos(delta) - Math.Sin(lat1) * Math.Sin(lat2));
        return new GeoPoint(lat2 * 180 / Math.PI, lng2 * 180 / Math.PI);
    }

    private static int SectorIndex(double bearing) => (int)Math.Floor(((bearing + 22.5) % 360) / 45) % 8;

    private static int NextValue(string encoded, ref int index)
    {
        int result = 0, shift = 0, b;
        do
        {
            b = encoded[index++] - 63;
            result |= (b & 0x1f) << shift;
            shift += 5;
        } while (b >= 0x20 && index < encoded.Length);

        return (result & 1) != 0 ? ~(result >> 1) : result >> 1;
    }

    private static double ToRad(double degrees) => degrees * Math.PI / 180;
}
