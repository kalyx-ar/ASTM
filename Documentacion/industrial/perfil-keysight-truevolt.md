# Keysight Truevolt 34461A · mediciones por SCPI

`Astm.Plugin.Keysight.Truevolt`, perfil `keysight.truevolt-34461a.scpi` versión `1.0.0`, ejecuta tres consultas por el socket SCPI TCP del 34461A. Las operaciones del catálogo miden tensión continua (`MEAS:VOLT:DC?`), tensión alterna (`MEAS:VOLT:AC?`) o resistencia a dos hilos (`MEAS:RES?`). Los comandos seleccionan la función de medida y disparan una adquisición. El anfitrión reserva el instrumento para el ensayo y abre la conexión a la interfaz habilitada en el equipo. La guía del 34461A documenta el socket en el puerto 5025 y la terminación LF. [Guía de operación y SCPI](https://www.keysight.com/us/en/assets/9018-03876/service-manuals/9018-03876.pdf)

```csharp
using System.Text.Json;
using Astm.Operations;
using Astm.Plugin.Keysight.Truevolt;

using var input = JsonDocument.Parse("{}");
var request = new OperationEnvelope(Guid.NewGuid(), Truevolt34461A.MeasureDcVoltage, 1,
    Truevolt34461A.ProfileId, Truevolt34461A.ProfileRevision, Truevolt34461A.InputContract, input.RootElement);
var result = await Truevolt34461A.ReadAsync(request, stream, trace, timeout, cancellationToken);
```

Una respuesta exitosa conserva el número en notación original, la unidad que corresponde a la función y la referencia a la trama recibida. El código numérico documentado de sobrecarga (`9.9E37`) produce un recibo sin medición. Después de una respuesta parcial o un plazo vencido, el anfitrión restablece el canal. La evidencia disponible corresponde a un instrumento simulado.
