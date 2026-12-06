# Instrumentación industrial

Los perfiles industriales usan `Astm.Operations` y `Astm.Abstractions` para declarar capacidades y conservar evidencia. Cada perfil define datos y operaciones de su instrumento. El anfitrión identifica muestras y activos, aplica reglas de calidad y emite los informes. Las librerías se pueden consumir directamente desde un anfitrión .NET.

El método de ensayo y la interfaz se verifican por separado. Por ejemplo, ASTM D4052 identifica el ensayo de densidad y ASTM E1947 especifica un formato de intercambio para cromatografía. La declaración de un formato de intercambio se hace cuando la salida del equipo o su software lo confirma. [ASTM D4052](https://store.astm.org/d4052-22.html) · [ASTM E1947](https://store.astm.org/standards/e1947)

## Qué se puede integrar

Hay **33 familias industriales** con código y pruebas de software en 24 bibliotecas. La validación con el equipo físico está pendiente para todas. Las pruebas disponibles usan archivos, informes y tramas sintéticas, con conexiones locales en los perfiles que las requieren. Las dos integraciones mediante exportaciones son Anton Paar DMA e Instron con Bluehill. [Resultados de verificación](../ESTADO.md) · [Inventario por industria](../../README.md#instrumentos-implementados-por-industria)

| Sector principal | Familia | Lectura implementada | Qué comprobar con el equipo instalado |
|---|---|---|---|
| Agroalimentos y Bromatología | [AQUALAB 4TE, LITE y TDL](perfil-aqualab.md) | Actividad de agua, temperatura de muestra y tiempo de medición por serie. | Cotejar delimitación original, campos y valores con la pantalla del equipo. |
| Agroalimentos y Bromatología | [Vaisala PR-33-AC](perfil-vaisala-pr33.md) | Concentración, temperatura e índice de refracción mediante consulta UDP. | Confirmar unidad de la curva y contrastar los estados normal y sin muestra. |
| Agroalimentos y Bromatología | [DICKEY-john GAC 2500 INTL/C](perfil-gac-2500.md) | Humedad, temperatura y peso hectolítrico de granos mediante CSV01 por RS-232. | Confirmar las columnas y las unidades del equipo instalado con una lectura normal y una con error. |
| Agroalimentos y Bromatología | [Minolta CR-300/CR-310 con DP-301](perfil-minolta-cr300.md) | Color absoluto CIELAB de la pantalla por RS‑232C. | Confirmar modo, iluminante, cable y valores mostrados. |
| Calidad de agua y efluentes | [YSI EXO con adaptador 599825](perfil-ysi-exo.md) | pH, conductividad, temperatura, potencial redox, turbidez, oxígeno disuelto y otros parámetros de las sondas configuradas por Modbus RTU. | Confirmar orden de bytes y cotejar una lectura y el estado de un parámetro no disponible. |
| Calidad de agua y efluentes | [Hanna HI98190/HI98191](perfil-hanna-hi9819x.md) | pH, mV del electrodo y temperatura mediante RAS por USB. | Confirmar la suma de comprobación y el estado de rango con una captura del equipo. |
| Calidad de agua y efluentes | [Atlas Scientific EZO-pH y EZO-DO](perfil-atlas-ezo.md) | Consultas UART de pH y oxígeno disuelto en mg/L. | Confirmar modo de lectura individual, códigos de respuesta y unidad de salida del EZO-DO. |
| Hidrocarburos y gases | [Anton Paar DMA](perfil-ap-connect.md) | Densidad y temperatura opcional en la exportación de AP Connect. | Encabezados, unidades, método e identificación de muestra en un archivo de la instalación. |
| Hidrocarburos y gases | [Emerson FloBoss S600+](perfil-floboss.md) | Puntos del computador de flujo por Modbus TCP. | Comparar el mapa Config600 y un valor recibido con el punto mostrado en planta. |
| Hidrocarburos y gases | [Endress+Hauser Promass 300/500](perfil-promass.md) | Caudal, densidad y temperatura por Modbus TCP. | Verificar dirección de registro, orden de bytes y unidad para cada variable elegida. |
| Hidrocarburos y gases | [Vaisala DMT152](perfil-vaisala-dmt152.md) | Punto de rocío y humedad en ppm por RS-485. | Cotejar el formato `FORM`, la dirección si se usa y una lectura indisponible. |
| Hidrocarburos y gases | [DeFelsko PosiTector UTG Advanced](perfil-defelsko-posi.md) | Espesor ultrasónico de pared por USB serie. | Comparar espesor y unidad con la lectura del visor en una tubería o un tanque. |
| Construcción y asfalto | [Proceq Digi-Schmidt 2000](perfil-proceq-digi-schmidt.md) | Informe serie de rebotes y estimación de resistencia informada por el esclerómetro. | Comparar la serie de impactos y el resumen con la impresión inglesa en unidades métricas. |
| Construcción y asfalto | [DeFelsko PosiTest AT-A](perfil-defelsko-posi.md) | Arrancamiento por USB serie. | Contrastar un ensayo terminado y uno cancelado, con unidad y estado. |
| Construcción y asfalto | [Brookfield DV-II+Pro](perfil-brookfield-dvii-pro.md) | Impresión serie de viscosidad, temperatura, velocidad y par. | Capturar una impresión con el sistema de unidades del laboratorio y comprobar un estado fuera de rango. |
| Metales y recubrimientos | [DeFelsko PosiTector 6000 Advanced](perfil-defelsko-posi.md) | Espesor de recubrimiento sobre metal por USB serie. | Identificar sonda, sustrato y canales si se trabaja en modo dúplex. |
| Metales y recubrimientos | [DeFelsko PosiTector 200 Advanced](perfil-defelsko-posi.md) | Espesor de recubrimiento en sustratos como concreto o plástico, total o por capa. | Comparar la cantidad y el orden de capas que entrega la sonda instalada. |
| Metales y recubrimientos | [DeFelsko PosiTector SPG Advanced](perfil-defelsko-posi.md) | Perfil de superficie por USB serie. | Cotejar sonda, sustrato y unidad, especialmente con la sonda TS para concreto. |
| Metales y recubrimientos | [Zehntner ZOL 1150](perfil-zehntner-zol-1150.md) | Brillo en línea, geometría y estadísticas por UDP. | Capturar un datagrama del cabezal y cotejar geometría, alarma de brillo y estado del equipo. |
| Metales y recubrimientos | [DeFelsko PosiTector RTR H Advanced](perfil-defelsko-posi.md) | Altura de perfil con cinta réplica por USB serie. | Cotejar etiqueta de altura, unidad y grado de cinta C/XC. |
| Metales y recubrimientos | [DeFelsko PosiTector DPM Advanced](perfil-defelsko-posi.md) | Temperatura, humedad y diferencia superficie–rocío por USB serie. | Contrastar los cinco campos base y la variante con bulbo húmedo si está habilitada. |
| Metales y recubrimientos | [DeFelsko PosiTector SST Advanced](perfil-defelsko-posi.md) | Sales solubles, conductividad de referencia y muestra y datos de la extracción por USB serie. | Cotejar valores, unidades y campos presentes en una determinación completa. |
| Metales y recubrimientos | [DeFelsko PosiTector PC Advanced](perfil-defelsko-posi.md) | Espesor curado previsto del recubrimiento en polvo por USB serie. | Cotejar una lectura válida y capturar los estados por debajo y por encima del rango. |
| Papel, plásticos y envases | [Mitutoyo LITEMATIC VL-50-B/VL-50S-B](perfil-mitutoyo-litematic.md) | Dimensión y espesor por RS-232C. | Confirmar dirección, unidad configurada y modo de lectura del indicador. |
| Papel, plásticos y envases | [Mark-10 Serie 5](perfil-mark10-serie5.md) | Fuerza, picos y promedio por GCL2. El M5-2-COF también informa fricción. | Confirmar la polaridad y la salida con unidades. Cotejar una lectura de fricción en el modelo COF. |
| Papel, plásticos y envases | [DeFelsko PosiTector SHD Advanced](perfil-defelsko-posi.md) | Dureza Shore A o D por USB serie. | Confirmar escala y presencia de duración para la sonda instalada. |
| Papel, plásticos y envases | [Instron con Bluehill Universal](perfil-bluehill.md) | Resultados de ensayo mecánico por probeta en una tabla exportada. | Cotejar identificador, columnas y unidades con la plantilla del método utilizado. |
| Papel, plásticos y envases | [Mark-10 TT01](perfil-mark10-tt01.md) | Consulta del par que muestra el equipo por RS-232 o USB serie. | Comparar picos en ambos sentidos y documentar configuración de polaridad. |
| Laboratorio y metrología | [METTLER TOLEDO XPR/XPR Essential](perfil-mt-sics.md) | Peso neto estable por consulta MT-SICS. | Contrastar unidad, respuesta estable y respuesta sin peso disponible. |
| Laboratorio y metrología | [Keysight Truevolt 34461A](perfil-keysight-truevolt.md) | Tensión AC/DC y resistencia a dos hilos por SCPI/TCP. | Verificar el socket habilitado y cotejar una adquisición por función. |
| Laboratorio y metrología | [Fluke 1523/1524](perfil-fluke-1523-1524.md) | Temperatura por canal y conversión de sonda por RS-232. | Verificar sonda, unidad y canal. El segundo canal corresponde al 1524. |
| Laboratorio y metrología | [KERN DAB 100-3](perfil-kern-dab-100-3.md) | Informe final de humedad por secado y masas por RS-232. | Cotejar principio y fin del informe, codificación y masas con una corrida completa. |
| Laboratorio y metrología | [Rotronic HF5A](perfil-rotronic-hf5a.md) | Humedad relativa, temperatura y punto de rocío por Modbus RTU sobre RS-485. | Comparar el bloque SI con la pantalla y confirmar comportamiento con sonda ausente. |

## Mediciones para Bromatología

Una ficha de muestra o lote puede reunir mediciones de varios perfiles. El anfitrión aporta el método de ensayo y el vínculo entre lectura y muestra. La medición de agua de proceso se puede asociar a su punto de muestreo.

| Medición | Perfil disponible |
|---|---|
| Actividad de agua y temperatura de muestra | [AQUALAB](perfil-aqualab.md) |
| Concentración en línea y °Bx si la curva activa lo indica | [Vaisala PR-33-AC](perfil-vaisala-pr33.md) |
| Humedad, temperatura y peso hectolítrico de granos | [GAC 2500 INTL/C](perfil-gac-2500.md) |
| Color CIELAB de la muestra | [Minolta CR-300/CR-310 con DP-301](perfil-minolta-cr300.md) |
| pH, mV del electrodo y temperatura | [Hanna HI98190/HI98191](perfil-hanna-hi9819x.md) |
| pH, conductividad, turbidez y oxígeno en agua | [YSI EXO](perfil-ysi-exo.md) · [Atlas EZO para pH y oxígeno disuelto](perfil-atlas-ezo.md) |
| Humedad por secado | [KERN DAB 100-3](perfil-kern-dab-100-3.md) |
| Masa de muestra | [METTLER TOLEDO XPR](perfil-mt-sics.md) |
| Viscosidad de un producto | [Brookfield DV-II+Pro](perfil-brookfield-dvii-pro.md) |
| Condiciones de cámara o depósito | [Rotronic HF5A](perfil-rotronic-hf5a.md) |
| Par de cierre o apertura de envases | [Mark-10 TT01](perfil-mark10-tt01.md) |

## Candidatos para ampliar la cobertura

Los candidatos de la tabla requieren fuentes o capturas adicionales antes de incorporarse al recuento.

| Instrumento y aplicación | Evidencia de interfaz | Alcance inicial propuesto |
|---|---|---|
| HunterLab ColorFlex EZ · color en papel, textiles, plásticos y alimentos | El equipo guarda resultados en USB en CSV o en el formato ASCII nativo `.dtg`. [Manual del fabricante](https://www.hunterlabcolor.cn/media/documents/ColorFlex_EZ_Users_Manual_ver_2.0_A60-1014-593.1.pdf#page=41) | Conseguir un `.dtg` que conserve la escala, el iluminante y el observador, y comprobar qué metadatos se mantienen en cada lectura. |
| Hanna HI84532 · acidez titulable de jugos | Exporta registros y curvas de titulación como texto por USB. [Manual, transferencia de datos](https://www.hannainst.com/hubfs/product-manuals/MAN84532_07_21.pdf#page=43) | Obtener un registro con concentración y unidad, uno fuera de rango que conserve su comparador y una curva completa con volumen y pH. |
| HORIBA F-72/73/74 · pH de laboratorio | La tabla del fabricante describe los registros serie de medidas y calibraciones. [Tabla de comandos y formato](https://static.horiba.com/fileadmin/Horiba/Products/Water/Download/Instruction_Manual/F-72_73_74_DS-72_CommandTable_.pdf#page=16) | Confirmar con una captura el encuadre y los campos de muestra, estado, pH y temperatura antes de incorporar el perfil. |
| Hach pHD/ORP sc · tratamiento de aguas y efluentes | El manual de los sensores publica registros Modbus para pH, potencial redox y temperatura. [Manual, apéndice A](https://cdn.hach.com/7FYZVWYB/at/nknv4nbh4n853475v3fb69tx/DOC0235803253_4ed.pdf#page=27) | Identificar el controlador y su interfaz externa, verificar el mapa efectivo de una sonda y cotejar la escala y unidad de temperatura y potencial redox. |
| Parr 6200 · poder calorífico de combustibles | La tabla D-2 de la versión anterior a octubre de 2010 define el archivo de corrida, incluidas unidades codificadas, estado y calor de combustión. Esa revisión también tiene salida de impresora RS-232. La ficha actual especifica USB. [Manual 442M, apéndice D](https://www.parrinst.com/wp-content/uploads/downloads/2011/06/442M_Parr_6200-Calorimeter-Operating-Instructions-pre-Oct-2010.pdf#page=74) · [Equipo actual](https://www.parrinst.com/products/oxygen-bomb-calorimeters/6200-isoperibol-calorimeter/specifications/) | Empezar por el archivo de corrida entregado por el anfitrión. Interpretar determinación o estandarización, estado preliminar o final y unidad. Obtener ejemplos de ambas clases y un informe serie si se requiere esa vía. |
| Humboldt HM-3000.3F · suelos y asfalto | El manual describe la descarga ASCII por terminal de los ensayos CBR/LBR y Marshall. [Manual, secciones CBR/LBR y Marshall](https://www.humboldtmfg.com/legacy-manuals/HM-3000_man_0708.pdf#page=29) | Obtener una descarga completa por ensayo y cotejar carga, penetración o desplazamiento, unidades y límites del registro. Con esas muestras se puede definir el lector. |
| Forney Test Pilot TA-1253 · compresión de concreto | Se documentan dos descargas RS-232. Sigue pendiente una captura pública identificable de los bytes transmitidos. [Evidencia y manuales](evidencia-forney-test-pilot.md) | Conseguir una curva de carga-tiempo y un resumen archivado. Cada captura permite especificar y probar su propio tipo de registro. |

## Incorporar un instrumento

1. Identificar modelo, firmware, interfaz habilitada y operación. Registrar la evidencia del fabricante por perfil y conservar la versión del método de ensayo cuando la fuente la informe.
2. Usar COM directo como referencia para el ingreso serie. El mismo perfil recibe el flujo de otro proveedor cuando el anfitrión lo configura. La primera etapa se verifica con COM directo o un flujo simulado según la evidencia disponible. Para archivos o API, el anfitrión entrega el contenido asociado a su origen.
3. Probar respuestas completas y parciales, rechazos, vencimiento del plazo y conservación del original. Identificar qué datos trae el equipo y cuáles agrega el anfitrión, por ejemplo el vínculo con una muestra o un lote.
4. Incorporar el perfil validado al anfitrión que lo consume y comprobar el recorrido hasta la muestra o el activo al que se asocia la lectura.
