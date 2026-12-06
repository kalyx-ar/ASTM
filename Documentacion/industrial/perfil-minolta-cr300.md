# Minolta CR-300 y CR-310 con DP-301 · color

El perfil `minolta.cr300.dp301.rs232` lee el color absoluto CIELAB que se muestra en el procesador DP-301. Es aplicable al control de color de productos como polvos, pastas y granos, con el accesorio y acondicionamiento de muestra que corresponda. Se conecta mediante el cable RS‑232C del DP-301 y usa 4800 baudios, 7 bits, paridad par y 2 bits de parada como configuración documentada de fábrica. [Manual CR-300, pp. 35, 64–68 y 85–86](https://manualzz.com/doc/23135462/minolta-cr--300--cr--310--cr--321--cr--331--cr--331c-chro...)

`Cr300Chroma.ReadAsync` consulta la pantalla con `X` seguido de CRLF, valida los 32 caracteres de la pantalla y los dos caracteres de posición del cursor y entrega número de lectura, L*, a* y b*. El iluminante C o D65 lo confirma el anfitrión, junto con el modo absoluto CIELAB, antes de abrir la sesión. El perfil conserva la pantalla original y su traza. La consulta recupera la lectura visible en el equipo.

Los ensayos de software comprueban el mensaje de solicitud, las coordenadas con signo y el rechazo de pantallas de edición y calibración. En el piloto físico queda cotejar los valores con el visor, verificar el cable y confirmar modo e iluminante. [Seguimiento #34](https://github.com/kalyx-ar/ASTM/issues/34)
