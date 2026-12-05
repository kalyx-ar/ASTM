# Mark-10 Serie 5 · fuerza y fricción

`Astm.Plugin.Mark10.Series5` consulta medidores Serie 5 por GCL2 sobre RS-232 o USB serie. El perfil `mark-10.series-5.gcl2` versión `1.0.0` usa `?C` para la fuerza actual, `?PT` para el pico de tracción, `?PC` para el pico de compresión y `?A` para la lectura de promedio que entrega el modo del equipo. Cada operación agrega un recibo con referencia a los bytes originales. [Manual de la Serie 5, §§9.1, 9.6–9.7](https://mark-10.com/downloads/product-downloads/manualSeries5.pdf#page=22)

El instrumento se configura en **Numeric + Units**. El perfil conserva el signo transmitido, porque la polaridad es configurable. En el modelo M5-2-COF, conserva `COF` como unidad reportada para el coeficiente de fricción. El fabricante documenta este modelo para aplicaciones ASTM D1894 y ofrece accesorios de ensayo de tracción y pelado para papel, películas y envases. [M5-2-COF](https://mark-10.com/products/cof-gauges/m5-2-cof/) · [Accesorios para papel y películas](https://mark-10.com/products/grips-attachments/packaging-peel-friction/)

```csharp
using System.Text.Json;
using Astm.Operations;
using Astm.Plugin.Mark10.Series5;

using var input = JsonDocument.Parse("{}");
var request = new OperationEnvelope(Guid.NewGuid(), Series5Gauge.ReadPeakTension, 1,
    Series5Gauge.ProfileId, Series5Gauge.ProfileRevision, Series5Gauge.InputContract, input.RootElement);
var result = await Series5Gauge.ReadAsync(request, stream, trace, timeout, cancellationToken);
```

El anfitrión abre el flujo y consulta de a una lectura con la salida automática deshabilitada. El instrumento puede devolver un error GCL2 sin lectura numérica. La velocidad, los accesorios y la interpretación del modo de ensayo corresponden al montaje. La evidencia disponible usa un instrumento simulado.
