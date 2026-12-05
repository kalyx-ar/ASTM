# Mitutoyo LITEMATIC VL-50-B y VL-50S-B

Medición dimensional con fuerza de contacto baja para papel, películas y láminas finas, según el palpador y las condiciones del método. El perfil lee el valor que muestra el equipo y conserva la distinción entre valor actual, máximo, mínimo y diferencia entre extremos (TIR).

## Interfaz y uso

- Librería `Astm.Plugin.Mitutoyo.Litematic` y perfil `mitutoyo.litematic.vl-50.rs232` 1.0.0.
- `LitematicGauge.ReadAsync` recibe un `OperationEnvelope` para `metrology.dimension.read-display`, un canal de 1 a 99, la unidad del indicador, un `Stream` dúplex y un `ITraceSink`. El anfitrión mantiene el puerto en uso exclusivo durante la consulta.
- El anfitrión abre RS-232C con los parámetros del instrumento. El fabricante documenta 4800, 9600 o 19200 bit/s, 7 u 8 bits de datos, paridad ninguna, par o impar y dos bits de parada. Verificá el cable cruzado y la dirección de canal. [Boletín 2066, interfaz RS-232C](https://www.mitutoyo.com/webfoo/wp-content/uploads/2066_Litematic.pdf#page=8)
- La consulta `GA01\r\n`, por ejemplo, solicita el valor del canal 01. Una respuesta como `GN01,+00012.345\r\n` trae modo, canal y valor firmado. El perfil valida que el canal recibido coincida con el solicitado. El alcance cubre consultas dirigidas a un equipo.
- La respuesta omite la unidad. El anfitrión confirma `mm` o `in` contra la configuración del indicador, con la variante del equipo que corresponda. Se devuelve esa unidad junto con el modo del indicador, el decimal y el valor textual original.

Cada lectura incluye `OperationReceipt` y `TraceRef`. El anfitrión decide si el modo mostrado corresponde al ensayo y cómo asociar la lectura a la muestra. La operación solo consulta el indicador.

En un laboratorio que siga la guía ASTM D6988 para el espesor de probetas de película plástica, la aptitud del instrumento se determina con el palpador, la fuerza y el procedimiento de medición de la instalación. [ASTM D6988](https://store.astm.org/standards/d6988)

## Evidencia

La lectura, la correlación de canal y la custodia se verificaron con un flujo dúplex simulado. En una instalación se cotejan la unidad, la dirección y la respuesta con el indicador físico. [Boletín 2066, modos y especificaciones](https://www.mitutoyo.com/webfoo/wp-content/uploads/2066_Litematic.pdf#page=4)
