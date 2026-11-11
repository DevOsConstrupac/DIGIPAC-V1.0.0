using LOGAPI_CON.Models;
using LOGAPI_CON.Services;

namespace LOGAPI_CON.Tests;

/// <summary>Orden de paradas: prioridad, sector y costo real (RouteOptimizer / RoutePlanningService).</summary>
public sealed class RouteOptimizerTests
{
    /// <summary>Matriz 1D |a - b| para puntos sobre una recta (índice 0 = salida, último = retorno).</summary>
    private static double[,] LineMatrix(params double[] positions)
    {
        var size = positions.Length;
        var matrix = new double[size, size];
        for (var from = 0; from < size; from++)
        for (var to = 0; to < size; to++)
            matrix[from, to] = Math.Abs(positions[from] - positions[to]);
        return matrix;
    }

    [Fact]
    public void Order_visits_more_urgent_tier_first_even_if_farther()
    {
        // Parada 0 (nivel 3) junto a la salida; parada 1 (prioritaria, nivel 0) lejos.
        var stops = new[] { new OptimizerStop(3, "Norte"), new OptimizerStop(0, "Sur") };
        var cost = LineMatrix(0, 1, 50, 0);

        var order = RouteOptimizer.Order(stops, cost);

        Assert.Equal([1, 0], order);
    }

    [Fact]
    public void Order_finds_shortest_round_trip_within_a_tier()
    {
        // Paradas en 3, 1 y 2 km sobre una recta; salida y retorno en 0.
        var stops = new[] { new OptimizerStop(1, null), new OptimizerStop(1, null), new OptimizerStop(1, null) };
        var cost = LineMatrix(0, 3, 1, 2, 0);

        var order = RouteOptimizer.Order(stops, cost);

        Assert.Equal([1, 2, 0], order);
        Assert.Equal(6, RouteOptimizer.TotalCost(order, cost), 6);
    }

    [Fact]
    public void Order_reaches_optimal_tour_and_beats_input_order()
    {
        // Paradas alternadas a ambos lados de la salida: el óptimo recorre un lado y luego el otro.
        var stops = Enumerable.Range(0, 4).Select(_ => new OptimizerStop(1, null)).ToArray();
        var cost = LineMatrix(0, 1, -2, 3, -4, 0);

        var order = RouteOptimizer.Order(stops, cost);
        var inputOrder = new[] { 0, 1, 2, 3 };

        Assert.Equal(14, RouteOptimizer.TotalCost(order, cost), 6);
        Assert.True(RouteOptimizer.TotalCost(order, cost) < RouteOptimizer.TotalCost(inputOrder, cost));
    }

    [Fact]
    public void Order_prefers_same_sector_when_total_cost_ties()
    {
        // Tras la parada 0 (sector A), la parada 2 (sector B) está 5 % más cerca que la 1 (sector A),
        // pero ambos recorridos cuestan lo mismo: el factor de sector mantiene la zona agrupada.
        var stops = new[] { new OptimizerStop(0, "A"), new OptimizerStop(1, "A"), new OptimizerStop(1, "B") };
        var cost = new double[5, 5];
        cost[0, 1] = 1;
        cost[0, 2] = cost[0, 3] = 50;
        cost[1, 2] = 10;
        cost[1, 3] = 9.5;
        cost[2, 3] = cost[3, 2] = 5;
        cost[2, 4] = 5;
        cost[3, 4] = 4.5;

        var order = RouteOptimizer.Order(stops, cost);

        Assert.Equal([0, 1, 2], order);
    }

    [Fact]
    public void Order_avoids_unreachable_legs()
    {
        var stops = new[] { new OptimizerStop(1, null), new OptimizerStop(1, null) };
        var cost = LineMatrix(0, 1, 2, 0);
        cost[0, 1] = double.NaN; // Google no encontró ruta salida → parada 0

        var order = RouteOptimizer.Order(stops, cost);

        Assert.Equal([1, 0], order);
    }

    [Fact]
    public void Order_rejects_matrix_with_wrong_size()
    {
        var stops = new[] { new OptimizerStop(1, null), new OptimizerStop(1, null) };

        Assert.Throws<ArgumentException>(() => RouteOptimizer.Order(stops, new double[3, 3]));
    }

    [Fact]
    public void Haversine_distance_merida_to_progreso_is_realistic()
    {
        var km = RouteOptimizer.HaversineKm((20.9674, -89.6237), (21.2833, -89.6650));

        Assert.InRange(km, 30, 40);
    }

    [Fact]
    public void ToCostMatrix_maps_google_origins_and_destinations()
    {
        // Google: orígenes = [salida, p1, p2]; destinos = [p1, p2, retorno].
        var google = new double[,]
        {
            { 10, 20, 30 },
            { 99, 12, 13 },
            { 21, 99, 23 },
        };

        var cost = RoutePlanningService.ToCostMatrix(google, 2);

        Assert.Equal(4, cost.GetLength(0));
        Assert.Equal(10, cost[0, 1]);
        Assert.Equal(20, cost[0, 2]);
        Assert.Equal(30, cost[0, 3]);
        Assert.Equal(0, cost[1, 1]);           // diagonal: no se toma de Google
        Assert.Equal(12, cost[1, 2]);
        Assert.Equal(13, cost[1, 3]);
        Assert.Equal(21, cost[2, 1]);
        Assert.Equal(0, cost[2, 2]);
        Assert.Equal(23, cost[2, 3]);
        Assert.True(double.IsNaN(cost[3, 1])); // desde el retorno no se sale
        Assert.True(double.IsNaN(cost[1, 0])); // nunca se vuelve a la salida
    }

    [Theory]
    [InlineData(true, 4, 0)]
    [InlineData(false, 3, 3)]
    [InlineData(false, 0, 1)]
    [InlineData(false, 20, 9)]
    public void Tier_puts_priority_orders_first(bool isPriority, int level, int expected)
    {
        var order = new DeliveryOrder { IsPriority = isPriority, PriorityLevel = level };

        Assert.Equal(expected, RoutePlanningService.Tier(order));
    }
}
