using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

public sealed record MaterialHoldEventResponse(
    long Id, string? FromStatus, string ToStatus, string ToStatusLabel, decimal Quantity, string? Location, string UserId, string? Notes, DateTime CreatedAtUtc);

public sealed record MaterialHoldResponse(
    int Id,
    string Folio,
    int WarehouseId,
    string? WarehouseName,
    int MaterialId,
    string? MaterialKey,
    string? MaterialDescription,
    string? UnitOfMeasure,
    int DeliveryOrderId,
    string? DocumentFolio,
    string Source,
    int? WarehouseTransferId,
    string? TransferFolio,
    decimal Quantity,
    decimal? CountedQuantity,
    string Status,
    string StatusLabel,
    bool IsOpen,
    string? Location,
    string? ResponsibleUserId,
    string? Notes,
    DateTime CreatedAtUtc,
    DateTime? HeldAtUtc,
    DateTime? ReadyAtUtc,
    DateTime? VerifiedAtUtc,
    DateTime? ClosedAtUtc,
    IReadOnlyList<string> AvailableActions,
    IReadOnlyList<MaterialHoldEventResponse>? Events = null);

public sealed record MaterialHoldSummary(string Status, string Label, int Count, decimal Quantity);

public sealed record MaterialHoldListResponse(IReadOnlyList<MaterialHoldSummary> Summary, IReadOnlyList<MaterialHoldResponse> Items);

public sealed class PlaceMaterialHoldRequest
{
    [Required(ErrorMessage = "Indica la ubicación o zona donde quedó apartado el material."),
     StringLength(150, MinimumLength = 2, ErrorMessage = "La ubicación debe tener entre 2 y 150 caracteres.")]
    public string Location { get; set; } = string.Empty;

    /// <summary>Responsable del apartado; vacío = el usuario que aparta.</summary>
    [StringLength(100)]
    public string? ResponsibleUserId { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class MaterialHoldNotesRequest
{
    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class VerifyMaterialHoldRequest
{
    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "La cantidad contada no puede ser negativa.")]
    public decimal CountedQuantity { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
