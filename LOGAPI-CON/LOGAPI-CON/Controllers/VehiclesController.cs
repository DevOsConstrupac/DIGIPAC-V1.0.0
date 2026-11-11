using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Services;
using LOGAPI_CON.Security;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace LOGAPI_CON.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class VehiclesController : ControllerBase
{
    private readonly IVehicleRepository _vehicles;

    public VehiclesController(IVehicleRepository vehicles)
    {
        _vehicles = vehicles;
    }

    [HttpGet]
    [Authorize(Roles =
    AppRoles.Administrator + "," +
    AppRoles.IT + "," +
    AppRoles.Owner + "," +
    AppRoles.Logistics + "," +
    AppRoles.Supervisor)]


    public async Task<ActionResult<IReadOnlyList<Vehicle>>> GetAll([FromServices] IUserScope scope, CancellationToken cancellationToken)
    {
        var warehouse = await scope.RequireAsync(cancellationToken);
        var vehicles = await _vehicles.GetAllAsync(cancellationToken);
        return Ok(vehicles.Where(vehicle => warehouse.Allows(vehicle.WarehouseId)).ToList());
    }

    [HttpGet("Available")]
    [Authorize(Roles =
    AppRoles.Administrator + "," +
    AppRoles.IT + "," +
    AppRoles.Owner + "," +
    AppRoles.Logistics + "," +
    AppRoles.Supervisor)]


    public async Task<ActionResult<IReadOnlyList<Vehicle>>> GetAvailable([FromServices] IUserScope scope, CancellationToken cancellationToken)
    {
        var warehouse = await scope.RequireAsync(cancellationToken);
        var vehicles = await _vehicles.GetAvailableAsync(cancellationToken);
        return Ok(vehicles.Where(vehicle => warehouse.Allows(vehicle.WarehouseId)).ToList());
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles =
    AppRoles.Administrator + "," +
    AppRoles.IT + "," +
    AppRoles.Owner + "," +
    AppRoles.Logistics + "," +
    AppRoles.Supervisor)]


    public async Task<ActionResult<Vehicle>> GetById(int id, CancellationToken cancellationToken)
    {
        var vehicle = await _vehicles.GetByIdAsync(id, cancellationToken);

        if (vehicle is null)
        {
            throw new NotFoundException("No se encontró el vehículo.", "vehicle.not_found");
        }
        return Ok(vehicle);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Administrator + "," + AppRoles.IT + "," + AppRoles.Owner + "," + AppRoles.Logistics)]

    public async Task<ActionResult<Vehicle>> Create([FromBody] CreateVehicleRequest request, CancellationToken cancellationToken)
    {
        var vehicle = new Vehicle
        {
            Name = request.Name.Trim(),
            Capacity = request.Capacity,
            Brand = request.Brand.Trim(),
            Model = request.Model.Trim(),
            LicensePlate = request.LicensePlate.Trim().ToUpperInvariant(),
            WarehouseId = request.WarehouseId,
            IsAvailable = request.IsAvailable
        };

        var createdVehicle = await _vehicles.CreateAsync(vehicle, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = createdVehicle.Id }, createdVehicle);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Administrator + "," + AppRoles.IT + "," + AppRoles.Owner + "," + AppRoles.Logistics)]

    public async Task<ActionResult<Vehicle>> Update(int id, [FromBody] UpdateVehicleRequest request, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? User.Identity?.Name;

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new UnauthorizedAppException("No se pudo identificar al usuario autenticado.", "auth.unauthorized");
        }

        var vehicle = await _vehicles.GetByIdAsync(id, cancellationToken);

        if(vehicle is null)
        {
            throw new NotFoundException("No se encontró el vehículo.", "vehicle.not_found");
        }

        if (vehicle.CurrentLoadId is not null && request.IsAvailable)
        {
            throw new ConflictException(
                $"La unidad está asignada a la carga #{vehicle.CurrentLoadId}. Se libera automáticamente al registrar su retorno.",
                "vehicle.in_active_load");
        }

        // Alta/baja administrativa: independiente del candado de carga. Si se omite, no cambia.
        var targetIsActive = request.IsActive ?? vehicle.IsActive;

        if (targetIsActive != vehicle.IsActive)
        {
            if (!targetIsActive && vehicle.CurrentLoadId is not null)
            {
                // Esta regla también permite a LoadLifecycleService distinguir el candado heredado.
                throw new ConflictException(
                    $"No puedes dar de baja la unidad mientras tenga la carga #{vehicle.CurrentLoadId} activa. " +
                    "Registra primero su retorno.",
                    "vehicle.deactivate_in_active_load");
            }

            if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 5)
            {
                throw new BadRequestException(
                    "Indica el motivo del alta o baja de la unidad (mínimo 5 caracteres).",
                    "vehicle.status_reason_required");
            }
        }

        vehicle.Name = request.Name.Trim();
        vehicle.Capacity = request.Capacity;
        vehicle.Brand = request.Brand.Trim();
        vehicle.Model = request.Model.Trim();
        vehicle.LicensePlate = request.LicensePlate.Trim().ToUpperInvariant();
        vehicle.WarehouseId = request.WarehouseId;
        vehicle.IsAvailable = request.IsAvailable;
        vehicle.IsActive = targetIsActive;

        if (request.GpsDeviceId is not null)
        {
            vehicle.GpsDeviceId = string.IsNullOrWhiteSpace(request.GpsDeviceId) ? null : request.GpsDeviceId.Trim();
        }

        var updated = await _vehicles.UpdateAsync(vehicle, userId, request.Reason, cancellationToken);

        if (!updated)
        {
            throw new NotFoundException("No se encontró el vehículo a actualizar.", "vehicle.not_found");
        }

        var updatedVehicle = await _vehicles.GetByIdAsync(id, cancellationToken);

        return Ok(updatedVehicle);
    }
}

/// <summary>
/// Datos comunes de alta y edición de una unidad, alineados con VEHICLES
/// (Name/Brand/Model nvarchar(150), LicensePlate nvarchar(50), Capacity decimal(12,2)).
/// </summary>
public abstract class VehicleFieldsRequest
{
    /// <summary>Almacén o sucursal base (null = flota compartida entre sucursales).</summary>
    public int? WarehouseId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre {2} y {1} caracteres.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "La marca es obligatoria.")]
    [StringLength(150, MinimumLength = 1, ErrorMessage = "La marca debe tener entre {2} y {1} caracteres.")]
    public string Brand { get; set; } = string.Empty;

    [Required(ErrorMessage = "El modelo es obligatorio.")]
    [StringLength(150, MinimumLength = 1, ErrorMessage = "El modelo debe tener entre {2} y {1} caracteres.")]
    public string Model { get; set; } = string.Empty;

    [Required(ErrorMessage = "Las placas son obligatorias.")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "Las placas deben tener entre {2} y {1} caracteres.")]
    public string LicensePlate { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "9999999999", ErrorMessage = "La capacidad debe estar entre {1} y {2} kg.")]
    public decimal Capacity { get; set; }

    public bool IsAvailable { get; set; } = true;
}

public sealed class CreateVehicleRequest : VehicleFieldsRequest
{
}

public sealed class UpdateVehicleRequest : VehicleFieldsRequest
{
    /// <summary>Motivo del cambio (obligatorio, mínimo 5 caracteres, si cambia el alta/baja).</summary>
    [StringLength(500)]
    public string? Reason { get; set; } = string.Empty;

    /// <summary>Alta (true) o baja (false) administrativa. Null = sin cambio.</summary>
    public bool? IsActive { get; set; }

    /// <summary>Equipo GPS instalado (IMEI/serie). Null = sin cambio; vacío = desvincular.</summary>
    [StringLength(100)]
    public string? GpsDeviceId { get; set; }
}
