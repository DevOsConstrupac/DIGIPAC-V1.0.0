using Digipac.DTOs;
using Digipac.Models;
using Digipac.Services.Sessions;
using Microsoft.AspNetCore.Identity;

namespace Digipac.Services
{
    public sealed class AuthService : IAuthService
    {
        private readonly IAuthUserRepository _users;
        private readonly IPasswordHasher<AuthUser> _passwordHasher;
        private readonly UserSessionService _sessions;
        private readonly ILogger<AuthService> _logger;

        private static readonly AuthUser DummyUser = new() { Id = "timing-guard", Username = "timing-guard" };
        private static readonly string DummyHash = new PasswordHasher<AuthUser>().HashPassword(DummyUser, Guid.NewGuid().ToString("N"));

        public AuthService(
            IAuthUserRepository users,
            IPasswordHasher<AuthUser> passwordHasher,
            UserSessionService sessions,
            ILogger<AuthService> logger)
        {
            _users = users;
            _passwordHasher = passwordHasher;
            _sessions = sessions;
            _logger = logger;
        }

        public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
        {
            var user = await _users.FindByUsernameAsync(request.Username.Trim(), cancellationToken);

            if (user is null || !user.IsActive)
            {
                // Se calcula el hash aunque el usuario no exista para que el tiempo de respuesta no permita enumerar cuentas.
                _passwordHasher.VerifyHashedPassword(DummyUser, DummyHash, request.Password);
                _logger.LogInformation("Inicio de sesión rechazado para {Username}: usuario inexistente o inactivo.", request.Username.Trim());
                return null;
            }

            var passwordResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

            if (passwordResult == PasswordVerificationResult.Failed)
            {
                _logger.LogInformation("Inicio de sesión rechazado para {Username}: contraseña incorrecta.", user.Username);
                return null;
            }

            if (passwordResult == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
                await _users.UpdateAsync(user, cancellationToken);
            }

            // Sesión con renovación silenciosa y límite de jornada (Auth:Session:*) + entrada en el reloj checador.
            return await _sessions.StartAsync(user, cancellationToken);
        }
    }
}
