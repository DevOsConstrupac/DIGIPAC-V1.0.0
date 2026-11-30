using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

// ---- Departamentos

public sealed record DepartmentResponse(
    int Id, string Code, string Name, int WarehouseId, string? WarehouseName, string? ManagerUserId, string? ManagerUsername, bool IsActive,
    int TrackedSupplies, int MissingSupplies, int LowSupplies, int OpenRequests);

public sealed class SaveDepartmentRequest
{
    [Required(ErrorMessage = "La clave es obligatoria."), RegularExpression("^[A-Za-z0-9-]{2,30}$", ErrorMessage = "La clave admite letras, dígitos y guion (2 a 30).")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(120, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 120 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la sucursal del departamento.")]
    public int WarehouseId { get; set; }

    /// <summary>Encargado: cualquier usuario activo (independiente de su rol).</summary>
    [StringLength(100)]
    public string? ManagerUserId { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed record DepartmentManagerCandidate(string Id, string Username, string Role, int? WarehouseId);

// ---- Existencia del departamento

/// <param name="Status">Out (agotado), Missing (hace falta), Low (por agotarse), Ok.</param>
public sealed record DepartmentSupplyRow(
    int OfficeSupplyId, string Code, string Name, string Category, string UnitOfMeasure, decimal Quantity, decimal MinimumQuantity,
    decimal ReorderPoint, decimal TargetQuantity, string? Location, string Status, string StatusLabel, decimal SuggestedQuantity,
    decimal GeneralAvailable, decimal PendingInRequests);

public sealed record DepartmentSupplyResponse(DepartmentResponse Department, IReadOnlyList<DepartmentSupplyRow> Rows);

public sealed class SaveDepartmentSupplyLevelsRequest
{
    [Range(1, int.MaxValue)] public int OfficeSupplyId { get; set; }
    [Range(typeof(decimal), "0", "100000000")] public decimal MinimumQuantity { get; set; }
    [Range(typeof(decimal), "0", "100000000")] public decimal ReorderPoint { get; set; }
    [Range(typeof(decimal), "0", "100000000")] public decimal TargetQuantity { get; set; }
    [StringLength(150)] public string? Location { get; set; }
}

public sealed class ConsumeDepartmentSupplyRequest
{
    [Range(1, int.MaxValue)] public int OfficeSupplyId { get; set; }
    [Range(typeof(decimal), "0.001", "100000000", ErrorMessage = "La cantidad debe ser mayor que cero.")] public decimal Quantity { get; set; }
    [StringLength(300)] public string? Notes { get; set; }
}

// ---- Solicitudes de resurtimiento

public sealed record OfficeSupplyRequestLineResponse(
    int Id, int OfficeSupplyId, string? Code, string? Name, string? UnitOfMeasure, decimal Quantity, decimal FulfilledQuantity,
    decimal PendingQuantity, decimal GeneralAvailable);

public sealed record OfficeSupplyRequestResponse(
    int Id, string Folio, int DepartmentId, string? DepartmentName, int WarehouseId, string? WarehouseName, string Status, string StatusLabel,
    string Source, string? Notes, string RequestedByUserId, DateTime CreatedAtUtc, string? DecidedByUserId, DateTime? DecidedAtUtc,
    string? DecisionNotes, DateTime? FulfilledAtUtc, IReadOnlyList<OfficeSupplyRequestLineResponse> Lines, IReadOnlyList<string> AvailableActions);

public sealed class CreateOfficeSupplyRequestLine
{
    [Range(1, int.MaxValue)] public int OfficeSupplyId { get; set; }
    [Range(typeof(decimal), "0.001", "100000000", ErrorMessage = "La cantidad debe ser mayor que cero.")] public decimal Quantity { get; set; }
}

public sealed class CreateOfficeSupplyRequest
{
    [Range(1, int.MaxValue)] public int DepartmentId { get; set; }
    [StringLength(500)] public string? Notes { get; set; }
    [MinLength(1, ErrorMessage = "Agrega al menos un insumo.")] public List<CreateOfficeSupplyRequestLine> Lines { get; set; } = [];
}

public sealed class OfficeSupplyRequestDecision
{
    [StringLength(500)] public string? Notes { get; set; }
}

public sealed class FulfillOfficeSupplyRequestLine
{
    [Range(1, int.MaxValue)] public int LineId { get; set; }
    [Range(typeof(decimal), "0", "100000000")] public decimal Quantity { get; set; }
}

public sealed class FulfillOfficeSupplyRequest
{
    [StringLength(500)] public string? Notes { get; set; }

    /// <summary>Sin partidas: se surte todo lo pendiente que alcance la existencia general.</summary>
    public List<FulfillOfficeSupplyRequestLine>? Lines { get; set; }
}

/// <summary>Resultado de la revisión diaria: avisos enviados y solicitudes automáticas generadas.</summary>
public sealed record SupplyReplenishmentRunResult(int DepartmentsChecked, int Notified, int RequestsCreated, int RequestLinesAdded);
