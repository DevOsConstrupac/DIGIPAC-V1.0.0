using LOGAPI_CON.Services;

namespace LOGAPI_CON.Tests;

/// <summary>Zonificación de Mérida: Centro, ocho sectores dentro del periférico y "Fuera de Mérida" con cargo extra.</summary>
public sealed class MeridaZoningTests
{
    private readonly MeridaZoning _zoning = new(fee: new OutsideMeridaFee(150m, 12m));

    [Theory]
    [InlineData(20.9671, -89.6237, "CENTRO", "Centro")]   // Plaza Grande
    [InlineData(20.9800, -89.6200, "CENTRO", "Centro")]   // Santa Ana (≈1.5 km)
    [InlineData(21.0200, -89.6230, "N", "Norte")]         // Prolongación Montejo
    [InlineData(21.0150, -89.5850, "NE", "Noreste")]      // Altabrisa
    [InlineData(20.9670, -89.5800, "E", "Este")]          // Rumbo a Kanasín, antes del periférico
    [InlineData(20.9200, -89.6230, "S", "Sur")]           // Sur
    [InlineData(20.9700, -89.6800, "O", "Oeste")]         // Poniente
    [InlineData(21.0100, -89.6700, "NO", "Noroeste")]     // Rumbo a Caucel
    public void Classifies_points_inside_the_ring_by_zone(double lat, double lng, string code, string name)
    {
        var zone = _zoning.Classify(new GeoPoint(lat, lng));

        Assert.Equal(code, zone.Zone);
        Assert.Equal(name, zone.ZoneName);
        Assert.False(zone.OutsideMerida);
        Assert.Equal(0m, zone.Surcharge);
    }

    [Theory]
    [InlineData(21.0870, -89.6230)]   // Conkal / rumbo a Progreso
    [InlineData(20.8800, -89.7500)]   // Umán
    [InlineData(20.9650, -89.5200)]   // Kanasín (fuera del anillo)
    public void Anything_outside_the_periferico_is_outside_merida_with_a_fee(double lat, double lng)
    {
        var zone = _zoning.Classify(new GeoPoint(lat, lng));

        Assert.True(zone.OutsideMerida);
        Assert.Equal(MeridaZoning.OutsideCode, zone.Zone);
        Assert.Equal(MeridaZoning.OutsideName, zone.ZoneName);
        Assert.True(zone.DistanceOutsideRingKm > 0);
        // Cuota base + cuota por km de distancia al periférico (redondeada a 0.1 km).
        Assert.Equal(150m + 12m * (decimal)Math.Round(zone.DistanceOutsideRingKm, 1), zone.Surcharge);
    }

    [Fact]
    public void Farther_deliveries_pay_more()
    {
        var near = _zoning.Classify(new GeoPoint(21.0600, -89.6230));
        var far = _zoning.Classify(new GeoPoint(21.2000, -89.6500)); // Progreso
        Assert.True(far.Surcharge > near.Surcharge);
    }

    [Fact]
    public void Suggests_an_operating_radius_for_every_zone_inside_the_ring()
    {
        Assert.Equal(9, _zoning.Zones.Count); // Centro + 8 sectores
        foreach (var zone in _zoning.Zones.Skip(1))
        {
            Assert.InRange(zone.OuterRadiusKm, 5, 12);            // el periférico queda entre 5 y 12 km del centro
            Assert.Equal(Math.Round((zone.OuterRadiusKm - MeridaZoning.CentroRadiusKm) / 2, 1), zone.SuggestedRadiusKm);
            Assert.True(_zoning.IsInsideRing(zone.Hub));
            Assert.Equal(zone.Code, _zoning.Classify(zone.Hub).Zone); // el centro operativo cae en su propia zona
        }
    }

    [Fact]
    public void Detects_a_route_that_goes_around_the_city_outside_the_ring()
    {
        var inside = new[] { new GeoPoint(20.97, -89.62), new GeoPoint(21.00, -89.61), new GeoPoint(20.95, -89.64) };
        var around = new[] { new GeoPoint(20.97, -89.62), new GeoPoint(21.06, -89.60), new GeoPoint(21.06, -89.54), new GeoPoint(20.95, -89.64) };

        Assert.True(_zoning.AllInside(inside));
        Assert.Equal(0, _zoning.OutsideFraction(inside));
        Assert.True(_zoning.OutsideFraction(around) > 0.4);
    }

    [Fact]
    public void Decodes_google_encoded_polylines()
    {
        // Ejemplo oficial de la documentación de Google: (38.5,-120.2), (40.7,-120.95), (43.252,-126.453)
        var points = MeridaZoning.DecodePolyline("_p~iF~ps|U_ulLnnqC_mqNvxq`@");

        Assert.Equal(3, points.Count);
        Assert.Equal(38.5, points[0].Latitude, 5);
        Assert.Equal(-120.2, points[0].Longitude, 5);
        Assert.Equal(43.252, points[2].Latitude, 5);
        Assert.Equal(-126.453, points[2].Longitude, 5);
    }

    [Fact]
    public void Polygon_and_fees_are_configurable()
    {
        var square = new[] { new GeoPoint(20.9, -89.7), new GeoPoint(21.0, -89.7), new GeoPoint(21.0, -89.6), new GeoPoint(20.9, -89.6) };
        var custom = new MeridaZoning(square, new OutsideMeridaFee(300m, 0m));

        Assert.False(custom.IsInsideRing(new GeoPoint(20.95, -89.55)));
        Assert.Equal(300m, custom.Classify(new GeoPoint(20.95, -89.55)).Surcharge);
    }
}
