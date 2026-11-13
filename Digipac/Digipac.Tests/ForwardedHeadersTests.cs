using System.Net;
using Digipac.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests;

public sealed class ForwardedHeadersTests
{
    private const string DockerNetwork = "172.30.10.0/24";
    private static readonly IPAddress NginxIp = IPAddress.Parse("172.30.10.5");

    private static ForwardedHeadersOptions BuildOptions(params string[] networks)
    {
        var values = networks
            .Select((network, index) => new KeyValuePair<string, string?>($"{ForwardedHeadersSetup.KnownNetworksKey}:{index}", network));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var options = new ForwardedHeadersOptions();
        ForwardedHeadersSetup.Configure(options, configuration);
        return options;
    }

    private static async Task<HttpContext> SendAsync(ForwardedHeadersOptions options, IPAddress remoteIp, string forwardedFor)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = remoteIp;
        context.Request.Headers["X-Forwarded-For"] = forwardedFor;
        context.Request.Headers["X-Forwarded-Proto"] = "https";

        var middleware = new ForwardedHeadersMiddleware(
            _ => Task.CompletedTask, NullLoggerFactory.Instance, Microsoft.Extensions.Options.Options.Create(options));
        await middleware.Invoke(context);
        return context;
    }

    [Fact]
    public async Task Trusted_proxy_exposes_real_client_ip()
    {
        var context = await SendAsync(BuildOptions(DockerNetwork), NginxIp, "203.0.113.7");

        Assert.Equal(IPAddress.Parse("203.0.113.7"), context.Connection.RemoteIpAddress);
        Assert.Equal("https", context.Request.Scheme);
    }

    [Fact]
    public async Task Different_clients_behind_the_same_proxy_get_different_ips()
    {
        var options = BuildOptions(DockerNetwork);

        var first = await SendAsync(options, NginxIp, "203.0.113.7");
        var second = await SendAsync(options, NginxIp, "198.51.100.20");

        Assert.NotEqual(first.Connection.RemoteIpAddress, second.Connection.RemoteIpAddress);
    }

    [Fact]
    public async Task Untrusted_sender_cannot_spoof_its_ip()
    {
        var outsider = IPAddress.Parse("10.9.9.9");

        var context = await SendAsync(BuildOptions(DockerNetwork), outsider, "203.0.113.7");

        Assert.Equal(outsider, context.Connection.RemoteIpAddress);
    }

    [Fact]
    public async Task Client_supplied_entries_before_the_proxy_entry_are_ignored()
    {
        var context = await SendAsync(BuildOptions(DockerNetwork), NginxIp, "1.2.3.4, 203.0.113.7");

        Assert.Equal(IPAddress.Parse("203.0.113.7"), context.Connection.RemoteIpAddress);
    }

    [Fact]
    public async Task Without_configured_networks_only_loopback_is_trusted()
    {
        var options = BuildOptions();

        var fromDocker = await SendAsync(options, NginxIp, "203.0.113.7");
        var fromLoopback = await SendAsync(options, IPAddress.Loopback, "203.0.113.7");

        Assert.Equal(NginxIp, fromDocker.Connection.RemoteIpAddress);
        Assert.Equal(IPAddress.Parse("203.0.113.7"), fromLoopback.Connection.RemoteIpAddress);
    }

    [Fact]
    public void Invalid_network_fails_fast()
    {
        var error = Assert.Throws<InvalidOperationException>(() => BuildOptions("not-a-cidr"));

        Assert.Contains("not-a-cidr", error.Message);
    }
}
