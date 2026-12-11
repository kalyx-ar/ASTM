using System.Net;
using System.Net.Sockets;
using Astm.Service;
using Astm.Transport;
using Astm.Transport.PortGate;
using PortGate.Client;

namespace Astm.Tests.PortGate;

/// <summary>ASTM #37: post-quantum policy of the PortGate client (EDC #712). The neighbouring inputs: Hybrid, Classic, Require, Off and Plain.</summary>
public class PortGatePostQuantumTests
{
    private static readonly PortGateOptions Options = new("edc-test", "architect-port");

    private static async Task<PortGateLinkProtection> ProtectionAsync(string? executable, string? policy)
    {
        using var pki = PortGateTlsTests.TestPki.Create();
        using var instrument = new TcpListener(IPAddress.Loopback, 0);
        instrument.Start();
        await using var agent = await PortGateTlsTests.StartTlsAsync(((IPEndPoint)instrument.LocalEndpoint).Port, pki, executable: executable);
        await using var channel = await ServicePostQuantum.ConnectAsync(pki.Endpoint(agent.Port, pki.Controller), Options, policy, CancellationToken.None);
        return channel.Protection;
    }

    [PortGateFact]
    public async Task Agent_with_the_layer_gives_hybrid_by_default_and_with_require() =>
        Assert.Equal([PortGateLinkProtection.Hybrid, PortGateLinkProtection.Hybrid, PortGateLinkProtection.Hybrid],
            [await ProtectionAsync(null, null), await ProtectionAsync(null, "prefer"), await ProtectionAsync(null, "require")]);

    [PortGateFact]
    public async Task Off_stays_on_tls_alone() => Assert.Equal(PortGateLinkProtection.Classic, await ProtectionAsync(null, "off"));

    [LegacyPortGateFact]
    public async Task Agent_without_the_layer_is_classic_with_prefer_and_off_and_fails_with_require()
    {
        var legacy = PortGateProcess.LegacyExecutable();
        Assert.Equal(PortGateLinkProtection.Classic, await ProtectionAsync(legacy, "prefer"));
        Assert.Equal(PortGateLinkProtection.Classic, await ProtectionAsync(legacy, null));
        Assert.Equal(PortGateLinkProtection.Classic, await ProtectionAsync(legacy, "off"));
        var refused = await Assert.ThrowsAsync<ServiceException>(() => ProtectionAsync(legacy, "require"));
        Assert.Equal("transport.portgate.pq-required", refused.Code);
    }

    [PortGateFact]
    public async Task Connection_without_tls_is_plain_and_require_is_refused()
    {
        using var instrument = new TcpListener(IPAddress.Loopback, 0);
        instrument.Start();
        await using var agent = await PortGateProcess.StartAsync(((IPEndPoint)instrument.LocalEndpoint).Port);
        foreach (var policy in new[] { "prefer", "off" })
        {
            await using var channel = await ServicePostQuantum.ConnectAsync(new("127.0.0.1", agent.Port), Options, policy, CancellationToken.None);
            Assert.Equal(PortGateLinkProtection.Plain, channel.Protection);
        }
        var refused = await Assert.ThrowsAsync<ServiceException>(() => ServicePostQuantum.ConnectAsync(new("127.0.0.1", agent.Port), Options, "require", CancellationToken.None));
        Assert.Equal("transport.portgate.pq-required", refused.Code);
    }

    [PortGateFact]
    public async Task Transport_provider_reports_the_protection_of_the_connection_it_opened()
    {
        using var pki = PortGateTlsTests.TestPki.Create();
        using var instrument = new TcpListener(IPAddress.Loopback, 0);
        instrument.Start();
        await using var agent = await PortGateTlsTests.StartTlsAsync(((IPEndPoint)instrument.LocalEndpoint).Port, pki);
        PortGateLinkProtection? seen = null;
        await using var stream = await new PortGateTransportProvider().OpenAsync(new PortGateTarget("t", pki.Endpoint(agent.Port, pki.Controller), "architect-port", "edc-test")
            { Options = Options with { PostQuantum = PortGatePostQuantumMode.Require }, OnProtection = value => seen = value }, CancellationToken.None);
        Assert.Equal(PortGateLinkProtection.Hybrid, seen);
    }

    [Fact]
    public void Policy_names_are_validated_and_default_to_prefer()
    {
        Assert.Equal(PortGatePostQuantumMode.Prefer, ServicePostQuantum.Parse(null));
        Assert.Equal(PortGatePostQuantumMode.Require, ServicePostQuantum.Parse("require"));
        Assert.Equal(PortGatePostQuantumMode.Off, ServicePostQuantum.Parse("off"));
        Assert.Equal("transport.portgate.pq-policy.invalid", Assert.Throws<ServiceException>(() => ServicePostQuantum.Parse("Hybrid")).Code);
        Assert.Equal("prefer", new GatewayConfiguration("g", "h", 1).PostQuantum);
    }

    [Fact]
    public void Configuration_written_before_the_policy_existed_loads_as_prefer()
    {
        var json = """{"endpoint":"e","ownershipDirectory":"o","instruments":[],"gateways":[{"id":"g","host":"h","port":7}]}""";
        var configuration = System.Text.Json.JsonSerializer.Deserialize(json, ServiceJson.Type<ServiceConfiguration>())!;
        Assert.Equal("prefer", configuration.Gateways[0].PostQuantum);
    }
}
