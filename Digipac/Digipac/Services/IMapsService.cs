using Digipac.Models;

namespace Digipac.Services;

public interface IMapsService
{
    Task<RouteResult> CalculateRouteAsync(
        string origin,
        IReadOnlyList<string> stops,
        string destination,
        bool optimizeOrder,
        CancellationToken cancellationToken = default);

    Task<RouteResult> CalculateRouteAsync(
        string origin,
        IReadOnlyList<string> stops,
        string destination,
        bool optimizeOrder,
        bool preferInterior,
        CancellationToken cancellationToken = default) =>
        CalculateRouteAsync(origin, stops, destination, optimizeOrder, cancellationToken);

    Task<GeoPoint?> GeocodeAsync(string address, CancellationToken cancellationToken = default) =>
        Task.FromResult<GeoPoint?>(null);

    bool IsConfigured { get; }

    /// <summary>Máximo 625 elementos (orígenes × destinos).</summary>
    Task<RouteMatrix> ComputeRouteMatrixAsync(
        IReadOnlyList<string> origins,
        IReadOnlyList<string> destinations,
        CancellationToken cancellationToken = default);
}

public sealed record RouteMatrix(double[,] DurationSeconds, double[,] DistanceMeters);
