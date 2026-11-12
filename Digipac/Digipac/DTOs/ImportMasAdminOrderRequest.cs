using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

public sealed class ImportMasAdminOrderRequest : DeliveryOrderFieldsRequest
{
    [Required(ErrorMessage = "El folio de MAS-Admin es obligatorio.")]
    [StringLength(100, MinimumLength = 1)]
    public string ExternalFolio { get; set; } = string.Empty;
}
