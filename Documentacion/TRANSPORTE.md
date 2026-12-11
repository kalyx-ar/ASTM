# Transporte: ASTM sobre Stream, conocimiento de transporte y PortGate

Pruebas sin hardware ni driver y acciones definidas por los plugins: [Pruebas de comunicación con PortGate](PRUEBAS-SERIE.md).

Estado pasivo por traza para consumidores de flujo: [snapshot, perfiles y ejemplo PortGate](OPERACION-OBSERVADA.md) (EDC #414). ASTM interpreta; el túnel conserva transporte/arbitraje.

Decisiones humanas del 2026-10-26:

1. **ASTM es un protocolo de nivel lenguaje.** El anfitrión entrega el transporte final ya abierto como un `Stream` bidireccional; ASTM interpreta y comunica en ambos sentidos sobre él. Quien usa ASTM mantiene la infraestructura (COM, red, TLS, reconexión, archivos).
2. **Los plugins aportan conocimiento de transporte**, no transporte: la especificación teórica del equipo (parámetros serie, rol TCP, puerto, MLLP, señales) con su evidencia del manual. ASTM nunca abre un puerto con ese conocimiento.
3. **Biblioteca de transporte opcional (`Astm.Transport`)** para que el anfitrión resuelva rápido qué entregar (COM local, TCP/TLS cliente o servidor, socket existente). Su configurador está abstraído: la misma configuración se entrega a un COM local o a un puerto detrás de PortGate.
4. **PortGate** (antes RemoteUSB) es la puerta de puertos serie y Ethernet: semáforo, kill switch, impugnación y administración remota; puede vivir en una red IoT aislada como túnel seguro de administración. Su cliente .NET (`PortGate.Client`) se queda en .NET: a velocidades serie el costo de .NET es despreciable y un cliente C++ sumaría interop y riesgo de memoria.
5. **`System.IO.Ports` aprobado** (paquete oficial de Microsoft) para el COM local de `Astm.Transport`, previendo Linux y macOS. Registro en [DEPENDENCIAS](DEPENDENCIAS.md).

## Capas

| Capa | Ensamblado | Conoce | No conoce |
|---|---|---|---|
| Protocolos | `Astm.Protocol.*` | LIS01/LIS02, MLLP, HL7 v2 (máquinas de estado sin E/S) | Transporte |
| Sesiones | `Astm.Runtime` | Un `Stream` abierto, reloj y `ITraceSink` | Cómo se abrió, semáforos, COM, TLS |
| Conocimiento | `Astm.Plugins` (+ plugins) | `TransportKnowledge` por perfil, con evidencia | Abrir puertos |
| Transporte opcional | `Astm.Transport` | `TransportTarget`, configurador, COM local (`System.IO.Ports`), TCP/TLS | Protocolos de laboratorio |
| Adaptador remoto | `Astm.Transport.PortGate` | Traduce parámetros entre ASTM y el SDK de PortGate y entrega el `Stream` | Interpretación del protocolo del instrumento |
| Infraestructura remota | `PortGate.Client` | Link, descubrimiento, tenencia y administración del agente | Interpretación de bytes del instrumento |

Una sesión trata el cierre o el fallo del `Stream` como desconexión. El semáforo, la tenencia del puerto y su pérdida son del anfitrión y del túnel: al perder la tenencia, `PortGate.Client` cierra el `Stream`.

## Conocimiento de transporte

Por perfil, todo opcional y con cita (`Evidence`) o marcado como hipótesis:

- Serie: baudios admitidos y por defecto, bits de datos, paridad, bits de parada, control de flujo, DTR/RTS que el equipo requiere.
- Red: rol del equipo (servidor o cliente TCP), puerto habitual, MLLP.
- Medio: bidireccional o sólo lectura (archivo, exportación, log).

Las señales de módem (DTR/RTS, break) son parte de la configuración del puerto, no del flujo de bytes: un `Stream` no las lleva.

## Configurador abstraído

El anfitrión elige **dónde** está el puerto y **cómo** se configura por separado:

- `SerialSettings` (baudios, datos, paridad, parada, flujo, DTR, RTS) se arma desde el conocimiento del perfil o a mano.
- El destino es un COM local, un endpoint TCP/TLS o un puerto de PortGate.
- `ITransportProvider.OpenAsync(target)` devuelve el `Stream`. Para PortGate, `PortGateTransportProvider` de `Astm.Transport.PortGate` lleva `SerialSettings` hasta el agente: los compara con los anunciados por el puerto y, si difieren y el anfitrión administra ese agente, los aplica con `SetConfig`; si no puede aplicarlos, falla con un error explícito en lugar de usar parámetros distintos.

## PortGate para equipos Ethernet

Además del puerto serie y del cliente TCP hacia un equipo servidor, PortGate escucha a un equipo que actúa como cliente TCP (dispositivo `tcp-listen`). En los tres casos se aplican el semáforo, el kill switch, la impugnación y la administración remota, y la red de los instrumentos puede quedar aislada detrás del agente.

## Capa postcuántica de PortGate

`PortGateTarget.Options` acepta un `PortGateOptions`; su campo `PostQuantum` fija la política de la capa ML-KEM-768 que PortGate agrega dentro de TLS:

| Política | Efecto |
|---|---|
| `Prefer` (predeterminada) | Usa la capa si el agente la ofrece y la plataforma tiene ML-KEM (Windows 11 24H2 o posterior, Linux con OpenSSL 3.5 o posterior); si no, queda en TLS |
| `Require` | Para enlaces que salen de la LAN: sin la capa falla con `PORTGATE-CH-PQ-REQUIRED` (el servicio lo informa como `transport.portgate.pq-required`) |
| `Off` | Sólo TLS; únicamente por compatibilidad |

`PortGateTransportProvider.OpenAsync` aplica la misma política al reconectar tras `SetConfig`. `PortGateTarget.OnProtection` informa la protección de la conexión que quedó abierta y `PortGateChannel.Protection` la de una conexión propia: `Plain` (sin TLS), `Classic` (TLS) o `Hybrid` (TLS y capa). La capa sólo se ofrece en conexiones TLS iniciadas por el controlador; las que inicia el agente y el endpoint Admin siguen sólo con TLS. La prueba de banco de Diagnostics usa un agente local sin TLS y por eso informa `Plain`.

## Latencia del túnel y de la operación

PortGate ofrece una sonda Link en el canal de control. Mide la ida y vuelta entre el controlador y el agente, incluso cuando otro controlador tiene el puerto. Sus muestras registran RTT y tiempos agotados. [PortGate #1](https://github.com/kalyx-ar/PortGate/issues/1)

ASTM mide consultas habilitadas por el perfil mediante `OperationLatency.MeasureAsync`. Cada muestra ejecuta una consulta a través del transporte habitual y cronometra hasta que el perfil interpreta un resultado del dispositivo. Sólo los recibos de la consulta medida que confirman un resultado exitoso entran en la mediana y el p95. El informe conserva los tiempos agotados, los fallos del dispositivo y los errores de transporte o de protocolo.

`Quick` hace 3 consultas consecutivas y `Extended` hace hasta 40 con pausas de 250 ms. Cada consulta conserva su propio plazo de respuesta. La serie se detiene tras un intercambio fallido para que una respuesta tardía no se atribuya a la consulta siguiente. El anfitrión debe restablecer la sincronización del transporte si quedó interrumpido.

El perfil MT-SICS para METTLER TOLEDO XPR y XPR Essential habilita la lectura de peso estable para esta medición. El anfitrión prepara la traza y abre un `Stream` exclusivo y sincronizado, sea COM local o un puerto detrás de PortGate. Luego llama a `MtSicsBalance.MeasureLatencyAsync` con el plazo de lectura apropiado para la instalación. [Perfil MT-SICS](industrial/perfil-mt-sics.md)

Para decidir si conviene iniciar una operación, el anfitrión puede usar el RTT y los tiempos agotados de Link como verificación previa. La prueba de operación mide además los tiempos de tramitación del protocolo y del equipo. El límite de admisión corresponde a la operación y al perfil de la instalación.
