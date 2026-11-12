using Digipac.Errors;
using Digipac.Services;
using Digipac.DTOs;
using Digipac.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;

namespace Digipac.Controllers;

[ApiController]
[Route("api/[controller]")]

public sealed class AuthController : ControllerBase
{
    public const string PasswordResetRateLimit = "password-reset";

    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);

        if (result is null)
        {
            throw new UnauthorizedAppException("Usuario o contraseña incorrectos.", "auth.invalid_credentials");
        }

        return Ok(result);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<CurrentUserResponse>> Me(
        [FromServices] ICurrentUser currentUser,
        [FromServices] IUserScope scope,
        [FromServices] Digipac.Data.AppDbContext db,
        CancellationToken cancellationToken)
    {
        var warehouse = await scope.GetAsync(cancellationToken);
        var userId = currentUser.RequireId();
        var own = await db.AuthUsers.AsNoTracking().Where(user => user.Id == userId).Select(user => user.WarehouseId).FirstOrDefaultAsync(cancellationToken);
        var name = own is null ? null : await db.Warehouses.AsNoTracking().Where(item => item.Id == own).Select(item => item.Name).FirstOrDefaultAsync(cancellationToken);
        return Ok(new CurrentUserResponse(currentUser.Username ?? string.Empty, currentUser.Role ?? string.Empty, own, name, warehouse.IsGlobal, warehouse.IsUnassigned));
    }

    /// <summary>Siempre 202 con el mismo mensaje, exista o no la cuenta, para no permitir enumerar usuarios.</summary>
    [HttpPost("password-reset/request")]
    [EnableRateLimiting(PasswordResetRateLimit)]
    public async Task<ActionResult<PasswordResetAcceptedResponse>> RequestPasswordReset(
        [FromBody] PasswordResetRequest request,
        [FromServices] PasswordResetService passwordReset,
        CancellationToken cancellationToken)
    {
        await passwordReset.RequestAsync(request.Identifier, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        return Accepted(new PasswordResetAcceptedResponse(PasswordResetService.AcceptedMessage));
    }

    [HttpPost("password-reset/validate")]
    [EnableRateLimiting(PasswordResetRateLimit)]
    public async Task<ActionResult<PasswordResetTokenInfo>> ValidatePasswordReset(
        [FromBody] PasswordResetValidateRequest request,
        [FromServices] PasswordResetService passwordReset,
        CancellationToken cancellationToken)
        => Ok(await passwordReset.ValidateAsync(request.Token, cancellationToken));

    [HttpPost("password-reset/confirm")]
    [EnableRateLimiting(PasswordResetRateLimit)]
    public async Task<IActionResult> ConfirmPasswordReset(
        [FromBody] PasswordResetConfirmRequest request,
        [FromServices] PasswordResetService passwordReset,
        CancellationToken cancellationToken)
    {
        await passwordReset.ResetAsync(request.Token, request.NewPassword, cancellationToken);
        return NoContent();
    }
}
