# Forney Test Pilot TA-1253

El indicador de la prensa para ensayos de concreto permite recuperar por RS-232 tanto la curva de un ensayo como los resultados guardados. El manual indica 38 400 bit/s, 8 bits de datos, sin paridad, un bit de parada y sin control de flujo. [Manual de Forney MN-TA-1253.24.1, hardware](https://knowledge.forneyonline.com/hubfs/Knowledge%20Base%20Files/Knowledge%20Base%20-%20Operating%20Manuals/Test%20Pilot%20Digital/Forney_MN-TA-1253.24.1%20Digital%20Indicator%20Manual.pdf?hsLang=en#page=12)

| Salida | Qué documenta Forney |
|---|---|
| Curva del ensayo | Transferencia desde `RUN+` / `DOWNLOAD` (`PROCESO+` / `DESCARGAR` en el manual en español). El instrumento conserva los puntos hasta el comienzo de otro ensayo o hasta que se apaga. [Menú de descarga](https://knowledge.forneyonline.com/hubfs/Knowledge%20Base%20Files/Knowledge%20Base%20-%20Operating%20Manuals/Test%20Pilot%20Digital/Forney_MN-TA-1253.24.1%20Digital%20Indicator%20Manual.pdf?hsLang=en#page=18) |
| Resumen de ensayos almacenados | Transferencia desde `FILES` / `SEND TO FILE`. Es una opción distinta de la impresión. [Menú de archivos](https://knowledge.forneyonline.com/hubfs/Knowledge%20Base%20Files/Knowledge%20Base%20-%20Operating%20Manuals/Test%20Pilot%20Digital/Forney_MN-TA-1253.24.1%20Digital%20Indicator%20Manual.pdf?hsLang=en#page=24) |

La edición en español para software 3.3 indica capturar el texto con HyperTerminal y guardarlo con extensión `.csv`. La hoja de Excel del manual muestra una curva después de importar los datos. Para construir un perfil reproducible todavía faltan los bytes originales de ambas salidas, incluidos encabezados, orden de campos, unidades y finales de línea. [Manual de Forney MN-TA-1253-ES, secciones 5.5, 5.6.11, 11 y 12](https://es.scribd.com/document/446936673/MANUAL-PRENSA-DE-CONCRETO-FORNEY)

Para validar la primera integración, sirven una descarga original de curva y otra del resumen de un mismo ensayo, con el modelo, la versión y las unidades del indicador. El sistema ForneyLink TA-1258 ofrece una exportación por USB documentada por separado. [Migración a ForneyLink](https://knowledge.forneyonline.com/test-pilot-upgrade) · [Exportación ForneyLink](https://knowledge.forneyonline.com/exporting-test-data-from-forneylink)
