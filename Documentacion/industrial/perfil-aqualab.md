# AQUALAB 4TE, LITE y TDL · actividad de agua

`Astm.Plugin.Addium.Aqualab` interpreta la salida de terminal que produce el instrumento al completar una lectura. Los manuales publican tres campos separados por comas y con punto decimal. En orden, son el tiempo desde el cierre de la cámara en minutos, la temperatura de muestra en °C y la actividad de agua como número adimensional. La biblioteca conserva los bytes, comprueba la actividad de agua entre 0 y 1 y emite un recibo por lectura. [Manual 4TE §11.3](https://www.scribd.com/document/464704280/13484-AquaLab-Series-Four) · [Manual LITE §5](https://device.report/m/d570f4581b0aac775910269d315b2ded0b0d2d4eedf8e6b7259b91752f4b8383.pdf#page=35) · [Manual TDL §11.3](https://mail.tms-lab.com.my/product/meter-aqualab-tdl-benchtop-water-activity-meter/?attachment_id=635&download_file=5cd51fc136034#page=61)

Los ejemplos de terminal usan 9600 baudios, 8N1 y sin control de flujo. El anfitrión selecciona el COM y el modelo. `ReceiveAsync` lee una línea terminada en LF o CRLF. Si el anfitrión delimita el registro completo, `Decode` también admite un CR final o un registro ya delimitado sin terminador. La primera puesta en marcha debe confirmar el terminador y la versión del equipo. La asociación con la muestra, el lote o una repetición corresponde al anfitrión.

```csharp
using Astm.Plugin.Addium.Aqualab;

var result = await AqualabSerial.ReceiveAsync(Guid.NewGuid(), AqualabModel.Series4Te,
    stream, trace, timeout, cancellationToken);
```

La actividad de agua puede usarse en el control de alimentos y alimentos para animales según el método que corresponda al producto. En el informe se registra como `a_w`, con la temperatura de ensayo y la referencia a la lectura del equipo. [ISO 18787](https://www.iso.org/standard/63379.html)
