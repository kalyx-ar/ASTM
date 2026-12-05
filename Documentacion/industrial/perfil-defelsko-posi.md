# DeFelsko PosiTector Advanced y PosiTest AT-A · medidas de superficies

`Astm.Plugin.DeFelsko.PosiTector` recibe lecturas espontáneas por USB serie. El fabricante documenta esta salida para cuerpos PosiTector Advanced desde el número de serie 784000 y equipos PosiTest AT-A con pantalla a color. El anfitrión abre el COM y elige el perfil según el equipo y la sonda instalados. El receptor conserva el paquete original y valida los delimitadores STX y EOT y los campos admitidos para esa sonda. [Guía de transmisión USB](https://www.defelsko.com/resource-pages/setup-usb-serial-streaming-mode) · [Formato PDF](https://dl.defelsko.com/resources/PosiTectorAdvanced-USBserial.pdf)

| Equipo | Lecturas cubiertas | Ejemplo de aplicación |
|---|---|---|
| PosiTector 200 Advanced | Espesor total o por capa | Recubrimientos sobre concreto, madera y plásticos, ASTM D6132. [PosiTector 200](https://www.defelsko.com/positector-200) |
| PosiTector 6000 Advanced | Espesor de recubrimiento, sustrato ferroso/no ferroso y canales dúplex documentados | Recubrimientos sobre metal, ASTM D7091. [PosiTector 6000](https://www.defelsko.com/positector-6000) |
| PosiTector SPG Advanced | Perfil de superficie | Acero y, con la sonda TS, concreto, ASTM D8271. [PosiTector SPG](https://www.defelsko.com/positector-spg) |
| PosiTector SHD Advanced | Dureza Shore A o D y duración cuando el equipo la informa | Caucho y plásticos, ASTM D2240. [PosiTector SHD](https://www.defelsko.com/positector-shd) |
| PosiTest AT-A | Presión o fuerza de arrancamiento, estado, duración y otros parámetros informados | Adherencia y resistencia de superficie en concreto, ASTM D7234 o C1583 según el ensayo. [PosiTest AT](https://www.defelsko.com/positest-at) |

El sitio del fabricante declara CR como separador. Su guía PDF indica el byte LF bajo esa misma etiqueta. El receptor admite CR, LF y CRLF y delimita la lectura por marcadores. La captura cierra con el primer separador que sigue a EOT. En un flujo CRLF, el LF restante se conserva al leer la trama siguiente. Las unidades, los nombres de campo y los estados se conservan tal como los entrega el instrumento. En AT-A, un ensayo terminado y un resultado que incumple el criterio de aceptación son estados independientes.

```csharp
using Astm.Plugin.DeFelsko.PosiTector;

var result = await PosiSerialStreaming.ReceiveAsync(receptionId, PosiInstrument.Ultrasonic200,
    stream, trace, timeout, cancellationToken);
```

`receptionId` lo asigna el anfitrión para correlacionar la recepción. El anfitrión reserva un lector por flujo. La evidencia disponible usa paquetes sintéticos de las cinco familias. La comprobación de cada sonda se completa con el equipo y su firmware.
