# Rotronic HygroFlex 5 Advanced · monitoreo ambiental

`Astm.Plugin.Rotronic.Hf5a` consulta humedad relativa, temperatura del aire y punto de rocío en un bloque de seis registros de entrada Modbus RTU. La función `04` empieza en la dirección de protocolo decimal `31000`, correspondiente al primer registro SI `31001` del manual. La lectura devuelve `%rH` y `°C`. La biblioteca comprueba CRC y dirección y conserva las tramas. Lee los tres valores en la misma solicitud y mantiene los valores finitos aun si algún otro dato no está disponible. [Mapa Modbus del HF5A](https://service.rotronic.com/products-manual/modbus2_2.html)

El anfitrión abre y sincroniza el enlace RS-485 y configura la velocidad, la dirección y el orden de bytes de la instalación. Los predeterminados documentados son 19200, 8N1 y dirección 247. La aplicación pasa el orden configurado entre las cuatro variantes del manual. Cada enlace admite una consulta a la vez. Los tiempos de espera, el silencio entre tramas y la dirección de transmisión del adaptador corresponden al anfitrión. Los flags de sonda de otros registros se pueden incorporar en una operación posterior.

```csharp
using System.Text.Json;
using Astm.Operations;
using Astm.Plugin.Rotronic.Hf5a;
using Astm.Protocol.Modbus;

using var payload = JsonDocument.Parse("{}");
var request = new OperationEnvelope(Guid.NewGuid(), Hf5aEnvironment.ReadEnvironment, 1,
    Hf5aEnvironment.ProfileId, Hf5aEnvironment.ProfileRevision, Hf5aEnvironment.InputContract, payload.RootElement);
var result = await Hf5aEnvironment.ReadAsync(request, unitId, ModbusFloatOrder.BigEndian,
    stream, trace, timeout, cancellationToken);
```

Las mediciones pueden alimentar registros ambientales de cámaras, depósitos y procesos de secado, por ejemplo en alimentos, farmacia, textiles y papel. La prueba con un equipo debe cotejar los tres valores con su pantalla o software, verificar el orden de bytes y documentar qué devuelve el transmisor cuando falta la sonda.
