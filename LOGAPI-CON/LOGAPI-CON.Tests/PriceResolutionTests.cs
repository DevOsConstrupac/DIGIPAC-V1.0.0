using LOGAPI_CON.Models;
using LOGAPI_CON.Services;

namespace LOGAPI_CON.Tests;

/// <summary>Selección de lista y escala de precio (PriceListService.SelectBest).</summary>
public sealed class PriceResolutionTests
{
    private const int Cement = 10;
    private const int Rebar = 20;
    private const int Branch = 7;
    private const int Customer = 3;
    private static readonly DateTime Day = new(2026, 11, 8);
    private static readonly DateTime Stamp = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    private static int _nextId = 1;

    private static PriceList List(
        string code,
        int? warehouseId = null,
        int? customerId = null,
        DateTime? from = null,
        DateTime? to = null,
        int priority = 0,
        bool active = true,
        (int Material, decimal Price, decimal MinQty)[]? items = null)
    {
        var id = _nextId++;
        var list = new PriceList
        {
            Id = id,
            Code = code,
            Name = code,
            WarehouseId = warehouseId,
            CustomerId = customerId,
            ValidFrom = from,
            ValidTo = to,
            SeasonName = from is null ? null : "Temporada",
            Priority = priority,
            IsActive = active,
            UpdatedAtUtc = Stamp,
        };
        list.Items.AddRange((items ?? []).Select((item, index) => new PriceListItem
        {
            Id = id * 100 + index,
            PriceListId = id,
            MaterialId = item.Material,
            UnitPrice = item.Price,
            MinQuantity = item.MinQty,
        }));
        return list;
    }

    private static decimal? Price(IEnumerable<PriceList> lists, int material = Cement, decimal qty = 1,
        int? warehouseId = null, int? customerId = null, DateTime? day = null) =>
        PriceListService.SelectBest(lists, material, qty, warehouseId, customerId, day ?? Day)?.Item.UnitPrice;

    [Fact]
    public void Customer_list_beats_general_list_even_with_lower_priority()
    {
        var lists = new[]
        {
            List("GENERAL", priority: 900, items: [(Cement, 245m, 1m)]),
            List("CLIENTE", customerId: Customer, items: [(Cement, 228m, 1m)]),
        };

        Assert.Equal(228m, Price(lists, customerId: Customer));
        Assert.Equal(245m, Price(lists, customerId: 99));
    }

    [Fact]
    public void Warehouse_list_applies_only_to_its_warehouse()
    {
        var lists = new[]
        {
            List("GENERAL", items: [(Cement, 245m, 1m)]),
            List("SUCURSAL", warehouseId: Branch, items: [(Cement, 240m, 1m)]),
        };

        Assert.Equal(240m, Price(lists, warehouseId: Branch));
        Assert.Equal(245m, Price(lists, warehouseId: Branch + 1));
        Assert.Equal(245m, Price(lists));
    }

    [Fact]
    public void Season_applies_only_inside_its_dates_inclusive()
    {
        var lists = new[]
        {
            List("GENERAL", items: [(Cement, 245m, 1m)]),
            List("BUENFIN", from: new DateTime(2026, 11, 13), to: new DateTime(2026, 11, 16), priority: 10,
                items: [(Cement, 219m, 1m)]),
        };

        Assert.Equal(245m, Price(lists, day: new DateTime(2026, 11, 12)));
        Assert.Equal(219m, Price(lists, day: new DateTime(2026, 11, 13)));
        Assert.Equal(219m, Price(lists, day: new DateTime(2026, 11, 16, 23, 30, 0)));
        Assert.Equal(245m, Price(lists, day: new DateTime(2026, 11, 17)));
    }

    [Fact]
    public void Customer_price_wins_over_season_for_that_customer()
    {
        var lists = new[]
        {
            List("BUENFIN", from: Day, to: Day, priority: 1000, items: [(Cement, 219m, 1m)]),
            List("CLIENTE", customerId: Customer, items: [(Cement, 228m, 1m)]),
        };

        Assert.Equal(228m, Price(lists, customerId: Customer));
        Assert.Equal(219m, Price(lists));
    }

    [Theory]
    [InlineData(1, 245)]
    [InlineData(99.9, 245)]
    [InlineData(100, 235)]
    [InlineData(600, 225)]
    public void Volume_tier_uses_highest_minimum_reached(decimal quantity, decimal expected)
    {
        var lists = new[] { List("GENERAL", items: [(Cement, 245m, 1m), (Cement, 235m, 100m), (Cement, 225m, 500m)]) };

        Assert.Equal(expected, Price(lists, qty: quantity));
    }

    [Fact]
    public void Falls_through_to_next_list_when_specific_list_lacks_material()
    {
        var lists = new[]
        {
            List("GENERAL", items: [(Rebar, 132m, 1m)]),
            List("CLIENTE", customerId: Customer, items: [(Cement, 228m, 1m)]),
        };

        Assert.Equal(132m, Price(lists, material: Rebar, customerId: Customer));
    }

    [Fact]
    public void Quantity_below_every_minimum_falls_through()
    {
        var lists = new[]
        {
            List("GENERAL", items: [(Cement, 245m, 1m)]),
            List("MAYOREO", customerId: Customer, items: [(Cement, 200m, 50m)]),
        };

        Assert.Equal(245m, Price(lists, qty: 10, customerId: Customer));
        Assert.Equal(200m, Price(lists, qty: 50, customerId: Customer));
    }

    [Fact]
    public void Inactive_lists_and_missing_materials_return_null()
    {
        var lists = new[] { List("INACTIVA", active: false, items: [(Cement, 1m, 1m)]) };

        Assert.Null(PriceListService.SelectBest(lists, Cement, 1, null, null, Day));
        Assert.Null(PriceListService.SelectBest([List("GENERAL", items: [(Rebar, 132m, 1m)])], Cement, 1, null, null, Day));
    }

    [Fact]
    public void Priority_breaks_ties_between_equally_specific_lists()
    {
        var lists = new[]
        {
            List("A", priority: 1, items: [(Cement, 250m, 1m)]),
            List("B", priority: 5, items: [(Cement, 240m, 1m)]),
        };

        var best = PriceListService.SelectBest(lists, Cement, 1, null, null, Day);

        Assert.NotNull(best);
        Assert.Equal("B", best.Value.List.Code);
    }
}
