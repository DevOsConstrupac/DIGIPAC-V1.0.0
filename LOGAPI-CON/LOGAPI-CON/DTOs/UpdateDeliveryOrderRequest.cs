using System.ComponentModel.DataAnnotations;

namespace LOGAPI_CON.DTOs;

/// <summary>Edición de los datos de captura: mismos límites que el alta (<see cref="DeliveryOrderFieldsRequest"/>).</summary>
public sealed class UpdateDeliveryOrderRequest : DeliveryOrderFieldsRequest
{
    /// <summary>
    /// RowVersion (base64) con la que el usuario vio el pedido. Si alguien lo modificó después
    /// (otra edición, un cambio de estatus, una asignación a carga), la edición se rechaza con 409.
    /// </summary>
    [Required(ErrorMessage = "Falta la versión del pedido. Recarga la página e inténtalo de nuevo.")]
    [StringLength(64)]
    public string RowVersion { get; set; } = string.Empty;
}
