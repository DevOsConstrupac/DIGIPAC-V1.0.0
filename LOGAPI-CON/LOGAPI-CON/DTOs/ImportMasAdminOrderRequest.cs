using System.ComponentModel.DataAnnotations;

namespace LOGAPI_CON.DTOs;

/// <summary>Pedido importado desde MAS-Admin: mismos límites que el alta manual más el folio externo.</summary>
public sealed class ImportMasAdminOrderRequest : DeliveryOrderFieldsRequest
{
    [Required(ErrorMessage = "El folio de MAS-Admin es obligatorio.")]
    [StringLength(100, MinimumLength = 1)]
    public string ExternalFolio { get; set; } = string.Empty;
}
