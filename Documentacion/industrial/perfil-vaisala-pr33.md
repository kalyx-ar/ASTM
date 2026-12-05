# Vaisala PR-33-AC · refractometría sanitaria

`Astm.Plugin.Vaisala.Pr33` prepara la consulta de medición `0x04` para el refractómetro sanitario **PR-33-AC** por UDP al puerto 50023. La respuesta repite el número de paquete y trae campos de texto. El perfil interpreta `CONC` como concentración informada, `T` como temperatura de proceso en °C, `nD` como índice de refracción y `Status` como estado del equipo. Conserva la respuesta completa y correlaciona su número de paquete. [Solicitud y campos de medición](https://docs.vaisala.com/r/M212411EN-B/en-US/GUID-55002F66-66D4-4631-B023-228CCCFA71C3/GUID-811C8B87-1DF4-4BFF-AED1-075C16B9F54C) · [Protocolo UDP](https://docs.vaisala.com/r/M212411EN-B/en-US/GUID-55002F66-66D4-4631-B023-228CCCFA71C3/GUID-2671883C-33B4-4237-B004-EF98D5599AE2)

El anfitrión elige un número de paquete por consulta, registra el envío y entrega a `Decode` un datagrama íntegro del equipo configurado. También declara la unidad de la curva activa cuando la verificó, por ejemplo °Bx para una aplicación de jugos o jarabes. El estado normal y una concentración presente completan la operación. El estado sin muestra y las respuestas de error del instrumento se registran como fallos. Ante otros estados se conservan los datos informados y queda indeterminada su validez.

```csharp
var query = Pr33Refractometer.Prepare(request, packetNumber);
// El anfitrión envía query.Bytes y recibe el datagrama en su conexión UDP.
var result = Pr33Refractometer.Decode(request, packetNumber, datagram, trace, configuredUnit);
```

Para la comprobación física, contrastar concentración, unidad, temperatura y estado con una lectura del equipo y otra con el proceso sin muestra.
