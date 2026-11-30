using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Digipac.Errors;
using Digipac.Models;

namespace Digipac.Services;

public sealed class GoogleMapsService : IMapsService
{
    /// <summary>Límite de Google para paradas intermedias con optimizeWaypointOrder.</summary>
    public const int MaxIntermediates = 25;

    private readonly HttpClient _httpClient;
    private readonly ILogger<GoogleMapsService> _logger;
    private readonly string _apiKey;
    private readonly string _defaultCitySuffix;

    private readonly MeridaZoning _zoning;

    public GoogleMapsService(HttpClient httpClient, IConfiguration configuration, ILogger<GoogleMapsService> logger)
    {
        _zoning = MeridaZoning.FromConfiguration(configuration);
        _httpClient = httpClient;
        _logger = logger;
        _apiKey = configuration["GoogleMaps:ApiKey"]?.Trim() ?? string.Empty;
        _defaultCitySuffix = configuration["GoogleMaps:DefaultCitySuffix"]?.Trim() is { Length: > 0 } suffix
            ? suffix
            : "Mérida, Yucatán, México";
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

    public Task<RouteResult> CalculateRouteAsync(
        string origin,
        IReadOnlyList<string> stops,
        string destination,
        bool optimizeOrder,
        CancellationToken cancellationToken = default) =>
        CalculateRouteAsync(origin, stops, destination, optimizeOrder, preferInterior: false, cancellationToken);

    /// <summary>Con todas las paradas dentro del periférico, si la ruta más rápida sale del anillo se pide una alternativa por el interior.</summary>
    public async Task<RouteResult> CalculateRouteAsync(
        string origin,
        IReadOnlyList<string> stops,
        string destination,
        bool optimizeOrder,
        bool preferInterior,
        CancellationToken cancellationToken = default)
    {
        var fastest = await ComputeRouteAsync(origin, stops, destination, optimizeOrder, avoidHighways: false, cancellationToken);
        var leavesRing = preferInterior && _zoning.OutsideFraction(MeridaZoning.DecodePolyline(fastest.Polyline)) >= 0.02;
        var detour = DetourRatio(origin, stops, destination, fastest);
        if (!leavesRing && detour < DetourThreshold)
        {
            return fastest;
        }

        // La ruta más rápida de Google suele tomar el periférico aunque todas las paradas estén en una zona: se pide la
        // alternativa sin vías rápidas y se elige la que gasta menos (menos km con tiempo parecido).
        try
        {
            var alternative = await ComputeRouteAsync(origin, stops, destination, optimizeOrder, avoidHighways: true, cancellationToken);
            var staysInside = _zoning.OutsideFraction(MeridaZoning.DecodePolyline(alternative.Polyline)) < 0.02;
            var chosen = PickEfficient(fastest, alternative, leavesRing && staysInside);
            if (ReferenceEquals(chosen, alternative))
            {
                _logger.LogInformation(
                    "Ruta sin periférico elegida: {AltKm:0.0} km / {AltMin:0} min contra {FastKm:0.0} km / {FastMin:0} min (rodeo {Detour:0.00}×).",
                    alternative.TotalDistance, alternative.Duration, fastest.TotalDistance, fastest.Duration, detour);
            }

            return chosen;
        }
        catch (ExternalServiceException exception)
        {
            _logger.LogWarning(exception, "No se pudo calcular la alternativa sin vías rápidas; se usa la ruta más rápida.");
        }

        return fastest;
    }

    /// <summary>Kilómetros por calle entre kilómetros en línea recta a partir del cual se busca una ruta más corta.</summary>
    public const double DetourThreshold = 1.6;

    /// <summary>
    /// Menor gasto de combustible: la alternativa gana si recorre al menos 8 % menos con hasta 15 % más de tiempo, o si
    /// se prefiere el interior del periférico y no tarda más de 25 % extra.
    /// </summary>
    public static RouteResult PickEfficient(RouteResult fastest, RouteResult alternative, bool interiorPreferred)
    {
        if (alternative.TotalDistance <= 0 || string.IsNullOrEmpty(alternative.Polyline)) return fastest;
        if (interiorPreferred && alternative.Duration <= fastest.Duration * 1.25) return alternative;
        return alternative.TotalDistance <= fastest.TotalDistance * 0.92 && alternative.Duration <= fastest.Duration * 1.15
            ? alternative
            : fastest;
    }

    /// <summary>Km de la ruta entre km en línea recta del circuito en el orden visitado (0 si alguna parada no trae coordenadas).</summary>
    public static double DetourRatio(string origin, IReadOnlyList<string> stops, string destination, RouteResult route)
    {
        var order = route.OptimizedStopOrder.Count == stops.Count ? route.OptimizedStopOrder : Enumerable.Range(0, stops.Count).ToList();
        var points = new List<GeoPoint?> { MeridaZoning.ParsePoint(origin) };
        points.AddRange(order.Select(index => MeridaZoning.ParsePoint(stops[index])));
        points.Add(MeridaZoning.ParsePoint(destination));
        if (points.Any(point => point is null) || route.TotalDistance <= 0) return 0;

        var straight = 0d;
        for (var i = 1; i < points.Count; i++) straight += MeridaZoning.DistanceKm(points[i - 1]!.Value, points[i]!.Value);
        return straight < 0.5 ? 0 : route.TotalDistance / straight;
    }

    private async Task<RouteResult> ComputeRouteAsync(
        string origin,
        IReadOnlyList<string> stops,
        string destination,
        bool optimizeOrder,
        bool avoidHighways,
        CancellationToken cancellationToken)
    {
        if (stops.Count == 0)
        {
            throw new BadRequestException("Se requiere al menos una parada para planear una ruta.", "route.no_stops");
        }

        if (stops.Count > MaxIntermediates)
        {
            throw new BusinessRuleException(
                $"Google permite optimizar hasta {MaxIntermediates} paradas por ruta.", "route.too_many_stops");
        }

        if (!IsConfigured)
        {
            throw new ExternalServiceException(
                "La API key de Google Routes no está configurada en el servidor; el mapa calculará la ruta en el navegador.",
                "maps.not_configured");
        }

        var requestBody = new
        {
            origin = Waypoint(origin),
            destination = Waypoint(destination),
            intermediates = stops.Select(Waypoint).ToList(),
            travelMode = "DRIVE",
            routingPreference = "TRAFFIC_AWARE",
            // Con orden propio (RouteOptimizer) Google solo traza la ruta; sin él, la optimiza.
            optimizeWaypointOrder = optimizeOrder && stops.Count > 1,
            routeModifiers = new { avoidHighways, avoidTolls = true },
            // Sin esto Google devuelve la polilínea OVERVIEW, que une vértices lejanos con rectas que cruzan manzanas;
            // HIGH_QUALITY sigue las calles.
            polylineQuality = "HIGH_QUALITY",
            polylineEncoding = "ENCODED_POLYLINE",
            languageCode = "es-MX",
            units = "METRIC",
            regionCode = "MX"
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://routes.googleapis.com/directions/v2:computeRoutes");
        request.Headers.Add("X-Goog-Api-Key", _apiKey);
        request.Headers.Add("X-Goog-FieldMask",
            "routes.duration,routes.distanceMeters,routes.polyline.encodedPolyline,routes.optimizedIntermediateWaypointIndex");
        request.Content = JsonContent.Create(requestBody);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            // El detalle de Google va al log, nunca al cliente.
            _logger.LogWarning("Google Routes respondió {StatusCode}: {Body}", (int)response.StatusCode, Truncate(content, 1000));
            throw new ExternalServiceException(
                (int)response.StatusCode is 400 or 404
                    ? "Google no pudo trazar la ruta con las direcciones indicadas. Revisa que las direcciones sean válidas."
                    : "Google Routes no está disponible en este momento.",
                "maps.route_failed");
        }

        using var json = JsonDocument.Parse(content);

        if (!json.RootElement.TryGetProperty("routes", out var routes) ||
            routes.ValueKind != JsonValueKind.Array ||
            routes.GetArrayLength() == 0)
        {
            throw new ExternalServiceException("Google no encontró una ruta entre las direcciones indicadas.", "maps.no_route");
        }

        var route = routes[0];

        var distanceMeters = route.TryGetProperty("distanceMeters", out var distanceElement) &&
                             distanceElement.TryGetDouble(out var meters) ? meters : 0d;

        var durationSeconds = route.TryGetProperty("duration", out var durationElement)
            ? ParseDurationSeconds(durationElement.GetString())
            : 0d;

        var polyline = route.TryGetProperty("polyline", out var polylineElement) &&
                       polylineElement.TryGetProperty("encodedPolyline", out var encoded)
            ? encoded.GetString() ?? string.Empty
            : string.Empty;

        var optimized = new List<int>();

        if (route.TryGetProperty("optimizedIntermediateWaypointIndex", out var indexes) &&
            indexes.ValueKind == JsonValueKind.Array)
        {
            foreach (var index in indexes.EnumerateArray())
            {
                if (index.TryGetInt32(out var value) && value >= 0 && value < stops.Count)
                {
                    optimized.Add(value);
                }
            }

            // Si Google no devolvió una permutación completa y válida, se conserva el orden original.
            if (optimized.Count != stops.Count || optimized.Distinct().Count() != stops.Count)
            {
                optimized.Clear();
            }
        }

        return new RouteResult
        {
            TotalDistance = distanceMeters / 1000.0,
            Duration = durationSeconds / 60.0,
            Polyline = polyline,
            OptimizedStopOrder = optimized
        };
    }

    /// <summary>Límite de elementos (orígenes × destinos) de computeRouteMatrix con TRAFFIC_AWARE.</summary>
    public async Task<GeoPoint?> GeocodeAsync(string address, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(address))
        {
            return null;
        }

        var query = address.Contains("Mérida", StringComparison.OrdinalIgnoreCase) || address.Contains("Merida", StringComparison.OrdinalIgnoreCase)
            ? address
            : $"{address}, Mérida, Yucatán";
        var url = "https://maps.googleapis.com/maps/api/geocode/json" +
                  $"?address={Uri.EscapeDataString(query)}&components=country:MX&region=mx&language=es" +
                  "&bounds=20.85,-89.75|21.10,-89.50" +
                  $"&key={Uri.EscapeDataString(_apiKey!)}";

        try
        {
            using var response = await _httpClient.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Geocoding respondió {StatusCode} para una dirección de entrega.", (int)response.StatusCode);
                return null;
            }

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (json.RootElement.GetProperty("status").GetString() != "OK")
            {
                return null;
            }

            var location = json.RootElement.GetProperty("results")[0].GetProperty("geometry").GetProperty("location");
            return new GeoPoint(location.GetProperty("lat").GetDouble(), location.GetProperty("lng").GetDouble());
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException or TaskCanceledException
                                              && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "No se pudo geocodificar la dirección de entrega.");
            return null;
        }
    }

    public const int MaxMatrixElements = 625;

    public async Task<RouteMatrix> ComputeRouteMatrixAsync(
        IReadOnlyList<string> origins,
        IReadOnlyList<string> destinations,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            throw new ExternalServiceException("La API key de Google Routes no está configurada en el servidor.", "maps.not_configured");
        }

        if (origins.Count == 0 || destinations.Count == 0 || origins.Count * destinations.Count > MaxMatrixElements)
        {
            throw new BusinessRuleException(
                $"La matriz de rutas admite hasta {MaxMatrixElements} combinaciones origen-destino.", "maps.matrix_too_large");
        }

        var requestBody = new
        {
            origins = origins.Select(origin => new { waypoint = Waypoint(origin) }).ToList(),
            destinations = destinations.Select(destination => new { waypoint = Waypoint(destination) }).ToList(),
            travelMode = "DRIVE",
            routingPreference = "TRAFFIC_AWARE",
            languageCode = "es-MX",
            regionCode = "MX",
            units = "METRIC"
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://routes.googleapis.com/distanceMatrix/v2:computeRouteMatrix");
        request.Headers.Add("X-Goog-Api-Key", _apiKey);
        request.Headers.Add("X-Goog-FieldMask", "originIndex,destinationIndex,duration,distanceMeters,status,condition");
        request.Content = JsonContent.Create(requestBody);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Google Route Matrix respondió {StatusCode}: {Body}", (int)response.StatusCode, Truncate(content, 1000));
            throw new ExternalServiceException("Google no pudo calcular la matriz de distancias de la ruta.", "maps.matrix_failed");
        }

        var durations = new double[origins.Count, destinations.Count];
        var distances = new double[origins.Count, destinations.Count];

        for (var row = 0; row < origins.Count; row++)
        {
            for (var column = 0; column < destinations.Count; column++)
            {
                durations[row, column] = double.NaN;
                distances[row, column] = double.NaN;
            }
        }

        using var json = JsonDocument.Parse(content);

        if (json.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new ExternalServiceException("Google devolvió una matriz de distancias con formato inesperado.", "maps.matrix_invalid");
        }

        foreach (var element in json.RootElement.EnumerateArray())
        {
            // proto3: los índices 0 se omiten en la respuesta.
            var originIndex = element.TryGetProperty("originIndex", out var o) && o.TryGetInt32(out var oi) ? oi : 0;
            var destinationIndex = element.TryGetProperty("destinationIndex", out var d) && d.TryGetInt32(out var di) ? di : 0;

            if (originIndex >= origins.Count || destinationIndex >= destinations.Count)
            {
                continue;
            }

            var routeExists = element.TryGetProperty("condition", out var condition) && condition.GetString() == "ROUTE_EXISTS";
            var hasError = element.TryGetProperty("status", out var status) &&
                           status.TryGetProperty("code", out var code) && code.TryGetInt32(out var codeValue) && codeValue != 0;

            if (!routeExists || hasError)
            {
                continue;
            }

            durations[originIndex, destinationIndex] = element.TryGetProperty("duration", out var duration)
                ? ParseDurationSeconds(duration.GetString())
                : double.NaN;
            distances[originIndex, destinationIndex] = element.TryGetProperty("distanceMeters", out var meters) && meters.TryGetDouble(out var value)
                ? value
                : 0d;
        }

        return new RouteMatrix(durations, distances);
    }

    private object Waypoint(string address)
    {
        var normalized = address.Trim();

        // Google acepta "lat,lng" como location.latLng, más preciso que la dirección.
        var parts = normalized.Split(',', StringSplitOptions.TrimEntries);

        if (parts.Length == 2 &&
            double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude) &&
            double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude) &&
            latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180)
        {
            return new { location = new { latLng = new { latitude, longitude } } };
        }

        if (!normalized.Contains("México", StringComparison.OrdinalIgnoreCase) &&
            !normalized.Contains("Mexico", StringComparison.OrdinalIgnoreCase))
        {
            normalized = $"{normalized}, {_defaultCitySuffix}";
        }

        return new { address = normalized };
    }

    private static double ParseDurationSeconds(string? duration)
    {
        if (string.IsNullOrWhiteSpace(duration))
        {
            return 0;
        }

        return double.TryParse(duration.Trim().TrimEnd('s'), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
            ? seconds
            : 0;
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
