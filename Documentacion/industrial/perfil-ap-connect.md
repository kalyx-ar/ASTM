# Anton Paar DMA · exportación de resultados AP Connect

`Astm.Plugin.AntonPaar.ApConnect` importa densidad de archivos CSV exportados por AP Connect para los densímetros DMA. El perfil `anton-paar.dma.ap-connect.csv` versión `1.0.0` admite una segunda lectura de temperatura si el archivo la contiene. Puede conservar método, fecha original, estado e identificador de corrida mediante columnas explícitas. [Familia DMA](https://www.anton-paar.com/corp-en/products/details/dma/?sku=325153) · [Exportación de AP Connect](https://www.anton-paar.com/us-en/products/details/ap-connect/)

El anfitrión entrega los bytes exportados, un identificador de recepción estable, el mapa de esa instalación y la custodia. Los encabezados del ejemplo son sintéticos. Las unidades pueden venir de una columna o de una unidad fija confirmada en la configuración del exportador. Si se exporta el método, se conserva el texto de la fuente. La fecha queda como texto para evitar asignarle una zona horaria que el archivo podría omitir.

```csharp
using Astm.Formats.Industrial;
using Astm.Plugin.AntonPaar.ApConnect;

var layout = new CsvExportLayout("ap-connect-dma-v1", "Muestra", ';', "es-AR")
{
    MethodColumn = "Método",
    TimestampColumn = "Fecha de medición"
};

var batch = ApConnectDensityCsv.Import(receptionId, csvBytes, layout,
    new CsvValueColumn("Densidad", UnitColumn: "Unidad de densidad"), trace,
    temperature: new CsvValueColumn("Temperatura", FixedUnit: "°C"));
```

Cada registro importado conserva su ordinal, las lecturas y una referencia al archivo original. Un encabezado ambiguo, una fila mal formada o una densidad ausente invalidan el lote antes de que el anfitrión lo acepte. Los datos de instrumento, método y unidad se verifican contra la plantilla real antes de usar el perfil con resultados de producción. Esta revisión consume CSV. Para adoptar la API REST o el puerto del DMA se requiere la documentación de la versión instalada. [API de AP Connect](https://www.anton-paar.com/corp-en/services-support/document-finder/application-reports/using-ap-connects-rest-interface-for-lims-integration-and-excel-based-data-analysis/)
