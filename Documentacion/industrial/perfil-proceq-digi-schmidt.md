# Proceq Digi-Schmidt 2000

Captura de números de rebote en concreto endurecido a partir de la impresión serie del esclerómetro. El perfil conserva los rebotes incluidos en el informe, la identificación del equipo y de la serie, la dirección del impacto, el modo de promedio y los parámetros originales. También entrega media, extremos, dispersión y la estimación de resistencia calculada por el instrumento.

## Interfaz y uso

- Librería `Astm.Plugin.Proceq.DigiSchmidt` y perfil `proceq.digi-schmidt-2000.serial-print` 1.0.0.
- `DigiSchmidtPrint.Decode` recibe un informe completo, un identificador de recepción y un `ITraceSink`. El anfitrión captura la salida del puerto serie de impresora, con el cable indicado por Proceq y la configuración de la unidad instalada, y delimita un informe por entrega. La operación admite el formato inglés métrico de la figura 5.9, desde la cabecera enmarcada hasta la línea final. [Manual de Digi-Schmidt, §5.2.4 y figura 5.9](https://media.screeningeagle.com/asset/Downloads/DigiSchmidt_Operating%20Instructions_Multilingual_high.pdf)
- La fecha y la hora se interpretan como hora local del instrumento. El informe trae una estimación en N/mm², equivalente a MPa. La librería conserva el valor informado y el anfitrión lo presenta como una estimación derivada del rebote. Para estimar la resistencia del concreto instalado con ASTM C805/C805M, el laboratorio establece una correlación para su concreto y su equipo. [ASTM C805/C805M](https://store.astm.org/c0805_c0805m-25.html)

El recibo y la traza asocian la lectura con los bytes capturados. Se verificó el formato con informes sintéticos basados en el ejemplo de Proceq. Queda pendiente una captura del puerto de impresora en una unidad instalada.
