using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AppPolicies.CanManageUsers)]
public class UsersController : ControllerBase
{
    private readonly IAuthUserRepository _users;
    private readonly IPasswordHasher<AuthUser> _passwordHasher;
    private readonly PasswordResetService _passwordReset;

    public UsersController(
        IAuthUserRepository users,
        IPasswordHasher<AuthUser> passwordHasher,
        PasswordResetService passwordReset)
    {
        _users = users;
        _passwordHasher = passwordHasher;
        _passwordReset = passwordReset;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var users = await _users.GetAllAsync(cancellationToken);

        return Ok(users.Select(ToResponse).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UserResponse>> GetById(
        string id,
        CancellationToken cancellationToken)
    {
        var user = await _users.FindByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.", "users.not_found");

        return Ok(ToResponse(user));
    }

    [HttpGet("capabilities")]
    public ActionResult<object> GetCapabilities()
    {
        var isIt = User.IsInRole(AppRoles.IT);

        return Ok(new
        {
            canCreate = isIt,
            canChangeRoles = isIt,
            canChangeStatus = isIt,
            canIssuePasswordReset = AppPolicies.Roles[AppPolicies.CanResetPasswords].Any(User.IsInRole),
            assignableRoles = AppRoles.All.Where(CanAssignRole).ToList()
        });
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.CanCreateUsers)]
    public async Task<ActionResult<UserResponse>> Create(
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();

        if (string.IsNullOrWhiteSpace(username))
            throw new BadRequestException("El usuario es obligatorio.", "users.username_required");

        if (string.IsNullOrWhiteSpace(request.Password))
            throw new BadRequestException("La contraseña es obligatoria.", "users.password_required");

        EnsureAssignableRole(request.Role);

        var existing = await _users.FindByUsernameAsync(
            username, cancellationToken);

        if (existing is not null)
            throw new ConflictException("El nombre de usuario ya existe.", "users.duplicate_username");

        var email = await NormalizeEmailAsync(request.Email, null, cancellationToken);

        var user = new AuthUser
        {
            Id = Guid.NewGuid().ToString("N"),
            Username = username,
            Role = request.Role,
            Email = email,
            WarehouseId = await ValidateWarehouseAsync(request.WarehouseId, request.Role, cancellationToken),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user, request.Password);

        var created = await _users.CreateAsync(user, cancellationToken);

        if (!created)
            throw new ConflictException("No se pudo crear el usuario.", "users.create_failed");

        var response = ToResponse(user);

        return CreatedAtAction(
            nameof(GetById),
            new { id = user.Id },
            response);
    }

    [HttpPut("{id}/role")]
    [Authorize(Policy = AppPolicies.CanChangeUserRoles)]
    public async Task<ActionResult<UserResponse>> UpdateRole(
        string id,
        [FromBody] UpdateUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        EnsureAssignableRole(request.Role);

        var user = await _users.FindByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.", "users.not_found");

        if (user.Id == CurrentUserId())
            throw new BadRequestException("No puedes modificar tu propio rol.", "users.self_role_change");

        if (!CanManageTarget(user.Role))
            throw new ForbiddenException(
                "No puedes modificar a un usuario con un rol de jerarquía igual o superior a la tuya.",
                "users.hierarchy");

        if (user.Role == AppRoles.IT && request.Role != AppRoles.IT && user.IsActive &&
            await CountActiveItAsync(cancellationToken) <= 1)
            throw new ConflictException("No puedes quitar el rol a la última cuenta activa de IT.", "users.last_it");

        user.Role = request.Role;

        if (!await _users.UpdateAsync(user, cancellationToken))
            throw new ConflictException("No se pudo actualizar el usuario.", "users.update_failed");

        return Ok(ToResponse(user));
    }

    [HttpPut("{id}/email")]
    [Authorize(Policy = AppPolicies.CanCreateUsers)]
    public async Task<ActionResult<UserResponse>> UpdateEmail(
        string id,
        [FromBody] UpdateUserEmailRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _users.FindByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.", "users.not_found");

        if (user.Id != CurrentUserId() && !RoleHierarchy.CanAssign(User, user.Role))
            throw new ForbiddenException("No puedes modificar a un usuario con un rol de jerarquía igual o superior a la tuya.", "users.hierarchy");

        user.Email = await NormalizeEmailAsync(request.Email, user.Id, cancellationToken);

        if (!await _users.UpdateAsync(user, cancellationToken))
            throw new ConflictException("No se pudo actualizar el usuario.", "users.update_failed");

        return Ok(ToResponse(user));
    }

    /// <summary>Enlace de un solo uso para entregarlo en persona (cuentas sin correo).</summary>
    [HttpPut("{id}/warehouse")]
    [Authorize(Policy = AppPolicies.CanCreateUsers)]
    public async Task<ActionResult<UserResponse>> UpdateWarehouse(
        string id,
        [FromBody] UpdateUserWarehouseRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _users.FindByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.", "users.not_found");

        if (!RoleHierarchy.CanAssign(User, user.Role))
            throw new ForbiddenException("No puedes modificar a un usuario con un rol de jerarquía igual o superior a la tuya.", "users.hierarchy");

        user.WarehouseId = await ValidateWarehouseAsync(request.WarehouseId, user.Role, cancellationToken);
        if (user.DepartmentId is { } departmentId && !await DepartmentFitsAsync(departmentId, user.WarehouseId, cancellationToken))
            user.DepartmentId = null; // el departamento era de la sucursal anterior

        if (!await _users.UpdateAsync(user, cancellationToken))
            throw new ConflictException("No se pudo actualizar el usuario.", "users.update_failed");

        return Ok(ToResponse(user));
    }

    /// <summary>Departamentos que se pueden asignar a los usuarios (activos e inactivos, para mostrar el nombre de los ya asignados).</summary>
    [HttpGet("departments")]
    public async Task<ActionResult<IReadOnlyList<UserDepartmentOption>>> Departments(CancellationToken cancellationToken)
    {
        var db = HttpContext.RequestServices.GetRequiredService<Digipac.Data.AppDbContext>();
        return Ok(await db.Departments.AsNoTracking()
            .OrderBy(item => item.WarehouseId).ThenBy(item => item.Name)
            .Select(item => new UserDepartmentOption(item.Id, item.Code, item.Name, item.WarehouseId, item.IsActive))
            .ToListAsync(cancellationToken));
    }

    /// <summary>Departamento o área del usuario: acota los KPIs del reloj checador que ve el encargado del departamento.</summary>
    [HttpPut("{id}/department")]
    [Authorize(Policy = AppPolicies.CanCreateUsers)]
    public async Task<ActionResult<UserResponse>> UpdateDepartment(
        string id,
        [FromBody] UpdateUserDepartmentRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _users.FindByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.", "users.not_found");

        if (!RoleHierarchy.CanAssign(User, user.Role))
            throw new ForbiddenException("No puedes modificar a un usuario con un rol de jerarquía igual o superior a la tuya.", "users.hierarchy");

        if (request.DepartmentId is { } departmentId && !await DepartmentFitsAsync(departmentId, user.WarehouseId, cancellationToken))
            throw new BadRequestException("El departamento no existe, está inactivo o es de otra sucursal.", "users.invalid_department");

        user.DepartmentId = request.DepartmentId;

        if (!await _users.UpdateAsync(user, cancellationToken))
            throw new ConflictException("No se pudo actualizar el usuario.", "users.update_failed");

        return Ok(ToResponse(user));
    }

    [HttpPost("{id}/password-reset-link")]
    [Authorize(Policy = AppPolicies.CanResetPasswords)]
    public async Task<ActionResult<PasswordResetLinkResponse>> IssuePasswordResetLink(
        string id,
        CancellationToken cancellationToken)
    {
        var user = await _users.FindByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.", "users.not_found");

        if (user.Id == CurrentUserId())
            throw new BadRequestException("Para tu propia cuenta usa «¿Olvidaste tu contraseña?» en el inicio de sesión.", "users.self_reset");

        if (!RoleHierarchy.CanAssign(User, user.Role))
            throw new ForbiddenException("No puedes restablecer la contraseña de un usuario con un rol de jerarquía igual o superior a la tuya.", "users.hierarchy");

        var issuer = CurrentUserId() ?? throw new UnauthorizedAppException("No se pudo identificar al usuario autenticado.");
        return Ok(await _passwordReset.IssueLinkAsync(user, issuer, cancellationToken));
    }

    [HttpPatch("{id}/status")]
    [Authorize(Policy = AppPolicies.CanChangeUserStatus)]
    public async Task<ActionResult<UserResponse>> UpdateStatus(
        string id,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _users.FindByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.", "users.not_found");

        if (user.Id == CurrentUserId())
            throw new BadRequestException("No puedes desactivar tu propia cuenta.", "users.self_deactivation");

        if (!CanManageTarget(user.Role))
            throw new ForbiddenException(
                "No puedes modificar a un usuario con un rol de jerarquía igual o superior a la tuya.",
                "users.hierarchy");

        if (!request.IsActive && user.Role == AppRoles.IT && await CountActiveItAsync(cancellationToken) <= 1)
            throw new ConflictException("No puedes desactivar la última cuenta activa de IT.", "users.last_it");

        user.IsActive = request.IsActive;

        if (!await _users.UpdateAsync(user, cancellationToken))
            throw new ConflictException("No se pudo actualizar el usuario.", "users.update_failed");

        return Ok(ToResponse(user));
    }

    private void EnsureAssignableRole(string role)
    {
        if (!IsKnownRole(role))
            throw new BadRequestException("El rol indicado no existe.", "users.unknown_role");

        if (!CanAssignRole(role))
            throw new ForbiddenException($"Tu rol no puede asignar el rol {role}.", "users.role_not_assignable");
    }

    private async Task<int> CountActiveItAsync(CancellationToken cancellationToken)
    {
        var allUsers = await _users.GetAllAsync(cancellationToken);
        return allUsers.Count(u => u.Role == AppRoles.IT && u.IsActive);
    }

    private bool CanManageTarget(string targetRole) => RoleHierarchy.CanAssign(User, targetRole);

    private bool CanAssignRole(string role) => RoleHierarchy.CanAssign(User, role);

    private async Task<int?> ValidateWarehouseAsync(int? warehouseId, string role, CancellationToken cancellationToken)
    {
        if (warehouseId is null)
        {
            return AppRoles.HasGlobalScope(role)
                ? null
                : throw new BadRequestException("Asigna un almacén o sucursal: los roles operativos solo trabajan con la suya.", "users.warehouse_required");
        }

        var db = HttpContext.RequestServices.GetRequiredService<Digipac.Data.AppDbContext>();
        var exists = await db.Warehouses.AnyAsync(item => item.Id == warehouseId && item.IsActive, cancellationToken);
        return exists ? warehouseId : throw new BadRequestException("El almacén o sucursal no existe o está inactivo.", "users.invalid_warehouse");
    }

    /// <summary>Departamento activo y de la misma sucursal del usuario (los usuarios globales pueden estar en cualquiera).</summary>
    private async Task<bool> DepartmentFitsAsync(int departmentId, int? warehouseId, CancellationToken cancellationToken)
    {
        var db = HttpContext.RequestServices.GetRequiredService<Digipac.Data.AppDbContext>();
        return await db.Departments.AsNoTracking().AnyAsync(
            item => item.Id == departmentId && item.IsActive && (warehouseId == null || item.WarehouseId == warehouseId), cancellationToken);
    }

    private async Task<string?> NormalizeEmailAsync(string? email, string? userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        var normalized = email.Trim().ToLowerInvariant();

        if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(normalized) || normalized.Length > 200)
            throw new BadRequestException("El correo no tiene un formato válido.", "users.invalid_email");

        if (await _users.EmailInUseAsync(normalized, userId, cancellationToken))
            throw new ConflictException("El correo ya está registrado en otra cuenta.", "users.duplicate_email");

        return normalized;
    }

    private static bool IsKnownRole(string role)
    {
        return AppRoles.All.Contains(role, StringComparer.Ordinal);
    }

    private string? CurrentUserId()
    {
        return User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;
    }

    private static UserResponse ToResponse(AuthUser user)
    {
        return new UserResponse
        {
            Id = user.Id,
            Username = user.Username,
            Role = user.Role,
            IsActive = user.IsActive,
            Email = user.Email,
            WarehouseId = user.WarehouseId,
            DepartmentId = user.DepartmentId,
            CreatedAtUtc = user.CreatedAt
        };
    }
}
