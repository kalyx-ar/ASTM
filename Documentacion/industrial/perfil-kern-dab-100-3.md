# KERN DAB 100-3

Analizador halógeno de humedad por secado para muestras que admiten el método gravimétrico. El perfil interpreta el informe final de impresión serie, con temperatura y modos de secado, masas inicial y residual, duración textual y humedad `%M` informada por el equipo.

## Interfaz y uso

- Librería `Astm.Plugin.Kern.Dab` y perfil `kern.dab-100-3.serial-print` 1.0.0.
- El equipo envía su protocolo de impresión por RS-232. El fabricante documenta 1200, 2400, 4800 o 9600 bit/s. Confirmá los parámetros y el cable con el instrumento instalado. El anfitrión delimita un informe completo y entrega sus bytes a `DabMoistureReport.Decode` junto con un identificador propio de recepción y un `ITraceSink`. [Manual KERN, secciones 12.1 a 12.4](https://dok.kern-sohn.com/manuals/files/English/dab-ba-e-2014.pdf#page=38)
- Se interpreta el formato textual en inglés de la sección 12.3, desde `MOISTURE DETERMINATION` hasta `Moisture:`. Se leen campos en línea o con etiqueta y valor en renglones consecutivos. La devolución conserva las masas en gramos y la temperatura de secado en grados Celsius. El decodificador acepta ASCII con `C` y texto UTF-8 con `°C`.
- El número de informe de 1 a 5 pertenece a la memoria del equipo y se reutiliza. La identidad de muestra, el ensayo y la prevención de duplicados pertenecen al anfitrión. La transmisión periódica de valores durante el secado usa otro formato.

`OperationReceipt` confirma la interpretación de un informe completo y `TraceRef` referencia los bytes entregados. El porcentaje se toma del campo informado y la duración se conserva tal como figura en el informe. La aptitud del secado para cada material depende del método aplicable.

## Evidencia

El ejemplo publicado y variantes sintéticas permitieron verificar la decodificación. Queda pendiente una captura física que confirme los límites del informe y su codificación en la instalación. [Ejemplo de impresión del fabricante](https://dok.kern-sohn.com/manuals/files/English/dab-ba-e-2014.pdf#page=40)
