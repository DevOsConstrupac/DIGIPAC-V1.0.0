namespace Digipac.Services;

public sealed record OptimizerStop(int Tier, string? Sector);

/// <summary>Respeta la prioridad del pedido y minimiza el costo real (tiempo de la Route Matrix o distancia en línea recta).</summary>
public static class RouteOptimizer
{
    /// <summary>Descuento al costo hacia una parada del mismo sector (agrupa por zona).</summary>
    public const double SameSectorFactor = 0.9;

    private const double Unreachable = 1e12;

    public static IReadOnlyList<int> Order(IReadOnlyList<OptimizerStop> stops, double[,] cost)
    {
        var n = stops.Count;

        if (cost.GetLength(0) != n + 2 || cost.GetLength(1) != n + 2)
        {
            throw new ArgumentException("La matriz de costos debe ser de (paradas + 2) x (paradas + 2).", nameof(cost));
        }

        if (n <= 1)
        {
            return Enumerable.Range(0, n).ToList();
        }

        var order = new List<int>(n);
        var position = 0; // índice de matriz del punto actual (0 = salida)

        foreach (var tier in stops.Select(stop => stop.Tier).Distinct().Order())
        {
            var remaining = Enumerable.Range(0, n).Where(index => stops[index].Tier == tier).ToHashSet();

            while (remaining.Count > 0)
            {
                var currentSector = position == 0 ? null : stops[position - 1].Sector;
                var next = remaining
                    .OrderBy(index => Weighted(cost, position, index + 1, currentSector, stops[index].Sector))
                    .ThenBy(index => index)
                    .First();

                order.Add(next);
                remaining.Remove(next);
                position = next + 1;
            }
        }

        TwoOptWithinTiers(order, stops, cost);
        return n <= MaxExactStops ? ExactWithinTiers(order, stops, cost) : order;
    }

    /// <summary>Hasta 8 paradas (40 320 órdenes) se prueba cada orden posible: el resultado es el óptimo, no solo una mejora local.</summary>
    public const int MaxExactStops = 8;

    /// <summary>Orden de menor costo respetando los niveles de prioridad; solo reemplaza al heurístico si es estrictamente mejor.</summary>
    private static List<int> ExactWithinTiers(List<int> heuristic, IReadOnlyList<OptimizerStop> stops, double[,] cost)
    {
        var groups = stops.Select((stop, index) => (stop.Tier, Index: index))
            .GroupBy(item => item.Tier).OrderBy(group => group.Key)
            .Select(group => group.Select(item => item.Index).ToList()).ToList();

        var best = heuristic;
        var bestCost = TotalCost(heuristic, cost);
        var current = new List<int>(heuristic.Count);

        void Search(int group, List<int> remaining)
        {
            if (remaining.Count == 0)
            {
                if (group + 1 < groups.Count)
                {
                    Search(group + 1, [.. groups[group + 1]]);
                    return;
                }

                var total = TotalCost(current, cost);
                if (total < bestCost - 1e-9)
                {
                    bestCost = total;
                    best = [.. current];
                }

                return;
            }

            for (var i = 0; i < remaining.Count; i++)
            {
                var next = remaining[i];
                current.Add(next);
                remaining.RemoveAt(i);
                Search(group, remaining);
                remaining.Insert(i, next);
                current.RemoveAt(current.Count - 1);
            }
        }

        Search(0, [.. groups[0]]);
        return best;
    }

    public static double TotalCost(IReadOnlyList<int> order, double[,] cost)
    {
        if (order.Count == 0)
        {
            return 0;
        }

        var destination = cost.GetLength(0) - 1;
        var total = Edge(cost, 0, order[0] + 1);

        for (var index = 1; index < order.Count; index++)
        {
            total += Edge(cost, order[index - 1] + 1, order[index] + 1);
        }

        return total + Edge(cost, order[^1] + 1, destination);
    }

    public static double[,] HaversineMatrix(IReadOnlyList<(double Latitude, double Longitude)> points)
    {
        var size = points.Count;
        var matrix = new double[size, size];

        for (var from = 0; from < size; from++)
        {
            for (var to = 0; to < size; to++)
            {
                matrix[from, to] = from == to ? 0 : HaversineKm(points[from], points[to]);
            }
        }

        return matrix;
    }

    public static double HaversineKm((double Latitude, double Longitude) a, (double Latitude, double Longitude) b)
    {
        const double earthRadiusKm = 6371.0;
        var dLat = ToRadians(b.Latitude - a.Latitude);
        var dLng = ToRadians(b.Longitude - a.Longitude);
        var h = Math.Pow(Math.Sin(dLat / 2), 2) +
                Math.Cos(ToRadians(a.Latitude)) * Math.Cos(ToRadians(b.Latitude)) * Math.Pow(Math.Sin(dLng / 2), 2);
        return 2 * earthRadiusKm * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }

    private static void TwoOptWithinTiers(List<int> order, IReadOnlyList<OptimizerStop> stops, double[,] cost)
    {
        var improved = true;
        var guard = 0;

        while (improved && guard++ < 50)
        {
            improved = false;

            for (var i = 0; i < order.Count - 1; i++)
            {
                for (var k = i + 1; k < order.Count; k++)
                {
                    // Solo se invierte un tramo que esté completo dentro del mismo nivel de prioridad.
                    if (stops[order[i]].Tier != stops[order[k]].Tier)
                    {
                        break;
                    }

                    var before = TotalCost(order, cost);
                    order.Reverse(i, k - i + 1);

                    if (TotalCost(order, cost) + 1e-9 < before)
                    {
                        improved = true;
                    }
                    else
                    {
                        order.Reverse(i, k - i + 1);
                    }
                }
            }
        }
    }

    private static double Weighted(double[,] cost, int from, int to, string? currentSector, string? candidateSector)
    {
        var edge = Edge(cost, from, to);
        var sameSector = !string.IsNullOrWhiteSpace(currentSector) &&
                         string.Equals(currentSector.Trim(), candidateSector?.Trim(), StringComparison.OrdinalIgnoreCase);
        return sameSector ? edge * SameSectorFactor : edge;
    }

    private static double Edge(double[,] cost, int from, int to)
    {
        var value = cost[from, to];
        return double.IsFinite(value) && value >= 0 ? value : Unreachable;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
}
