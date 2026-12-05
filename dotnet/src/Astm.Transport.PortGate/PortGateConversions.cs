using System.Net.Security;
using Astm.Abstractions.Transport;
using global::PortGate.Client;

namespace Astm.Transport.PortGate;

/// <summary>Maps ASTM transport settings to PortGate and maps announced settings back.</summary>
public static class PortGateConversions
{
    public static PortGateEndpoint ToPortGate(this TcpEndpoint endpoint) =>
        new(endpoint.Host, endpoint.Port)
        {
            ConnectTimeout = endpoint.ConnectTimeout,
            Tls = endpoint.Tls is { } tls ? new SslClientAuthenticationOptions
            {
                TargetHost = tls.TargetHost ?? endpoint.Host,
                ClientCertificates = tls.ClientCertificates,
                RemoteCertificateValidationCallback = tls.CertificateValidation,
                EnabledSslProtocols = tls.Protocols,
            } : null,
        };

    public static SerialSettings ToAstm(this PortGateSerialSettings settings) =>
        new(settings.BaudRate, settings.DataBits, (SerialParity)settings.Parity,
            settings.StopBits == PortGateStopBits.Two ? SerialStopBits.Two : SerialStopBits.One,
            (SerialFlowControl)settings.FlowControl)
        {
            Dtr = settings.Dtr,
            Rts = settings.Rts,
        };

    public static PortGateSerialSettings ToPortGate(this SerialSettings settings) =>
        new(settings.BaudRate, settings.DataBits, (PortGateParity)settings.Parity,
            settings.StopBits switch
            {
                SerialStopBits.One => PortGateStopBits.One,
                SerialStopBits.Two => PortGateStopBits.Two,
                _ => throw new PortGateException("PORTGATE-CH-SETTINGS-UNSUPPORTED", "PortGate supports 1 or 2 stop bits"),
            },
            (PortGateFlowControl)settings.FlowControl)
        {
            Dtr = settings.Dtr,
            Rts = settings.Rts,
        };
}
