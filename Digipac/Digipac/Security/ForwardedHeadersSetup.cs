using Microsoft.AspNetCore.HttpOverrides;
using IPNetwork = System.Net.IPNetwork;

namespace Digipac.Security;

/// <summary>
/// Detrás de Nginx todas las peticiones llegan con la IP del proxy. Este ajuste hace que
/// <c>Connection.RemoteIpAddress</c> sea la IP real del cliente (límites de intentos, auditoría),
/// aceptando X-Forwarded-For solo cuando viene de un proxy de confianza.
/// </summary>
public static class ForwardedHeadersSetup
{
    public const string KnownNetworksKey = "ForwardedHeaders:KnownNetworks";

    /// <summary>
    /// Confía en loopback (por defecto) y en las redes de <c>ForwardedHeaders:KnownNetworks</c> (CIDR, p. ej. la red de Docker).
    /// ForwardLimit = 1: solo se toma la última IP agregada por el proxy, así un cliente no puede
    /// falsificar su IP mandando su propio X-Forwarded-For.
    /// </summary>
    public static void Configure(ForwardedHeadersOptions options, IConfiguration configuration)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;

        var networks = configuration.GetSection(KnownNetworksKey).Get<string[]>() ?? [];

        foreach (var value in networks.Select(network => network.Trim()).Where(network => network.Length > 0))
        {
            if (!IPNetwork.TryParse(value, out var network))
            {
                throw new InvalidOperationException(
                    $"{KnownNetworksKey} contiene una red inválida: '{value}'. Usa notación CIDR, por ejemplo 172.30.10.0/24.");
            }

            options.KnownIPNetworks.Add(network);
        }
    }
}
