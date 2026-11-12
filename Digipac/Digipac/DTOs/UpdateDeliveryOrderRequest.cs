using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

public sealed class UpdateDeliveryOrderRequest : DeliveryOrderFieldsRequest
{
    [Required(ErrorMessage = "Falta la versión del pedido. Recarga la página e inténtalo de nuevo.")]
    [StringLength(64)]
    public string RowVersion { get; set; } = string.Empty;
}
