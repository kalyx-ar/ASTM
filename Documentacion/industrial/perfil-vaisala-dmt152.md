# Vaisala DMT152 · punto de rocío y humedad

`Astm.Plugin.Vaisala.Dmt152`, perfil `vaisala.dmt152.send` versión `1.0.0`, consulta una lectura con `SEND` por el flujo serie RS-485. Acepta una dirección de 0 a 99 cuando la instalación usa `POLL` y hace falta dirigir la consulta. El anfitrión abre el puerto con los parámetros configurados y conserva la custodia. [Guía M210865EN-K](https://docs.vaisala.com/r/M210865EN-K/en-US) · [Comando SEND](https://docs.vaisala.com/r/M210865EN-K/en-US/GUID-F0AF2384-5893-4715-BE16-97EDE33C3BA4/GUID-46BC11EA-EE05-47B6-A58E-6E22682F9122)

El perfil interpreta el formato de salida documentado `Tdf= … 'C H2O= … ppm`, incluida la variante Fahrenheit. La respuesta debe terminar en LF, con CR opcional. El perfil admite eco del comando y el indicador de consola. Registra la respuesta completa y conserva las unidades originales. Una respuesta con asteriscos se registra como lectura indisponible. Si la instalación usa un `FORM` diferente, el formato se confirma antes de adoptar el perfil. [Formato de salida](https://docs.vaisala.com/r/M210865EN-K/en-US/GUID-D2A6C1F3-2BB8-46E5-97B6-C70FA8BF2A50/GUID-6871CE2F-CA7F-497A-9A85-EE0D5185354C) · [Estado de error](https://docs.vaisala.com/r/M210865EN-K/en-US/GUID-D0930B33-5653-4637-A7D8-62B683E0F770)

```csharp
using System.Text.Json;
using Astm.Operations;
using Astm.Plugin.Vaisala.Dmt152;

using var input = JsonDocument.Parse("{}");
var request = new OperationEnvelope(Guid.NewGuid(), Dmt152.ReadDewPoint, 1,
    Dmt152.ProfileId, Dmt152.ProfileRevision, Dmt152.InputContract, input.RootElement);
var result = await Dmt152.ReadAsync(request, stream, trace, timeout, address, cancellationToken);
```

`address` vale `null` para una consulta sin dirección, cuando el modo del equipo lo admite. El flujo debe estar sincronizado y reservado para una consulta a la vez. Ante plazo vencido, el anfitrión recupera la sincronización antes de consultar nuevamente. La evidencia disponible corresponde a un instrumento simulado.
