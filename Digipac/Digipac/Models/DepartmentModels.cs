namespace Digipac.Models;

/// <summary>
/// Tabla DEPARTAMENTOS: áreas propias de cada sucursal (Recepción, Caja, Ventas mostrador…) con su encargado, independientes
/// de los roles de permisos. El encargado recibe los avisos de insumos que hacen falta o están por agotarse.
/// </summary>
public sealed class Department
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    /// <summary>Sucursal/almacén al que pertenece; de su existencia general se resurten sus insumos.</summary>
    public int WarehouseId { get; set; }

    /// <summary>Usuario encargado (cualquier rol).</summary>
    public string? ManagerUserId { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public static class OfficeSupplyRequestStatuses
{
    public const string Requested = "Requested";
    public const string Approved = "Approved";

    /// <summary>Se surtió una parte; el resto sigue pendiente.</summary>
    public const string PartiallyFulfilled = "PartiallyFulfilled";
    public const string Fulfilled = "Fulfilled";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyCollection<string> Open = [Requested, Approved, PartiallyFulfilled];
}

public static class OfficeSupplyRequestSources
{
    public const string Manual = "Manual";

    /// <summary>Generada por la revisión diaria de existencias (hace falta / por agotarse).</summary>
    public const string Automatic = "Automatic";
}

/// <summary>Tabla SOLICITUDESINSUMOS: resurtimiento de insumos a un departamento desde la existencia general de su sucursal.</summary>
public sealed class OfficeSupplyRequest
{
    public int Id { get; set; }
    public int DepartmentId { get; set; }
    public int WarehouseId { get; set; }
    public string Status { get; set; } = OfficeSupplyRequestStatuses.Requested;
    public string Source { get; set; } = OfficeSupplyRequestSources.Manual;
    public string? Notes { get; set; }
    public string RequestedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public string? DecidedByUserId { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public string? DecisionNotes { get; set; }
    public DateTime? FulfilledAtUtc { get; set; }

    /// <summary>Prefijo del almacén al solicitar (congelado).</summary>
    public string? FolioPrefix { get; set; }

    public List<OfficeSupplyRequestLine> Lines { get; set; } = [];
    public byte[] RowVersion { get; set; } = [];

    public string Folio => Digipac.Services.Folios.Build(FolioPrefix, Digipac.Services.FolioTypes.SupplyRequest, Id);
}

/// <summary>Tabla PARTIDASSOLICITUDINSUMOS.</summary>
public sealed class OfficeSupplyRequestLine
{
    public int Id { get; set; }
    public int OfficeSupplyRequestId { get; set; }
    public int OfficeSupplyId { get; set; }
    public decimal Quantity { get; set; }
    public decimal FulfilledQuantity { get; set; }
}
