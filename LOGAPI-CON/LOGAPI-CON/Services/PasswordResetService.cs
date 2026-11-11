using System.Buffers.Text;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>Entrega del enlace de restablecimiento por correo (SMTP).</summary>
public interface IPasswordResetSender
{
    /// <summary>True si hay SMTP configurado y la cuenta tiene correo registrado.</summary>
    bool CanDeliver(AuthUser user);

    Task SendAsync(AuthUser user, string link, DateTime expiresAtUtc, CancellationToken cancellationToken);
}

/// <summary>
/// SMTP configurado en <c>Email:Smtp</c> (Host, Port, EnableSsl, User, Password, From).
/// Sin Host configurado no entrega nada y la solicitud se canaliza a la mesa de ayuda de IT.
/// </summary>
public sealed class SmtpPasswordResetSender(IConfiguration configuration, IBusinessClock clock) : IPasswordResetSender
{
    private IConfigurationSection Smtp => configuration.GetSection("Email:Smtp");

    public bool CanDeliver(AuthUser user) =>
        !string.IsNullOrWhiteSpace(Smtp["Host"]) && !string.IsNullOrWhiteSpace(user.Email);

    public async Task SendAsync(AuthUser user, string link, DateTime expiresAtUtc, CancellationToken cancellationToken)
    {
        var smtp = Smtp;
        var from = smtp["From"] ?? smtp["User"] ?? throw new InvalidOperationException("Falta Email:Smtp:From.");
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(expiresAtUtc, DateTimeKind.Utc), clock.TimeZone);

        using var message = new MailMessage(from, user.Email!)
        {
            Subject = "Construpac · Restablecer tu contraseña",
            IsBodyHtml = false,
            BodyEncoding = Encoding.UTF8,
            SubjectEncoding = Encoding.UTF8,
            Body =
                $"Hola {user.Username}:\n\n" +
                "Recibimos una solicitud para restablecer la contraseña de tu cuenta del Sistema de Logística.\n" +
                $"Abre este enlace para elegir una nueva (vence a las {local:HH:mm} del {local:dd/MM/yyyy}, hora de Mérida):\n\n" +
                $"{link}\n\n" +
                "Si no fuiste tú, ignora este mensaje: tu contraseña actual sigue funcionando.\n",
        };

        using var client = new SmtpClient(smtp["Host"], int.TryParse(smtp["Port"], out var port) ? port : 587)
        {
            EnableSsl = !bool.TryParse(smtp["EnableSsl"], out var ssl) || ssl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
        };

        if (!string.IsNullOrWhiteSpace(smtp["User"]))
        {
            client.Credentials = new NetworkCredential(smtp["User"], smtp["Password"]);
        }

        await client.SendMailAsync(message, cancellationToken);
    }
}

/// <summary>
/// Recuperación de contraseña con token de un solo uso:
/// 32 bytes aleatorios (CSPRNG) en Base64Url; en la base solo queda su SHA-256; caduca en
/// <c>Auth:PasswordReset:TokenMinutes</c> (30 por defecto) y emitir uno nuevo invalida los anteriores.
/// </summary>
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

    /// <summary>Paso 1 (anónimo). Nunca revela si la cuenta existe: el controlador siempre responde lo mismo.</summary>
    public async Task RequestAsync(string identifier, string? ip, CancellationToken cancellationToken)
    {
        var key = identifier.Trim();
        var email = key.ToLowerInvariant();
        var user = await db.AuthUsers.FirstOrDefaultAsync(
            item => item.Username == key || (item.Email != null && item.Email == email), cancellationToken);

        if (user is null || !user.IsActive)
        {
            logger.LogInformation("Solicitud de restablecimiento ignorada: cuenta inexistente o inactiva ({Identifier}).", key);
            return;
        }

        if (!sender.CanDeliver(user))
        {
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

    /// <summary>IT/Dirección genera un enlace para entregarlo en persona (tras verificar la identidad).</summary>
    public async Task<PasswordResetLinkResponse> IssueLinkAsync(AuthUser user, string issuerUserId, CancellationToken cancellationToken)
    {
        if (!user.IsActive)
            throw new ConflictException("La cuenta está desactivada: actívala antes de restablecer su contraseña.", "auth.reset_inactive_user");

        var (link, expiresAtUtc) = await IssueAsync(user, issuerUserId, null, cancellationToken);
        logger.LogInformation("{IssuerId} generó un enlace de restablecimiento para {Username}.", issuerUserId, user.Username);
        return new PasswordResetLinkResponse(user.Username, link, expiresAtUtc);
    }

    /// <summary>Paso 2 (anónimo): la pantalla confirma que el enlace sigue vigente antes de pedir la contraseña.</summary>
    public async Task<PasswordResetTokenInfo> ValidateAsync(string token, CancellationToken cancellationToken)
    {
        var (entry, user) = await FindValidAsync(token, cancellationToken);
        return new PasswordResetTokenInfo(user.Username, entry.ExpiresAtUtc);
    }

    /// <summary>Paso 3 (anónimo): fija la nueva contraseña y consume el token (y cualquier otro pendiente de la cuenta).</summary>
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

        // Fragmento (#): el token no viaja al servidor web al abrir la página ni queda en sus bitácoras.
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

    /// <summary>Sin correo: abre (o reaviva) un ticket de Accesos para que IT verifique la identidad y entregue un enlace.</summary>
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
