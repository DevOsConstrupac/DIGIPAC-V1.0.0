using System.Data.Common;
using System.Net.Sockets;
using Digipac.Models;
using Digipac.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Data;

/// <summary>
/// Migra con reintentos y siembra lo mínimo para el primer inicio de sesión. Es idempotente: reinicios o réplicas
/// sobre la misma base no duplican nada. Configuración en Documentation/Despliegue.md.
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, string contentRootPath, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<AppDbContext>();
        var configuration = provider.GetRequiredService<IConfiguration>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("Digipac.Startup");

        var retry = new StartupRetryOptions(
            configuration.GetValue("Database:StartupRetry:MaxAttempts", 10),
            TimeSpan.FromSeconds(configuration.GetValue("Database:StartupRetry:DelaySeconds", 2.0)));

        if (configuration.GetValue("Database:ApplyMigrationsOnStartup", true))
        {
            // EF Core 9+ toma un candado de migración: si dos réplicas arrancan a la vez, la segunda espera y no encuentra nada pendiente.
            await RetryAsync(async ct =>
            {
                var pending = (await db.Database.GetPendingMigrationsAsync(ct)).ToList();
                if (pending.Count > 0)
                {
                    logger.LogInformation("Aplicando {Count} migración(es): {Migrations}", pending.Count, string.Join(", ", pending));
                }

                await db.Database.MigrateAsync(ct);
            }, retry, logger, cancellationToken);
        }
        else
        {
            var pending = await RetryAsync(
                async ct => (await db.Database.GetPendingMigrationsAsync(ct)).ToList(), retry, logger, cancellationToken);

            if (pending.Count > 0)
            {
                throw new InvalidOperationException(
                    $"La base de datos tiene {pending.Count} migración(es) pendiente(s): {string.Join(", ", pending)}. " +
                    "Aplícalas con 'dotnet ef database update' (o el script de 'dotnet ef migrations script --idempotent') " +
                    "o define Database:ApplyMigrationsOnStartup=true para que la API las aplique al arrancar.");
            }
        }

        await MaterialCatalogSeed.ApplyAsync(db, Path.Combine(contentRootPath, "Database", "002_ImportMaterials.sql"), cancellationToken);

        if (configuration.GetValue("Database:SeedSampleData", false))
        {
            await SalesSampleDataSeed.ApplyAsync(db, DateTime.UtcNow, cancellationToken);
            logger.LogInformation("Datos iniciales de ventas verificados (Database:SeedSampleData).");
        }

        await DataSeeder.SeedAsync(
            db,
            provider.GetRequiredService<IPasswordHasher<AuthUser>>(),
            BootstrapUserOptions.FromConfiguration(configuration),
            logger,
            DateTime.UtcNow,
            cancellationToken);
    }

    public sealed record StartupRetryOptions(int MaxAttempts, TimeSpan InitialDelay)
    {
        public static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds(30);
    }

    public static async Task RetryAsync(Func<CancellationToken, Task> action, StartupRetryOptions options, ILogger logger, CancellationToken cancellationToken)
    {
        await RetryAsync(async ct =>
        {
            await action(ct);
            return true;
        }, options, logger, cancellationToken);
    }

    /// <summary>Solo reintenta errores de conexión, con espera exponencial.</summary>
    public static async Task<T> RetryAsync<T>(Func<CancellationToken, Task<T>> action, StartupRetryOptions options, ILogger logger, CancellationToken cancellationToken)
    {
        var maxAttempts = Math.Max(1, options.MaxAttempts);
        var delay = options.InitialDelay;

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await action(cancellationToken);
            }
            catch (Exception exception) when (attempt < maxAttempts && IsTransient(exception) && !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("La base de datos aún no responde (intento {Attempt}/{MaxAttempts}): {Reason}. Reintentando en {Delay:0.#} s.",
                    attempt, maxAttempts, exception.GetBaseException().Message, delay.TotalSeconds);

                await Task.Delay(delay, cancellationToken);
                delay = TimeSpan.FromTicks(Math.Min(delay.Ticks * 2, StartupRetryOptions.MaxDelay.Ticks));
            }
        }
    }

    public static bool IsTransient(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbException or TimeoutException or SocketException)
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>Valores por defecto en Documentation/Despliegue.md. La contraseña por defecto es pública: hay que cambiarla.</summary>
public sealed record BootstrapUserOptions(string Username, string? Email, string Password, bool PasswordIsDefault)
{
    public const string DefaultUsername = "it@digipac.com";
    public const string DefaultPassword = "Digipac#Inicio2026";

    public static BootstrapUserOptions FromConfiguration(IConfiguration configuration)
    {
        var username = configuration["Auth:BootstrapUser:Username"];
        var password = configuration["Auth:BootstrapUser:Password"];
        var email = configuration["Auth:BootstrapUser:Email"];

        username = string.IsNullOrWhiteSpace(username) ? DefaultUsername : username.Trim();
        var isDefault = string.IsNullOrWhiteSpace(password);

        if (string.IsNullOrWhiteSpace(email))
        {
            email = username.Contains('@') ? username : null;
        }

        return new BootstrapUserOptions(username, email?.Trim(), isDefault ? DefaultPassword : password!, isDefault);
    }
}

/// <summary>Los roles no viven en la base: son constantes de AppRoles.</summary>
public static class DataSeeder
{
    public static async Task<bool> SeedAsync(
        AppDbContext db,
        IPasswordHasher<AuthUser> passwordHasher,
        BootstrapUserOptions bootstrap,
        ILogger logger,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        // Nunca modifica un usuario existente. Un Administrador no evita la siembra: es de solo lectura y no puede dar de alta usuarios.
        if (await BootstrapNotNeededAsync(db, bootstrap, cancellationToken))
        {
            return false;
        }

        var user = new AuthUser
        {
            Id = Guid.NewGuid().ToString("N"),
            Username = bootstrap.Username,
            Email = bootstrap.Email,
            Role = AppRoles.IT,
            IsActive = true,
            CreatedAt = nowUtc,
        };
        user.PasswordHash = passwordHasher.HashPassword(user, bootstrap.Password);
        db.AuthUsers.Add(user);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Otra réplica lo creó al mismo tiempo (índice único de Username/Email).
            db.Entry(user).State = EntityState.Detached;
            if (!await BootstrapNotNeededAsync(db, bootstrap, cancellationToken))
            {
                throw;
            }

            logger.LogInformation("El usuario IT inicial '{Username}' ya lo creó otra instancia.", bootstrap.Username);
            return false;
        }

        if (bootstrap.PasswordIsDefault)
        {
            logger.LogWarning(
                "Se creó el usuario IT inicial '{Username}' con la contraseña POR DEFECTO documentada. " +
                "Cámbiala de inmediato o define Auth__BootstrapUser__Password antes del primer arranque.", bootstrap.Username);
        }
        else
        {
            logger.LogInformation("Se creó el usuario IT inicial '{Username}'.", bootstrap.Username);
        }

        return true;
    }

    private static async Task<bool> BootstrapNotNeededAsync(AppDbContext db, BootstrapUserOptions bootstrap, CancellationToken cancellationToken) =>
        await db.AuthUsers.AnyAsync(item =>
                item.Username == bootstrap.Username
                || (bootstrap.Email != null && item.Email == bootstrap.Email)
                || (item.IsActive && item.Role == AppRoles.IT),
            cancellationToken);
}
