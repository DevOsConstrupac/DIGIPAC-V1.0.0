using System.Buffers.Text;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public interface IPasswordResetSender
{
    bool CanDeliver(AuthUser user);

    Task SendAsync(AuthUser user, string link, DateTime expiresAtUtc, CancellationToken cancellationToken);
}

/// <summary>
/// Envío del enlace por SMTP (<see cref="SmtpSettings"/>: Email:Smtp:Host, Port, User, Password, From, EnableSsl). Sin
/// Host, si hay carpeta de recogida (Email:Smtp:PickupDirectory, o App_Data/mail-outbox en Development) el correo se
/// guarda como .eml para revisarlo en local; sin ninguno de los dos la solicitud se canaliza a IT. Nunca falla en silencio:
/// una configuración incompleta se informa al arrancar y en /api/diagnostics/email.
/// </summary>
public sealed class SmtpPasswordResetSender(IConfiguration configuration, IBusinessClock clock, IHostEnvironment environment, ILogger<SmtpPasswordResetSender> logger)
    : IPasswordResetSender
{
    public const string DefaultFrom = "no-reply@digipac.local";

    public SmtpSettings Settings => SmtpSettings.Load(configuration);

    /// <summary>Carpeta de recogida efectiva (null = no se usa). Solo cuando no hay servidor SMTP.</summary>
    public string? PickupDirectory
    {
        get
        {
            var settings = Settings;
            if (settings.HasHost) return null;
            if (settings.PickupDirectory is { } configured) return Path.GetFullPath(configured, environment.ContentRootPath);
            return environment.IsDevelopment() ? Path.Combine(environment.ContentRootPath, "App_Data", "mail-outbox") : null;
        }
    }

    /// <summary>Descripción del modo de entrega para la bitácora de arranque.</summary>
    public string DeliveryMode
    {
        get
        {
            var settings = Settings;
            if (settings.HasHost)
            {
                var auth = settings.HasCredentials ? $"usuario {SmtpSettings.Mask(settings.User)}" : "sin autenticación";
                return $"SMTP {settings.Host}:{settings.Port} (STARTTLS/SSL {(settings.EnableSsl ? "sí" : "no")}, {auth})" +
                       (settings.Problems.Count > 0 ? $" — CONFIGURACIÓN INCOMPLETA: {string.Join(" ", settings.Problems)}" : string.Empty);
            }

            return PickupDirectory is { } folder
                ? $"carpeta de recogida {folder} (correos .eml, SIN envío real: configura Email:Smtp:Host)"
                : "sin correo: las solicitudes se canalizan como ticket a IT";
        }
    }

    public bool CanDeliver(AuthUser user) =>
        !string.IsNullOrWhiteSpace(user.Email) && (Settings.CanSendReal || (!Settings.HasHost && PickupDirectory is not null));

    public async Task SendAsync(AuthUser user, string link, DateTime expiresAtUtc, CancellationToken cancellationToken)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(expiresAtUtc, DateTimeKind.Utc), clock.TimeZone);
        var body =
            $"Hola {user.Username}:\n\n" +
            "Recibimos una solicitud para restablecer la contraseña de tu cuenta de Digipac.\n" +
            $"Abre este enlace para elegir una nueva (vence a las {local:HH:mm} del {local:dd/MM/yyyy}, hora de Mérida):\n\n" +
            $"{link}\n\n" +
            "Si no fuiste tú, ignora este mensaje: tu contraseña actual sigue funcionando.\n";

        var target = await DeliverAsync(user.Email!, "Digipac · Restablecer tu contraseña", body, cancellationToken);
        // Sin el token en la bitácora: el enlace solo viaja en el correo (o dentro del .eml).
        if (target is { } folder)
        {
            logger.LogWarning("SMTP no configurado: el correo de restablecimiento para {Username} se guardó en {Folder} (no se envió).", user.Username, folder);
        }
    }

    /// <summary>Correo de prueba (diagnóstico de IT). Devuelve el resultado sin lanzar: el detalle del error es para IT.</summary>
    public async Task<MailTestResult> SendTestAsync(string to, CancellationToken cancellationToken)
    {
        var settings = Settings;
        try
        {
            var body =
                "Este es un correo de prueba de Digipac.\n\n" +
                $"Servidor: {settings.Host ?? "(carpeta de recogida)"}:{settings.Port} · STARTTLS/SSL {(settings.EnableSsl ? "sí" : "no")}\n" +
                $"Enviado: {TimeZoneInfo.ConvertTimeFromUtc(clock.UtcNow, clock.TimeZone):dd/MM/yyyy HH:mm} (hora de Mérida)\n\n" +
                "Si lo recibiste, el restablecimiento de contraseña ya puede enviar correos reales.\n";
            var folder = await DeliverAsync(to, "Digipac · Correo de prueba", body, cancellationToken);
            logger.LogInformation("Correo de prueba enviado a {To} ({Mode}).", SmtpSettings.Mask(to), folder is null ? "SMTP" : "carpeta de recogida");
            return folder is null
                ? new MailTestResult(true, "smtp", $"Correo enviado por {settings.Host}:{settings.Port}. Revisa la bandeja (y la carpeta de spam) de {to}.", null)
                : new MailTestResult(true, "pickup", $"SMTP no configurado: el correo se guardó como .eml en {folder}. No llegará a ninguna bandeja.", null);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            var detail = Explain(exception, settings);
            logger.LogWarning(exception, "Falló el correo de prueba a {To}: {Detail}", SmtpSettings.Mask(to), detail);
            return new MailTestResult(false, settings.HasHost ? "smtp" : "none", "No se pudo enviar el correo de prueba.", detail);
        }
    }

    /// <summary>Envía por SMTP; sin servidor, guarda el .eml y devuelve la carpeta. Lanza si la configuración está incompleta.</summary>
    private async Task<string?> DeliverAsync(string to, string subject, string body, CancellationToken cancellationToken)
    {
        var settings = Settings;
        if (settings.HasHost && settings.Problems.Count > 0)
        {
            throw new InvalidOperationException("Configuración SMTP incompleta: " + string.Join(" ", settings.Problems));
        }

        using var message = new MailMessage(settings.EffectiveFrom ?? DefaultFrom, to)
        {
            Subject = subject,
            IsBodyHtml = false,
            BodyEncoding = Encoding.UTF8,
            SubjectEncoding = Encoding.UTF8,
            Body = body,
        };

        if (!settings.HasHost)
        {
            var folder = PickupDirectory ?? throw new InvalidOperationException("No hay SMTP ni carpeta de recogida configurados.");
            Directory.CreateDirectory(folder);
            using var pickup = new SmtpClient { DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory, PickupDirectoryLocation = folder };
            await pickup.SendMailAsync(message, cancellationToken);
            return folder;
        }

        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            // En el puerto 587 EnableSsl activa STARTTLS (Gmail, Outlook, SendGrid, Amazon SES).
            EnableSsl = settings.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            Timeout = 20_000,
        };

        if (settings.HasCredentials)
        {
            client.Credentials = new NetworkCredential(settings.User, settings.Password);
        }

        await client.SendMailAsync(message, cancellationToken);
        return null;
    }

    /// <summary>Traducción de las fallas SMTP más comunes a una acción concreta (sin datos sensibles).</summary>
    public static string Explain(Exception exception, SmtpSettings settings)
    {
        var text = string.Join(" | ", Chain(exception).Select(item => item.Message));
        if (exception is InvalidOperationException && text.StartsWith("Configuración SMTP incompleta", StringComparison.Ordinal)) return text;
        if (text.Contains("5.7.0", StringComparison.Ordinal) || text.Contains("5.7.8", StringComparison.Ordinal) ||
            text.Contains("Authentication", StringComparison.OrdinalIgnoreCase) || text.Contains("Username and Password not accepted", StringComparison.OrdinalIgnoreCase))
        {
            return settings.IsGmail
                ? "Gmail rechazó el usuario o la contraseña: usa una contraseña de aplicación (Cuenta de Google → Seguridad → Verificación en dos pasos → Contraseñas de aplicación), no la contraseña normal."
                : "El servidor rechazó el usuario o la contraseña SMTP. Revisa Email:Smtp:User y Email:Smtp:Password.";
        }

        if (text.Contains("5.7.1", StringComparison.Ordinal) || text.Contains("not allowed", StringComparison.OrdinalIgnoreCase))
            return "El servidor no permite enviar con ese remitente: usa en Email:Smtp:From la misma cuenta autenticada o un alias verificado.";
        if (text.Contains("timed out", StringComparison.OrdinalIgnoreCase) || exception is TaskCanceledException or TimeoutException)
            return $"Tiempo de espera agotado con {settings.Host}:{settings.Port}. Revisa que el firewall permita la salida al puerto {settings.Port} y que el puerto sea 587 (STARTTLS).";
        if (text.Contains("No such host", StringComparison.OrdinalIgnoreCase) || text.Contains("Name or service not known", StringComparison.OrdinalIgnoreCase))
            return $"No se encontró el servidor «{settings.Host}». Revisa Email:Smtp:Host (Gmail: smtp.gmail.com).";
        if (text.Contains("STARTTLS", StringComparison.OrdinalIgnoreCase) || text.Contains("secure connection", StringComparison.OrdinalIgnoreCase))
            return "El servidor exige conexión segura: pon Email:Smtp:EnableSsl=true y el puerto 587.";
        if (text.Contains("refused", StringComparison.OrdinalIgnoreCase))
            return $"El servidor {settings.Host}:{settings.Port} rechazó la conexión. Revisa el puerto (587) y el firewall de salida.";
        return text.Length <= 400 ? text : text[..400];
    }

    private static IEnumerable<Exception> Chain(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException) yield return current;
    }
}

/// <summary>Resultado del correo de prueba: Mode = smtp | pickup | none.</summary>
public sealed record MailTestResult(bool Sent, string Mode, string Message, string? Detail);

/// <summary>Token de un solo uso: 32 bytes aleatorios (CSPRNG) en Base64Url; en la base solo queda su SHA-256.</summary>
public sealed class PasswordResetService(
    AppDbContext db,
    IPasswordHasher<AuthUser> passwordHasher,
    IPasswordResetSender sender,
    IBusinessClock clock,
    IConfiguration configuration,
    ILogger<PasswordResetService> logger)
{
    public const string SelfIssued = "self";
    public const string AcceptedMessage =
        "Si la cuenta existe y está activa, te enviamos un correo con el enlace para restablecer tu contraseña. " +
        "Si no tiene correo registrado, el equipo de IT recibió tu solicitud y te contactará para verificar tu identidad.";
    public const string TicketTitlePrefix = "Restablecer contraseña: ";
    public const int MinPasswordLength = 12;

    /// <summary>Una solicitud propia cada 2 minutos por cuenta (evita inundar el correo).</summary>
    private static readonly TimeSpan SelfRequestCooldown = TimeSpan.FromMinutes(2);

    public TimeSpan Lifetime => TimeSpan.FromMinutes(
        Math.Clamp(configuration.GetValue("Auth:PasswordReset:TokenMinutes", 30), 5, 24 * 60));

    private string ResetUrl =>
        (configuration["Auth:PasswordReset:ResetUrl"] ?? "http://localhost:4200/reset-password").TrimEnd('/');

    /// <summary>Nunca revela si la cuenta existe.</summary>
    public async Task RequestAsync(string identifier, string? ip, CancellationToken cancellationToken)
    {
        var key = identifier.Trim();
        var email = key.ToLowerInvariant();
        var user = await db.AuthUsers.FirstOrDefaultAsync(
            item => item.Username == key || (item.Email != null && item.Email.ToLower() == email), cancellationToken);

        if (user is null || !user.IsActive)
        {
            logger.LogInformation("Solicitud de restablecimiento ignorada: cuenta inexistente o inactiva ({Identifier}).", key);
            return;
        }

        if (!sender.CanDeliver(user))
        {
            logger.LogWarning(string.IsNullOrWhiteSpace(user.Email)
                ? "Restablecimiento de {Username}: la cuenta no tiene correo; se abre ticket a IT."
                : "Restablecimiento de {Username}: SMTP sin configurar o incompleto (revisa IT → Diagnóstico → Correo); se abre ticket a IT.", user.Username);
            await OpenItTicketAsync(user, ip, cancellationToken);
            return;
        }

        var cooldownStart = clock.UtcNow - SelfRequestCooldown;
        if (await db.PasswordResetTokens.AnyAsync(
                item => item.UserId == user.Id && item.IssuedBy == SelfIssued && item.CreatedAtUtc > cooldownStart,
                cancellationToken))
        {
            logger.LogInformation("Solicitud repetida para {Username}: se respeta el enlace vigente.", user.Username);
            return;
        }

        var (link, expiresAtUtc) = await IssueAsync(user, SelfIssued, ip, cancellationToken);

        try
        {
            await sender.SendAsync(user, link, expiresAtUtc, cancellationToken);
            logger.LogInformation("Enlace de restablecimiento enviado por correo a {Username}.", user.Username);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Sin correo el token no le llega a nadie: se canaliza a IT para que la solicitud no quede sin respuesta.
            logger.LogWarning(exception, "No se pudo enviar el correo de restablecimiento a {Username}.", user.Username);
            await OpenItTicketAsync(user, ip, cancellationToken);
        }
    }

    public async Task<PasswordResetLinkResponse> IssueLinkAsync(AuthUser user, string issuerUserId, CancellationToken cancellationToken)
    {
        if (!user.IsActive)
            throw new ConflictException("La cuenta está desactivada: actívala antes de restablecer su contraseña.", "auth.reset_inactive_user");

        var (link, expiresAtUtc) = await IssueAsync(user, issuerUserId, null, cancellationToken);
        logger.LogInformation("{IssuerId} generó un enlace de restablecimiento para {Username}.", issuerUserId, user.Username);
        return new PasswordResetLinkResponse(user.Username, link, expiresAtUtc);
    }

    public async Task<PasswordResetTokenInfo> ValidateAsync(string token, CancellationToken cancellationToken)
    {
        var (entry, user) = await FindValidAsync(token, cancellationToken);
        return new PasswordResetTokenInfo(user.Username, entry.ExpiresAtUtc);
    }

    public async Task ResetAsync(string token, string newPassword, CancellationToken cancellationToken)
    {
        var (entry, user) = await FindValidAsync(token, cancellationToken);

        if (newPassword.Length is < MinPasswordLength or > 128)
            throw new BadRequestException($"La contraseña debe tener entre {MinPasswordLength} y 128 caracteres.", "auth.reset_weak_password");

        if (!newPassword.Any(char.IsLetter) || !newPassword.Any(char.IsDigit))
            throw new BadRequestException("La contraseña debe combinar letras y números.", "auth.reset_weak_password");

        if (newPassword.Contains(user.Username, StringComparison.OrdinalIgnoreCase))
            throw new BadRequestException("La contraseña no puede contener tu nombre de usuario.", "auth.reset_weak_password");

        if (passwordHasher.VerifyHashedPassword(user, user.PasswordHash, newPassword) != PasswordVerificationResult.Failed)
            throw new BadRequestException("La nueva contraseña debe ser distinta de la actual.", "auth.reset_same_password");

        var now = clock.UtcNow;
        user.PasswordHash = passwordHasher.HashPassword(user, newPassword);

        var pending = await db.PasswordResetTokens
            .Where(item => item.UserId == user.Id && item.UsedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var item in pending)
        {
            item.UsedAtUtc = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Contraseña restablecida para {Username} (token {TokenId}).", user.Username, entry.Id);
    }

    public static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private async Task<(string Link, DateTime ExpiresAtUtc)> IssueAsync(
        AuthUser user, string issuedBy, string? ip, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        // Un solo enlace vigente por cuenta: los anteriores dejan de servir.
        var previous = await db.PasswordResetTokens
            .Where(item => item.UserId == user.Id && item.UsedAtUtc == null && item.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken);
        foreach (var item in previous)
        {
            item.ExpiresAtUtc = now;
        }

        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var entry = new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = HashToken(token),
            CreatedAtUtc = now,
            ExpiresAtUtc = now + Lifetime,
            IssuedBy = issuedBy.Length <= 50 ? issuedBy : issuedBy[..50],
            RequestedFromIp = ip is { Length: > 64 } ? ip[..64] : ip,
        };

        db.PasswordResetTokens.Add(entry);
        await db.SaveChangesAsync(cancellationToken);

        // Fragmento (#): el token no viaja al servidor web ni queda en sus bitácoras.
        return ($"{ResetUrl}#token={token}", entry.ExpiresAtUtc);
    }

    private async Task<(PasswordResetToken Entry, AuthUser User)> FindValidAsync(string token, CancellationToken cancellationToken)
    {
        var hash = HashToken(token.Trim());
        var now = clock.UtcNow;

        var entry = await db.PasswordResetTokens.FirstOrDefaultAsync(item => item.TokenHash == hash, cancellationToken);
        var user = entry is null ? null : await db.AuthUsers.FirstOrDefaultAsync(item => item.Id == entry.UserId, cancellationToken);

        if (entry is null || user is null || entry.UsedAtUtc is not null || entry.ExpiresAtUtc <= now || !user.IsActive)
        {
            throw new BadRequestException(
                "El enlace no es válido, ya se usó o venció. Solicita uno nuevo desde «¿Olvidaste tu contraseña?».",
                "auth.reset_invalid_token");
        }

        return (entry, user);
    }

    private async Task OpenItTicketAsync(AuthUser user, string? ip, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var title = TicketTitlePrefix + user.Username;

        var open = await db.Tickets.FirstOrDefaultAsync(
            ticket => ticket.Title == title &&
                      ticket.Category == TicketCategories.Access &&
                      ticket.Status != TicketStatus.Closed && ticket.Status != TicketStatus.Resolved,
            cancellationToken);

        if (open is not null)
        {
            open.OccurrenceCount++;
            open.LastOccurredAtUtc = now;
            open.UpdatedAtUtc = now;
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(now, DateTimeKind.Utc), clock.TimeZone);
        var origin = ip is null ? string.Empty : $" desde {ip}";
        var ticket = new Ticket
        {
            TicketCode = $"TMP-{Guid.NewGuid():N}"[..20],
            Title = title.Length <= 150 ? title : title[..150],
            Description =
                $"El usuario «{user.Username}» ({user.Role}) solicitó restablecer su contraseña desde la pantalla de inicio de sesión " +
                $"el {local:dd/MM/yyyy HH:mm} (hora de Mérida){origin}.\n\n" +
                "La cuenta no tiene correo registrado (o el correo no se pudo enviar). Verifica su identidad y genera un enlace en " +
                "Usuarios y roles → «Enlace de contraseña»; entrégalo en persona. El enlace vence en " +
                $"{(int)Lifetime.TotalMinutes} minutos y solo sirve una vez.",
            Priority = TicketPriority.Medium,
            Status = TicketStatus.New,
            Category = TicketCategories.Access,
            ReportedByUserId = user.Id,
            Source = TicketSource.Manual,
            OccurrenceCount = 1,
            LastOccurredAtUtc = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(cancellationToken);
        ticket.TicketCode = TicketService.FormatCode(ticket.Id);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation("Ticket {TicketCode} abierto para restablecer la contraseña de {Username}.", ticket.TicketCode, user.Username);
    }
}
