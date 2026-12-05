# Mark-10 TT01 · par de cierres

`Astm.Plugin.Mark10.Tt01` lee el valor que muestra el medidor. Envía `?\r` por RS-232 o USB serie y recibe una línea con valor y unidad. El perfil admite `ozFin`, `lbFin`, `kgFcm`, `Ncm` y `Nm`. Conserva el texto numérico, el valor con su signo y los bytes del intercambio. El instrumento se configura en **Numeric + Units**, con 8N1 y la velocidad de la instalación. Durante la consulta, la conexión se reserva para ese intercambio y se evita la salida automática en el mismo puerto. [Manual TT01, §§5–6, 10 y 12.1](https://mark-10.com/downloads/product-downloads/manualMTT01.pdf#page=17)

El anfitrión declara el modo que ve en el instrumento, como lectura en tiempo real o pico horario. El resultado identifica el modo como configuración de origen. El sentido del giro se informa para valores distintos de cero con polaridad estándar o invertida confirmada. Con polaridad omitida o desconocida, queda indeterminado. La respuesta `*10` genera un recibo de error. La captura de apertura y cierre se asocia en el anfitrión con la etapa que realiza el operador. El mismo medidor puede aportar el par de retirada a ensayos de retención de par en cierres roscados. [ASTM D2063/D2063M](https://store.astm.org/d2063_d2063m-24.html)

```csharp
using System.Text.Json;
using Astm.Operations;
using Astm.Plugin.Mark10.Tt01;

using var payload = JsonDocument.Parse("{}");
var request = new OperationEnvelope(Guid.NewGuid(), Tt01CapTorque.ReadDisplayedTorque, 1,
    Tt01CapTorque.ProfileId, Tt01CapTorque.ProfileRevision, Tt01CapTorque.InputContract, payload.RootElement);
var result = await Tt01CapTorque.ReadAsync(request, stream, trace, timeout,
    Tt01Polarity.Standard, Tt01Mode.PeakCounterClockwise, cancellationToken);
```

Las pruebas usan respuestas del manual y un flujo dúplex simulado. En campo, corresponde verificar los dos sentidos de giro, la configuración de polaridad y el modo de pico. La consulta devuelve un valor del visor. La identificación de dos picos sucesivos requiere otra operación.
