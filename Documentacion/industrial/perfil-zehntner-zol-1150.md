# Zehntner ZOL 1150

Medición de brillo en línea para pinturas, recubrimientos, papel, películas y chapas. El perfil interpreta la telemetría `DSM` de un cabezal que difunde resultados por UDP. Como cada mensaje trae el ángulo, la lectura puede asociarse a 20°, 60° u 85°, según la geometría del equipo.

ASTM D523 especifica esas geometrías para brillo especular de muestras no metálicas. El anfitrión vincula cada medición con el método de la muestra y las condiciones de la instalación. [ASTM D523](https://store.astm.org/standards/d523)

## Interfaz y uso

- Librería `Astm.Plugin.Zehntner.Zol1150` y perfil `zehntner.zol-1150.udp-dsm` 1.0.0.
- El anfitrión escucha en UDP 4450, identifica el cabezal por la procedencia del datagrama y entrega un mensaje `DSM` completo a `Zol1150Telemetry.Decode`. La trama empieza con `DSM|` y termina con el carácter ASCII `0x3B`. [Manual de ZOL 1150 V1.5, §10.2.1](https://media.screeningeagle.com/asset/Downloads/220315_ZOL1150-Manual_V1_5.pdf#page=32)
- El resultado conserva el brillo, mínimo, máximo y desvío informados en unidades de brillo (GU), el ángulo y la hora del instrumento sin zona horaria. La alarma del material y el error del instrumento son campos independientes. Con error del instrumento, el recibo es fallido y los valores quedan disponibles para diagnóstico.
- El alcance es el mensaje `DSM`, publicado una vez por segundo. La telemetría rápida `DSF` trae el valor de brillo sin ángulo ni estado en la trama. El anfitrión conserva el vínculo entre la procedencia de la lectura y el lote o tramo de producción.

Se verificaron la recepción UDP local, la decodificación y la custodia del mensaje con datos sintéticos basados en el manual. Queda pendiente comprobar con un cabezal físico la configuración de difusión, el ángulo y la hora de la instalación.
