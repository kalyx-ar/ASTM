# METTLER TOLEDO XPR · lectura de peso por MT-SICS

`Astm.Plugin.MettlerToledo.MtSics` implementa la consulta de **peso neto estable** para el perfil `mettler-toledo.xpr.mt-sics` revisión `1.0.0`. La pantalla o servicio que lo usa conserva la asociación con la muestra, el activo y el operador. El instante de adquisición procede de la traza del anfitrión. La base documental es el manual de comandos de XPR y XPR Essential, secciones «Command Formats» y «S – Stable weight value». [Manual del fabricante](https://www.mt.com/dam/P5/labtec/04_Micro_And_Ultra_Micro_Balances/03_Documentations/06_Guides/Reference_Manual_MT-SICS-XPR_EN.pdf)

El comando fijo `S` termina en CRLF. La respuesta exitosa entrega el decimal, su representación textual y la unidad original. `S I`, `S L`, `S +` y `S -` se registran como respuestas sin lectura válida. La primera revisión admite el subconjunto ASCII del formato de respuesta, por ejemplo `g`, `kg` y `mg`. Las unidades con caracteres extendidos quedan pendientes de verificar contra la codificación de la instalación.

## Consumir la librería

El paso inicial es preparar la custodia y abrir un COM con los valores configurados en el equipo. El anfitrión aporta `trace`, `portName`, `settings`, `timeout` y `cancellationToken`. `trace` implementa `ITraceSink` y se prepara antes de abrir el puerto. El ejemplo usa `SerialTarget` y `LocalTransportProvider` de `Astm.Transport`. El perfil recibe el `Stream` desde cualquier proveedor compatible.

```csharp
using System.Text.Json;
using Astm.Operations;
using Astm.Plugin.MettlerToledo.MtSics;
using Astm.Transport;

trace.EnsureReady();
await using var stream = await new LocalTransportProvider().OpenAsync(
    new SerialTarget("balanza-xpr", portName, settings), cancellationToken);

using var input = JsonDocument.Parse("{}");
var request = new OperationEnvelope(Guid.NewGuid(), MtSicsBalance.ReadStableWeight, 1,
    MtSicsBalance.ProfileId, MtSicsBalance.ProfileRevision, MtSicsBalance.InputContract, input.RootElement);
var result = await MtSicsBalance.ReadAsync(request, stream, trace, timeout, cancellationToken);
```

`MtSicsBalance.Catalog` publica el contrato de la consulta. `ReadAsync` registra los bytes en la custodia, conserva el identificador de la operación y devuelve una referencia a la respuesta. El plazo lo decide el anfitrión según el equipo y afecta la espera local. La ejecución requiere una sesión exclusiva con una consulta a la vez. Después de un plazo vencido, una cancelación o una respuesta mal formada, el anfitrión debe recuperar la sincronización antes de consultar de nuevo, porque puede quedar una respuesta tardía en el canal.

El perfil se verificó con flujo simulado. La instalación de una balanza física, su configuración serie y las capturas de un firmware concreto son validaciones de campo.
