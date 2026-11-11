using System.ComponentModel.DataAnnotations;

namespace LOGAPI_CON.DTOs;

public sealed class SavePriceListItemRequest
{
    [Range(1, int.MaxValue)]
    public int MaterialId { get; set; }

    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El precio debe ser mayor o igual a {1}.")]
    public decimal UnitPrice { get; set; }

    [Range(typeof(decimal), "0.001", "999999999999", ErrorMessage = "La cantidad mínima debe ser mayor a cero.")]
    public decimal MinQuantity { get; set; } = 1m;
}

/// <summary>Alta o edición completa de una lista de precios (encabezado + partidas).</summary>
public sealed class SavePriceListRequest
{
    [Required(ErrorMessage = "La clave es obligatoria."), StringLength(50, MinimumLength = 2)]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(150, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(10)]
    public string Currency { get; set; } = "MXN";

    [Range(1, int.MaxValue)]
    public int? WarehouseId { get; set; }

    [Range(1, int.MaxValue)]
    public int? CustomerId { get; set; }

    /// <summary>Temporada o evento (p. ej. "El Buen Fin 2026"). Si se indica, la vigencia es obligatoria.</summary>
    [StringLength(100)]
    public string? SeasonName { get; set; }

    /// <summary>Primer día de vigencia (día de calendario, zona de negocio).</summary>
    public DateTime? ValidFrom { get; set; }

    /// <summary>Último día de vigencia, inclusive.</summary>
    public DateTime? ValidTo { get; set; }

    [Range(0, 1000)]
    public int Priority { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>RowVersion (base64) al editar; evita pisar cambios de otro usuario.</summary>
    [StringLength(64)]
    public string? RowVersion { get; set; }

    [MaxLength(2000, ErrorMessage = "Una lista admite hasta 2000 partidas.")]
    public List<SavePriceListItemRequest> Items { get; set; } = [];
}

public sealed record PriceListItemResponse(
    int Id,
    int MaterialId,
    string MaterialSourceKey,
    string MaterialDescription,
    string UnitOfMeasure,
    decimal UnitPrice,
    decimal MinQuantity,
    decimal SuggestedPrice);

public sealed record PriceListSummary(
    int Id,
    string Code,
    string Name,
    string Currency,
    int? WarehouseId,
    string? WarehouseName,
    int? CustomerId,
    string? CustomerName,
    string? SeasonName,
    DateTime? ValidFrom,
    DateTime? ValidTo,
    int Priority,
    bool IsActive,
    bool IsCurrentlyValid,
    int ItemsCount);

public sealed record PriceListDetail(
    PriceListSummary Summary,
    string? Description,
    string RowVersion,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<PriceListItemResponse> Items);

/// <summary>
/// Precio resuelto para un material en un contexto (sucursal, cliente, fecha, cantidad).
/// <c>Source</c> es "PriceList" o "MaterialSuggestedPrice" (sin lista aplicable).
/// </summary>
public sealed record PriceQuote(
    int MaterialId,
    string MaterialDescription,
    decimal Quantity,
    decimal UnitPrice,
    decimal BasePrice,
    decimal DiscountPercent,
    decimal Subtotal,
    string Currency,
    string Source,
    int? PriceListId,
    string? PriceListName,
    string? SeasonName,
    string Explanation);

public sealed record CustomerSummary(
    int Id,
    string CustomerCode,
    string LegalName,
    string? TaxId,
    string ContactName,
    string Phone,
    string DefaultDeliveryAddress,
    string? DefaultSector,
    bool IsActive);
