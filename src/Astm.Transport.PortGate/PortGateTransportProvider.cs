using Astm.Abstractions.Transport;
using global::PortGate.Client;

namespace Astm.Transport.PortGate;

/// <summary>A port behind a PortGate agent. <see cref="Settings"/> are the same serial settings a local COM would use.</summary>
public sealed record PortGateTarget(string Id, TcpEndpoint Agent, string PortId, string ControllerId) : TransportTarget(Id)
{
    /// <summary>Required serial settings; null accepts whatever the agent has in force.</summary>
    public SerialSettings? Settings { get; init; }

    public int Priority { get; init; }

    public TimeSpan? Deadline { get; init; }

    /// <summary>Connection options. <see cref="PortGateOptions.PostQuantum"/> (<c>Prefer</c> by default, <c>Require</c> for links that leave the LAN,
    /// <c>Off</c> only for compatibility) applies to every connection <see cref="PortGateTransportProvider.OpenAsync"/> makes, including the
    /// reconnection after <c>SetConfig</c>. With <c>Require</c>, an agent without the layer fails with <c>PORTGATE-CH-PQ-REQUIRED</c>.</summary>
    public PortGateOptions? Options { get; init; }

    /// <summary>Called once with the protection of the connection that was finally opened (after any reconnection).</summary>
    public Action<PortGateLinkProtection>? OnProtection { get; init; }
}

/// <summary>
/// Opens a port behind PortGate as the final transport of an ASTM session. Required serial settings are compared with
/// the ones the agent announces; when they differ and an administrator is available, they are applied behind the tunnel
/// with <c>SetConfig</c> (the agent restarts its Link endpoint). Otherwise opening fails rather than using other settings.
/// </summary>
public sealed class PortGateTransportProvider(Func<PortGateTarget, CancellationToken, Task<PortGateAdminClient>>? administrator = null) : ITransportProvider
{
    public bool Supports(TransportTarget target) => target is PortGateTarget;

    public async ValueTask<Stream> OpenAsync(TransportTarget target, CancellationToken cancellationToken)
    {
        var port = (PortGateTarget)target;
        var options = port.Options ?? new PortGateOptions(port.ControllerId, port.PortId);
        var agent = port.Agent;
        var channel = await ConnectAsync(agent, options, cancellationToken).ConfigureAwait(false);
        try
        {
            if (port.Settings is { } required && channel.Port.Serial?.ToAstm() != required)
            {
                if (channel.Port.DeviceKind != "serial")
                    throw new PortGateException("PORTGATE-CH-NOT-SERIAL", $"port {port.PortId} is a {channel.Port.DeviceKind ?? "unknown"} device");
                if (administrator is null)
                    throw new PortGateException("PORTGATE-CH-SETTINGS-MISMATCH", $"port {port.PortId} has {channel.Port.Serial} and {required} is required");
                await channel.DisposeAsync().ConfigureAwait(false);
                var linkPort = await ApplyAsync(port, required, cancellationToken).ConfigureAwait(false);
                agent = agent with { Port = linkPort };
                channel = await ConnectAsync(agent, options, cancellationToken).ConfigureAwait(false);
                if (channel.Port.Serial?.ToAstm() != required)
                    throw new PortGateException("PORTGATE-CH-SETTINGS-MISMATCH", "the agent did not apply the required settings");
            }
            await channel.AcquireAsync(port.Priority, port.Deadline, cancellationToken).ConfigureAwait(false);
            port.OnProtection?.Invoke(channel.Protection);
            return new OwnedStream(channel.Stream!, new AsyncOwner(channel));
        }
        catch
        {
            await channel.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Connects to the agent without acquiring a port or changing configuration.</summary>
    public static Task<PortGateChannel> ConnectAsync(TcpEndpoint agent, PortGateOptions options, CancellationToken cancellationToken) =>
        PortGateChannel.ConnectAsync(agent.ToPortGate(), options, cancellationToken);

    private async Task<int> ApplyAsync(PortGateTarget port, SerialSettings settings, CancellationToken cancellationToken)
    {
        await using var admin = await administrator!(port, cancellationToken).ConfigureAwait(false);
        return await admin.SetSerialSettingsAsync(port.PortId, settings.ToPortGate(), port.Agent.Port, cancellationToken).ConfigureAwait(false);
    }

    private sealed class AsyncOwner(PortGateChannel channel) : IDisposable
    {
        public void Dispose() => channel.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }
}
