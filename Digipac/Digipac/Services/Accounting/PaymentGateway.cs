using System.Collections.Concurrent;
using System.Security.Cryptography;
using Digipac.Models;

namespace Digipac.Services.Accounting;

/// <summary>Terminal: el cajero captura la autorización del voucher. Gateway: cobro en línea con token de tarjeta.</summary>
public static class CardEntryModes
{
    public const string Terminal = "Terminal";
    public const string Gateway = "Gateway";
}

public sealed record CardChargeRequest(decimal Amount, string Token, string Description, PaymentInstrument Instrument);

public sealed record CardAuthorization(bool Approved, string? AuthorizationCode, string? TransactionId, string? DeclineReason, string Provider);

/// <summary>
/// Pasarela de pago desacoplada (Stripe, MercadoPago, Openpay…). Se autoriza antes de guardar la venta y se captura
/// cuando la transacción de base de datos ya se confirmó; si algo falla en medio, se libera la autorización.
/// </summary>
public interface IPaymentGatewayService
{
    string ProviderName { get; }

    bool IsSandbox { get; }

    Task<CardAuthorization> AuthorizeAsync(CardChargeRequest request, CancellationToken cancellationToken);

    Task CaptureAsync(string transactionId, CancellationToken cancellationToken);

    Task VoidAsync(string transactionId, CancellationToken cancellationToken);
}

/// <summary>
/// Simulador con los tokens de prueba de Stripe: tok_visa, tok_mastercard y tok_debit se aprueban;
/// tok_chargeDeclined y tok_insufficient_funds se rechazan.
/// </summary>
public sealed class SandboxPaymentGatewayService : IPaymentGatewayService
{
    public const string Provider = "Pasarela Sandbox";

    private readonly ConcurrentDictionary<string, string> _transactions = new();

    public string ProviderName => Provider;

    public bool IsSandbox => true;

    public Task<CardAuthorization> AuthorizeAsync(CardChargeRequest request, CancellationToken cancellationToken)
    {
        var token = request.Token.Trim();
        var decline = token switch
        {
            "tok_chargeDeclined" or "tok_declined" => "Tarjeta rechazada por el banco emisor.",
            "tok_insufficient_funds" => "Fondos insuficientes.",
            "tok_expired_card" => "Tarjeta vencida.",
            _ when !token.StartsWith("tok_", StringComparison.Ordinal) => "Token de tarjeta inválido.",
            _ when request.Amount <= 0 => "Importe inválido.",
            _ => null,
        };

        if (decline is not null)
        {
            return Task.FromResult(new CardAuthorization(false, null, null, decline, Provider));
        }

        var transactionId = $"sbx_{Guid.NewGuid():N}";
        var code = RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString();
        _transactions[transactionId] = "authorized";
        return Task.FromResult(new CardAuthorization(true, code, transactionId, null, Provider));
    }

    public Task CaptureAsync(string transactionId, CancellationToken cancellationToken)
    {
        _transactions[transactionId] = "captured";
        return Task.CompletedTask;
    }

    public Task VoidAsync(string transactionId, CancellationToken cancellationToken)
    {
        _transactions[transactionId] = "voided";
        return Task.CompletedTask;
    }

    public string? StatusOf(string transactionId) => _transactions.TryGetValue(transactionId, out var status) ? status : null;
}
