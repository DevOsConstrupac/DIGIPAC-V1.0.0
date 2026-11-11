using LOGAPI_CON.Models;

namespace LOGAPI_CON.Services;

public interface IMapsService
{
    /// <summary>
    /// Calcula la ruta origen → paradas (optimizadas) → destino.
    /// </summary>
    Task<RouteResult> CalculateRouteAsync(
        string origin,
        IReadOnlyList<string> stops,
        string destination,
        bool optimizeOrder,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Igual que la anterior, pero si <paramref name="preferInterior"/> (todas las paradas dentro del periférico)
    /// se descarta una ruta que salga del anillo cuando existe otra por el interior.
    /// </summary>
    Task<RouteResult> CalculateRouteAsync(
        string origin,
        IReadOnlyList<string> stops,
        string destination,
        bool optimizeOrder,
        bool preferInterior,
        CancellationToken cancellationToken = default) =>
        CalculateRouteAsync(origin, stops, destination, optimizeOrder, cancellationToken);

    /// <summary>Coordenadas de una dirección en Mérida (Geocoding API); null si no hay llave o no se ubica.</summary>
    Task<GeoPoint?> GeocodeAsync(string address, CancellationToken cancellationToken = default) =>
        Task.FromResult<GeoPoint?>(null);

    /// <summary>Hay API key de Google configurada en el servidor.</summary>
    bool IsConfigured { get; }

    /// <summary>
    /// Tiempos y distancias reales de manejo entre cada origen y cada destino (Routes API computeRouteMatrix).
    /// Máximo 625 elementos (orígenes × destinos). Celdas sin ruta quedan en NaN.
    /// </summary>
    Task<RouteMatrix> ComputeRouteMatrixAsync(
        IReadOnlyList<string> origins,
        IReadOnlyList<string> destinations,
        CancellationToken cancellationToken = default);
}

/// <summary>Matriz [origen, destino] de duración (segundos) y distancia (metros).</summary>
public sealed record RouteMatrix(double[,] DurationSeconds, double[,] DistanceMeters);
