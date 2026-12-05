# Brookfield DV-II+Pro · viscosidad rotacional

`Astm.Plugin.Brookfield.DvIiPro` recibe la salida de impresión serie del viscosímetro DV-II+Pro. El perfil `brookfield.dv-ii-plus-pro.serial-print` versión `1.0.0` interpreta las líneas CGS y SI documentadas en las figuras II-18 e II-21. Conserva viscosidad, velocidad de giro, código de husillo, porcentaje de par, temperatura, tensión y velocidad de corte cuando están disponibles. También conserva el tiempo textual que imprime el equipo. [Manual M03-165-F0612, §§II.6–II.8 y Apéndice H](https://www.brookfieldengineering.com/-/media/ametekbrookfield/manuals/obsolete%20manuals/dviipro%20m03165f0612.pdf?l=#page=21)

La salida en **modo de impresión serie** está documentada a 9600 baudios, 8 bits, sin paridad, un bit de parada y sin control de flujo. El anfitrión abre el puerto y aporta `trace` y `receptionId`. `ReceiveAsync` espera líneas con LF o CRLF. Si la instalación delimita el registro de otra forma, el anfitrión entrega el registro completo a `Decode`. El perfil registra la línea original en ambos casos.

```csharp
using Astm.Plugin.Brookfield.DvIiPro;

var result = await DvIiProPrint.ReceiveAsync(receptionId, stream, trace, timeout, cancellationToken);
```

El par fuera de rango, el indicador de par negativo y los campos indisponibles se conservan como estados. Una viscosidad numérica con par inferior al rango recomendado se entrega con `UnderRange` para revisión. En asfalto, el montaje de alta temperatura y el procedimiento aplicable, por ejemplo ASTM D4402, se verifican por separado. La captura de la línea no determina condiciones del ensayo ni genera una declaración de conformidad. [Aplicaciones Thermosel de Brookfield](https://www.brookfieldengineering.com/products/temperature-control/thermosel-system) · [Referencia ASTM D4402 de Brookfield](https://www.brookfieldengineering.com/-/media/ametekbrookfield/tech-sheets/more-solutions-2017.pdf?la=#page=75)
