# Endress+Hauser Promass 300/500 · variables de proceso por Modbus TCP

`Astm.Plugin.EndressHauser.Promass`, perfil `endress-hauser.promass-300-500.modbus-tcp` versión `1.0.0`, lee una variable configurable del caudalímetro con la función `03`. Admite caudal másico, caudal volumétrico, caudal volumétrico corregido, densidad, densidad de referencia y temperatura. Lee dos registros como un valor IEEE-754 de 32 bits. El anfitrión verifica el firmware, el mapa de la instalación y la unidad configurada para el punto. [Información de registros Promass 300/500](https://bdih-download.endress.com/file/5730ec4f77ef6b58ea90f476ab9f4b04/www.modbus.org#page=14)

`WireAddress` es el valor de dirección que se transmite en el mensaje. Cuando el mapa aplicable presenta la dirección en base uno, se resta uno al configurar el punto. Si presenta la dirección de trama, se usa tal como aparece. `unitId` y `byteOrder` se toman de la configuración del equipo. El perfil admite las cuatro disposiciones del parámetro *Byte order*.

| Configuración Promass | Valor de `ModbusFloatOrder` |
|---|---|
| `1–0–3–2` | `WordSwap` |
| `0–1–2–3` | `LittleEndian` |
| `2–3–0–1` | `ByteSwapInWords` |
| `3–2–1–0` | `BigEndian` |

```csharp
using System.Text.Json;
using Astm.Operations;
using Astm.Plugin.EndressHauser.Promass;

var point = new PromassPoint(PromassQuantity.Density, wireAddress, unit);
using var input = JsonDocument.Parse("{}");
var request = new OperationEnvelope(Guid.NewGuid(), PromassProcessVariables.ReadVariable, 1,
    PromassProcessVariables.ProfileId, PromassProcessVariables.ProfileRevision,
    PromassProcessVariables.InputContract, input.RootElement);
var result = await PromassProcessVariables.ReadAsync(request, point, unitId, transactionId,
    byteOrder, stream, trace, timeout, cancellationToken);
```

La lectura entrega el valor, los cuatro bytes originales, un recibo y la referencia a la trama. Una excepción Modbus conserva su código sin producir una medición. `Astm.Protocol.Modbus` comprueba unidad, transacción, función y longitud antes de entregar el dato. El anfitrión mantiene una consulta activa por `Stream`. La evidencia disponible cubre los cuatro órdenes mediante respuestas simuladas.
