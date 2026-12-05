# Instron · resultados de Bluehill Universal

`Astm.Plugin.Instron.Bluehill` importa tablas de resultados delimitadas del software Bluehill Universal. El perfil `instron.bluehill-universal.results.csv` versión `1.0.0` usa un mapa definido por el anfitrión. Cada fila representa una probeta y puede traer varias determinaciones. Los nombres de columnas y las unidades dependen de la configuración del método de exportación. [Opciones de exportación de Instron](https://www.instron.com/wp-content/uploads/2024/06/bluehill-universal-results-and-raw-data-exports.pdf)

Los encabezados de este ejemplo son sintéticos. El anfitrión aporta una custodia preparada, los bytes completos y un identificador estable de recepción. El lector admite comillas, codificaciones UTF-8, UTF-16 y ASCII, separadores configurables y encabezados que empiezan después de los primeros registros. `HeaderRecord` cuenta registros delimitados no vacíos, empezando en 1. Cada archivo debe contener una tabla con un solo encabezado. Si el exportador genera varias tablas o curvas crudas, se entrega por separado la tabla final de resultados.

```csharp
using Astm.Formats.Industrial;
using Astm.Plugin.Instron.Bluehill;

var layout = new CsvExportLayout("bluehill-traccion-v1", "Specimen") { RunColumn = "Batch" };
CsvMeasurementColumn[] results =
[
    new("maximum-force", new("Force", FixedUnit: "N")),
    new("tensile-strength", new("Strength", FixedUnit: "MPa", AllowEmpty: true))
];

var batch = BluehillResultsCsv.Import(receptionId, csvBytes, layout, results, trace);
```

Una columna marcada `AllowEmpty` puede omitir su medida en una fila. Todas las filas necesitan un identificador de probeta y al menos una medida. Los números se interpretan con la cultura configurada y se conserva el texto original de cada celda. El archivo se registra antes de interpretar. El recibo informa la interpretación del archivo. El anfitrión decide su aceptación, vinculación, persistencia y emisión de informes.
