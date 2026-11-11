namespace LOGAPI_CON.Models;

/// <summary>
/// Lista de precios. Sin alcance aplica a todos; puede acotarse a una sucursal/almacén, a un cliente
/// y/o a una temporada o evento (p. ej. "El Buen Fin") con vigencia por días de calendario.
/// Al cotizar gana la lista más específica (cliente &gt; sucursal &gt; temporada) y luego la de mayor prioridad.
/// </summary>
public sealed class PriceList
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Currency { get; set; } = "MXN";

    /// <summary>Sucursal o almacén al que aplica (null = todos).</summary>
    public int? WarehouseId { get; set; }

    /// <summary>Cliente al que aplica (null = todos).</summary>
    public int? CustomerId { get; set; }

    /// <summary>Temporada o evento especial (p. ej. "El Buen Fin 2026").</summary>
    public string? SeasonName { get; set; }

    /// <summary>Primer día de vigencia (día de calendario de negocio; null = sin inicio).</summary>
    public DateTime? ValidFrom { get; set; }

    /// <summary>Último día de vigencia, inclusive (día de calendario de negocio; null = sin fin).</summary>
    public DateTime? ValidTo { get; set; }

    /// <summary>Desempate entre listas igual de específicas: mayor número gana.</summary>
    public int Priority { get; set; }

    public bool IsActive { get; set; } = true;
    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public byte[] RowVersion { get; set; } = [];

    public List<PriceListItem> Items { get; set; } = [];
}

/// <summary>Precio de un material dentro de una lista (opcionalmente por volumen).</summary>
public sealed class PriceListItem
{
    public int Id { get; set; }
    public int PriceListId { get; set; }
    public PriceList PriceList { get; set; } = null!;
    public int MaterialId { get; set; }

    /// <summary>Precio unitario antes de impuestos.</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>Cantidad mínima para que aplique este precio (escalas por volumen).</summary>
    public decimal MinQuantity { get; set; } = 1m;
}
