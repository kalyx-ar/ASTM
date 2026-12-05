# YSI EXO · calidad de agua

`Astm.Plugin.Ysi.Exo` consulta la última lectura disponible de la sonda mediante el adaptador Modbus **599825**. Usa Modbus RTU por RS-232 o RS-485 en un flujo que abre el anfitrión. La función de lectura `03` consulta los bloques de tipos, estados y valores IEEE 754. Su posición en el bloque determina a qué parámetro corresponde cada valor. El mismo perfil admite distintas combinaciones de sondas y respeta el mapa que entrega el adaptador. [Adaptador 599825](https://www.ysi.com/product/id-599825/EXO-Modbus-Signal-Output-Adapter) · [Mapa y códigos del fabricante, pp. 50–53](https://www.ysi.com/File%20Library/Documents/Manuals/EXO-User-Manual-Web.pdf#page=50)

Se interpretan pH, temperatura, potencial redox, conductividad, turbidez en NTU o FNU, oxígeno disuelto, sólidos disueltos y suspendidos, amoníaco, amonio, nitrato y cloruro cuando están habilitados. Los códigos que no tienen un nombre o unidad definidos por el perfil se preservan con el valor que informe el equipo. Un canal no disponible lleva su estado sin valor numérico. Los valores de los canales válidos se conservan aunque la lectura sea parcial.

El anfitrión declara la dirección, verifica el orden de palabras y bytes, y reserva el flujo para la consulta de los tres bloques. Configura el muestreo periódico en el equipo previamente y respeta el silencio entre tramas del bus. El perfil lee la última muestra almacenada. La asociación con un punto de agua o una muestra y el instante de adquisición pertenecen al sistema anfitrión. Para la puesta en marcha, comparar una lectura reciente y otra con un canal no disponible contra KOR o la indicación de referencia. Los tres bloques se leen en solicitudes sucesivas.

```csharp
using System.Text.Json;
using Astm.Operations;
using Astm.Plugin.Ysi.Exo;
using Astm.Protocol.Modbus;

using var payload = JsonDocument.Parse("{}");
var request = new OperationEnvelope(Guid.NewGuid(), ExoWaterQuality.ReadWaterQuality, 1,
    ExoWaterQuality.ProfileId, ExoWaterQuality.ProfileRevision, ExoWaterQuality.InputContract, payload.RootElement);
var result = await ExoWaterQuality.ReadAsync(request, unitId, verifiedFloatOrder, stream, trace,
    timeout, cancellationToken);
```
