using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

public static class OrderFieldLimits
{
    public const int CustomerMaxLength = 200;
    public const int AddressMinLength = 5;
    public const int AddressMaxLength = 500;
    public const int SectorMaxLength = 100;
    public const string WeightMin = "0.01";
    public const string WeightMax = "9999999999";
}

public abstract class DeliveryOrderFieldsRequest
{
    [Required(ErrorMessage = "El cliente es obligatorio.")]
    [StringLength(OrderFieldLimits.CustomerMaxLength, MinimumLength = 1,
        ErrorMessage = "El cliente debe tener entre {2} y {1} caracteres.")]
    public string Customer { get; set; } = string.Empty;

    [Range(typeof(decimal), OrderFieldLimits.WeightMin, OrderFieldLimits.WeightMax,
        ErrorMessage = "El peso debe estar entre {1} y {2} kg.")]
    public decimal Weight { get; set; }

    [Required(ErrorMessage = "La dirección de entrega es obligatoria.")]
    [StringLength(OrderFieldLimits.AddressMaxLength, MinimumLength = OrderFieldLimits.AddressMinLength,
        ErrorMessage = "La dirección debe tener entre {2} y {1} caracteres.")]
    public string DeliveryAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "El sector es obligatorio.")]
    [StringLength(OrderFieldLimits.SectorMaxLength, MinimumLength = 1,
        ErrorMessage = "El sector debe tener entre {2} y {1} caracteres.")]
    public string Sector { get; set; } = string.Empty;

    [Range(-90, 90)] public decimal? DeliveryLatitude { get; set; }
    [Range(-180, 180)] public decimal? DeliveryLongitude { get; set; }

    public DateTime? ScheduledDate { get; set; }
}

public sealed class CreateDeliveryOrderRequest : DeliveryOrderFieldsRequest
{
}
