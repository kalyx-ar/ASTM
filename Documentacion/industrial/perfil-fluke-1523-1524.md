# Fluke 1523 y 1524

Lectura de temperatura de referencia en laboratorio y en instalaciones industriales. El 1523 usa el canal 1 y el 1524 admite los canales 1 y 2. Las termocuplas se usan en el canal 1. El perfil recupera la última medición disponible del canal seleccionado.

## Interfaz y uso

- Librería `Astm.Plugin.Fluke.ReferenceThermometer` y perfil `fluke.1523-1524.rs232` 1.0.0.
- `ReferenceThermometer.ReadAsync` recibe un `OperationEnvelope` para `metrology.temperature.read-reference`, el modelo, el canal, un `Stream` dúplex y un `ITraceSink`. Para abrir el COM, habilitá la comunicación serie en el termómetro y elegí 9600 bit/s (predeterminado) o 2400 bit/s, 8 bits de datos, sin paridad y un bit de parada. [Guía técnica de Fluke, sección 6](https://assets.fluke.com/manuals/1523-24_tgeng0200.pdf#page=53)
- La operación consulta `CALC1:CONV:NAM?` o `CALC2:CONV:NAM?`, `UNIT:TEMP?` y `READ? 1` o `READ? 2`, en ese orden. El anfitrión mantiene el puerto en uso exclusivo y la sonda y la unidad estables durante la secuencia. Las consultas comparten un único plazo.
- La operación admite conversiones de temperatura PRT `ITS`, `ITS5`, `CVD` y `RPRT`, y los tipos de termocupla de la tabla 20. Para una conversión fuera de este alcance, devuelve un recibo fallido y conserva el código informado. La tabla asigna `TRES` a dos configuraciones y requiere evidencia adicional para distinguirlas. [Guía técnica de Fluke, tabla 20](https://assets.fluke.com/manuals/1523-24_tgeng0200.pdf#page=81)
- Una lectura válida trae canal, conversión de sonda, valor decimal, texto original y unidad `C` o `F`. Si el equipo informa `0.0,OL`, se devuelve un recibo fallido sin lectura. Una respuesta `0.0` es una lectura válida.

`TraceRef` vincula las respuestas que sustentan la lectura. El anfitrión decide cómo vincularla con una sonda calibrada, un activo o un ensayo y si necesita una medición más reciente.

## Evidencia

Las tres consultas y las respuestas de medición válida e indisponible se verificaron con un flujo dúplex simulado. Queda pendiente cotejar el intercambio con el termómetro y la sonda física.
