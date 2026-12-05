# Emerson FloBoss S600+ · lectura Modbus TCP

`Astm.Plugin.Emerson.FloBoss` lee un punto configurado del FloBoss S600+ por Modbus TCP. El perfil `emerson.floboss-s600-plus.modbus-tcp` versión `1.0.0` implementa lecturas `03` y `04` con conteo de bytes de 8 bits. Las direcciones, unidades y `Addr/Item` proceden del mapa Config600 de la instalación. El perfil admite enteros Enron de 16 y 32 bits, flotantes IEEE de 32 bits con orden normal o Rosemount y dobles IEEE de 64 bits. [Manual del FloBoss S600+, secciones 2.2, 6.3–6.4 y 7–9](https://www.emerson.com/is/content/emerson/en/final-control/documents/d301904x012.pdf) · [Especificaciones Modbus](https://www.modbus.org/modbus-specifications)

El anfitrión aporta el flujo TCP ya abierto, un `ITraceSink`, un plazo local y un ID de transacción de esa conexión. Configura el punto con la dirección **base cero que viaja en el mensaje**, no con el número impreso `30001`/`40001`. El tipo y la cantidad de direcciones se validan antes de enviar. Los valores del ejemplo son sintéticos y se reemplazan con el mapa aprobado del sitio.

```csharp
using System.Text.Json;
using Astm.Operations;
using Astm.Plugin.Emerson.FloBoss;
using Astm.Protocol.Modbus;

var point = new FloBossPoint("caudal", 7, ModbusRegisterTable.Input, 0x1234, 2,
    FloBossDataFormat.Float, "m³/h");
using var input = JsonDocument.Parse("{}");
var operation = new OperationEnvelope(Guid.NewGuid(), FloBossS600.ReadPoint, 1,
    FloBossS600.ProfileId, FloBossS600.ProfileRevision, FloBossS600.InputContract, input.RootElement);

var result = await FloBossS600.ReadAsync(operation, point, transactionId, stream, trace, timeout, cancellationToken);
```

`Astm.Protocol.Modbus` valida longitud, protocolo, unidad, transacción, función y forma de la respuesta. El perfil conserva el valor exacto en bytes del punto en hexadecimal, el recibo y una referencia a la trama. Una excepción Modbus vuelve con su código y sin lectura. Un plazo vencido, respuesta parcial o desacople de transacción exige restablecer el canal antes de volver a consultar. El anfitrión ejecuta una solicitud por vez en cada `Stream` y distingue el instante de adquisición de cualquier sello de tiempo oficial. El alcance actual es la lectura de puntos desde un enlace TCP configurado para conteo de bytes de 8 bits. RTU/ASCII, los modos de conteo extendido y la lectura de tickets son vías distintas que requieren sus propios perfiles.
