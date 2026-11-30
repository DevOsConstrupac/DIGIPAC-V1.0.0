using System.Text.Json.Serialization;

namespace Digipac.Models;

/// <summary>Estatus del apartado físico. Los cuatro primeros son abiertos; los últimos los cierra el kárdex.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MaterialHoldStatus>))]
public enum MaterialHoldStatus
{
    /// <summary>Hay reserva en el sistema pero el material aún no se separa en el almacén.</summary>
    Pending = 1,

    /// <summary>Separado físicamente en una ubicación/zona, con responsable.</summary>
    Held = 2,

    /// <summary>Listo para revisión o conteo de material.</summary>
    ReadyForReview = 3,

    /// <summary>Contado y conforme: listo para entregar o embarcar.</summary>
    Verified = 4,

    /// <summary>Salió con la entrega del pedido.</summary>
    Delivered = 5,

    /// <summary>La reserva se liberó (cancelación, devolución o ajuste).</summary>
    Released = 6,

    /// <summary>Salió por traspaso a otro almacén (allá se abre un apartado nuevo).</summary>
    Transferred = 7,
}

public static class MaterialHoldSources
{
    public const string Sale = "Sale";
    public const string Transfer = "Transfer";
}

/// <summary>
/// Tabla APARTADOS: separación física del material reservado para un pedido (venta) o para el traspaso que lo surte, para
/// evitar cruces en el almacén. La cantidad abierta de un pedido × almacén × material siempre es igual a su reserva
/// pendiente en el kárdex (la concilia <c>MaterialHoldSynchronizer</c> al guardar).
/// </summary>
public sealed class MaterialHold
{
    public int Id { get; set; }
    public int WarehouseId { get; set; }
    public int MaterialId { get; set; }
    public int DeliveryOrderId { get; set; }

    /// <summary>Sale o Transfer (apartado en el origen de un traspaso ligado al pedido).</summary>
    public string Source { get; set; } = MaterialHoldSources.Sale;
    public int? WarehouseTransferId { get; set; }

    [JsonIgnore]
    public WarehouseTransfer? WarehouseTransfer { get; set; }

    public decimal Quantity { get; set; }

    /// <summary>Cantidad contada en la última revisión.</summary>
    public decimal? CountedQuantity { get; set; }

    public MaterialHoldStatus Status { get; set; } = MaterialHoldStatus.Pending;

    /// <summary>Ubicación o zona de apartado, texto libre (p. ej. "Andén 2 · tarima 4").</summary>
    public string? Location { get; set; }
    public string? ResponsibleUserId { get; set; }
    public string? Notes { get; set; }

    /// <summary>Folio del pedido al apartar (MER-VENTA-000123), para búsqueda y auditoría.</summary>
    public string? DocumentFolio { get; set; }

    /// <summary>Prefijo del almacén al crear el apartado (congelado).</summary>
    public string? FolioPrefix { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? HeldAtUtc { get; set; }
    public DateTime? ReadyAtUtc { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }

    public List<MaterialHoldEvent> Events { get; set; } = [];
    public byte[] RowVersion { get; set; } = [];

    public string Folio => Digipac.Services.Folios.Build(FolioPrefix, Digipac.Services.FolioTypes.Hold, Id);

    public bool IsOpen => Status is MaterialHoldStatus.Pending or MaterialHoldStatus.Held
        or MaterialHoldStatus.ReadyForReview or MaterialHoldStatus.Verified;
}

/// <summary>Tabla APARTADOSHISTORIAL: cada cambio de estatus, ubicación o cantidad del apartado.</summary>
public sealed class MaterialHoldEvent
{
    public long Id { get; set; }
    public int MaterialHoldId { get; set; }
    public MaterialHoldStatus? FromStatus { get; set; }
    public MaterialHoldStatus ToStatus { get; set; }
    public decimal Quantity { get; set; }
    public string? Location { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
