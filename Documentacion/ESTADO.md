# Estado de la implementación

2026-12-11. El servicio de comunicación negocia la capa postcuántica de PortGate (ML-KEM-768 dentro de TLS, [#37](https://github.com/kalyx-ar/ASTM/issues/37)). La política `postQuantum` (`prefer`, `require`, `off`) se configura por agente o por instrumento, `require` falla con `transport.portgate.pq-required`, y la protección negociada (`plain`, `classic`, `hybrid`) aparece en el listado de puertos, en el estado de la sesión, en la traza y en la prueba de banco. Pruebas con agente nativo real: capa presente (`hybrid`), `off` (`classic`), agente compilado sin la capa (`classic` con `prefer`, error con `require`) y sin TLS (`plain`). Sin cambios en PortGate. [Administración del servicio](ADMINISTRACION-SERVICIO.md)

2026-12-05. Se incorporaron cuatro familias con interfaz física: [GAC 2500 INTL/C](industrial/perfil-gac-2500.md) para humedad de grano, [Minolta CR-300/310](industrial/perfil-minolta-cr300.md) para color CIELAB, [Hanna HI98190/91](industrial/perfil-hanna-hi9819x.md) para pH y [Atlas EZO-pH/EZO-DO](industrial/perfil-atlas-ezo.md) para pH y oxígeno disuelto. El catálogo de fuentes suma 42 familias, 33 industriales y 9 clínicas. Los cuatro proyectos compilaron en Release con Strong Name. Dos corridas de ASTM aprobaron 803 pruebas cada una y omitieron una que requiere una traza privada. CTest de PortGate aprobó 2 de 2 con repetición. La matriz indica el cotejo físico y las configuraciones pendientes por equipo. [Matriz industrial](industrial/README.md#qué-se-puede-integrar) · [#34](https://github.com/kalyx-ar/ASTM/issues/34)

2026-12-05. Se implementó la medición de consultas interpretadas con MT-SICS como primer perfil habilitado. ASTM validó 793 casos en Release y omitió uno por requerir una traza privada. El recorrido nuevo mide la lectura de peso estable desde un agente PortGate nativo hasta un instrumento serie simulado. Las comprobaciones distinguen respuesta válida, confirmación de protocolo, tiempo agotado y error del dispositivo. [Latencia y transporte](TRANSPORTE.md#latencia-del-túnel-y-de-la-operación) · [#33](https://github.com/kalyx-ar/ASTM/issues/33)

2026-12-05. ASTM 0.8.0-beta.1 conserva las 38 familias y reorganiza la solución. El agente, el SDK, Link/Admin v1 y los vectores residen en [PortGate](https://github.com/kalyx-ar/PortGate). ASTM fija una revisión del SDK y accede al puerto remoto por Astm.Transport.PortGate. La suite Release con Strong Name aprobó 787 casos y omitió uno por requerir una traza privada. PortGate aprobó 2 de 2 pruebas nativas desde su repositorio. [Notas de versión](versiones/0.8.0-beta.1.md) · [Separación #32](https://github.com/kalyx-ar/ASTM/issues/32)

2026-12-05. `0.8.0-preview.3` incorpora [AQUALAB 4TE/LITE/TDL](industrial/perfil-aqualab.md) para actividad de agua, [Vaisala PR-33-AC](industrial/perfil-vaisala-pr33.md) para refractometría sanitaria y [YSI EXO 599825](industrial/perfil-ysi-exo.md) para calidad de agua. El inventario suma 38 familias, 29 industriales y 9 clínicas. Los tres plugins compilaron en Release con Strong Name. Dos ejecuciones de la solución ASTM en Debug aprobaron 787 casos y omitieron uno que requiere una traza privada. Las pruebas de los nuevos perfiles usaron tramas basadas en los manuales y flujos simulados. Queda pendiente el cotejo físico de los tres perfiles.

2026-12-05. `0.8.0-preview.2` suma siete familias y eleva el inventario a 26 industriales y 9 clínicas. [DeFelsko](industrial/perfil-defelsko-posi.md) incorpora UTG, RTR H, DPM, SST y PC mediante el receptor USB serie existente. [Mark-10 TT01](industrial/perfil-mark10-tt01.md) consulta el par mostrado y [Rotronic HF5A](industrial/perfil-rotronic-hf5a.md) lee humedad, temperatura y punto de rocío por Modbus RTU. Los tres plugins compilaron en Release con Strong Name de distribución. Dos corridas en serie de la solución ASTM en Debug aprobaron 769 pruebas cada una y omitieron una que requiere una traza privada. La validación de los perfiles nuevos utiliza tramas sintéticas y queda pendiente la comprobación física. [Inventario ampliado #25](https://github.com/kalyx-ar/ASTM/issues/25)

2026-12-05. `0.8.0-preview.1` versiona la expansión industrial de 19 familias. La solución ASTM en Debug aprobó 738 pruebas en cada una de dos ejecuciones en serie y omitió una que requiere una traza privada. CTest en Release aprobó 2 de 2 en ambas ejecuciones. La publicación de `0.7.0` y de la preview queda pendiente de Authenticode. [Preparación de releases #22](https://github.com/kalyx-ar/ASTM/issues/22)

La implementación industrial quedó registrada en el commit `2898d6b1ab68`. La solución ASTM en Debug aprobó 738 pruebas y omitió una que requiere una traza privada. En una repetición con colecciones en paralelo fallaron dos pruebas de comunicación de PortGate. Ambas pasaron aisladas y la suite completa pasó al ejecutar las colecciones en serie. CTest en Release aprobó 2 de 2 en dos ejecuciones. Las comprobaciones se hicieron con equipos simulados. [Implementación industrial #7](https://github.com/kalyx-ar/ASTM/issues/7) · [Inventario por industria #8](https://github.com/kalyx-ar/ASTM/issues/8)

2026-12-05. El [inventario por industria](../README.md#instrumentos-implementados-por-industria) identifica 9 familias clínicas y 19 industriales en la rama de expansión. La [matriz clínica](clinica/README.md) registra las pruebas reales en curso y su alcance conocido por equipo. El [listado industrial](industrial/README.md) identifica la prueba física pendiente por familia. Recuento documental contrastado con los proyectos y sus perfiles.

2026-12-05. [Proceq Digi-Schmidt 2000](industrial/perfil-proceq-digi-schmidt.md) interpreta la impresión serie inglesa de rebotes y conserva la estimación de resistencia del instrumento. [Zehntner ZOL 1150](industrial/perfil-zehntner-zol-1150.md) interpreta la trama UDP `DSM` y distingue la alarma de brillo del error del equipo. Los dos plugins compilaron en Release con Strong Name. Aprobaron 153 casos focalizados de `Astm.Tests` en Debug (`Astm.Tests.Industrial`, `OperationContractTests`, `CompleteMessageTests` y `AstmSessionTests`) sobre `7b19cf0` con cambios locales. Se usaron registros sintéticos derivados de los manuales y una conexión UDP local. Quedan pendientes las pruebas con equipos físicos.

2026-12-05. [Mitutoyo LITEMATIC](industrial/perfil-mitutoyo-litematic.md) consulta dimensiones por canal y conserva el modo del indicador. [Fluke 1523/1524](industrial/perfil-fluke-1523-1524.md) obtiene la última temperatura y verifica la conversión de la sonda y la unidad. [KERN DAB 100-3](industrial/perfil-kern-dab-100-3.md) interpreta un informe final de secado completo entregado por el anfitrión. Los tres plugins compilaron individualmente en Release con Strong Name. Aprobaron 137 casos focalizados de `Astm.Tests` en Debug (`Astm.Tests.Industrial`, `OperationContractTests`, `CompleteMessageTests` y `AstmSessionTests`) sobre `7b19cf0` con cambios locales. Las pruebas de los nuevos perfiles usaron flujos simulados y registros sintéticos derivados de los manuales. Queda pendiente la comprobación física.

2026-12-05: [DeFelsko Posi](industrial/perfil-defelsko-posi.md) recibe lecturas de espesor, perfil de superficie, dureza y arrancamiento de cinco familias por USB serie. [Brookfield DV-II+Pro](industrial/perfil-brookfield-dvii-pro.md) interpreta impresión serie CGS/SI y conserva los estados del par. [Mark-10 Serie 5](industrial/perfil-mark10-serie5.md) consulta fuerza y las lecturas de COF que reporta el equipo. Los tres plugins compilaron individualmente en Release con Strong Name. En Debug aprobaron 114 casos focalizados de `Astm.Tests` (`Astm.Tests.Industrial`, `OperationContractTests`, `CompleteMessageTests` y `AstmSessionTests`) sobre `7b19cf0` con cambios locales. Los registros de esta etapa fueron simulados. Queda pendiente la comprobación en los equipos físicos.

2026-12-05: [Promass 300/500](industrial/perfil-promass.md) lee variables por Modbus TCP. [Vaisala DMT152](industrial/perfil-vaisala-dmt152.md) consulta punto de rocío y humedad por serie. [Keysight Truevolt 34461A](industrial/perfil-keysight-truevolt.md) mide tensión AC/DC y resistencia por SCPI. Los perfiles comparten encuadre ASCII o Modbus y custodian las tramas. Se aprobaron 93 casos focalizados en Debug (`Astm.Tests.Industrial`, `OperationContractTests`, `CompleteMessageTests` y `AstmSessionTests`) sobre `7b19cf0` con los cambios locales. Los perfiles nuevos se verificaron con instrumentos simulados. La validación en los equipos físicos queda pendiente.

2026-12-05: [Anton Paar DMA/AP Connect](industrial/perfil-ap-connect.md), [Instron Bluehill](industrial/perfil-bluehill.md) y [FloBoss S600+](industrial/perfil-floboss.md) implementados como librerías .NET separadas. Los dos primeros comparten lectura de archivos delimitados con mapas explícitos. FloBoss usa el módulo compartido de lectura Modbus TCP. Compilación individual Release con Strong Name correcta para los tres plugins. En Debug se aprobaron 79 casos de `Astm.Tests` filtrados por `Astm.Tests.Industrial`, `OperationContractTests`, `CompleteMessageTests` y `AstmSessionTests`, sobre `7b19cf0` con los cambios locales. La evidencia incluye archivos y flujos simulados y una conexión TCP local. La plantilla de cada instalación, el mapa Config600 y la validación de campo pertenecen a la adopción del equipo.

2026-12-05: separación de la [documentación clínica](clinica/README.md) e [industrial](industrial/README.md) y de sus perfiles en la solución. [MT-SICS](industrial/perfil-mt-sics.md) ofrece la consulta de peso estable del perfil XPR/XPR Essential, recibo y referencia de traza. Fueron aprobados 53 casos focalizados de MT-SICS, contratos de operaciones, mensajes completos y sesiones clínicas en `Astm.Tests` (Debug, sobre `7b19cf0` con los cambios de esta rama). La evidencia industrial corresponde a un flujo simulado. La validación con balanza física y la incorporación al catálogo IPC y a EDC quedan pendientes.

0.7.0, 2026-11-22: listado de agentes y puertos PortGate y administración
autenticada del servicio neutral ([ADMINISTRACION-SERVICIO](ADMINISTRACION-SERVICIO.md)),
extensión aditiva de `astm-service/1.0`. Veintitrés paquetes 0.7.0 en Release,
Strong Name con la clave de la distribución (token `066190a23251f202`): los
veintidós de siempre más `Astm.Service`, que contiene la API nueva. NuGet sin
firma y DLL Authenticode NotSigned. SHA-256 de paquetes y DLL en
`verification-0.7.0.json` junto a los paquetes del feed local. Suite repetida
625 correctas/una omitida (14/15 s) y CTest 2/2 (9,91/9,61 s) con la versión 0.7.0.

2026-11-22, rama `feat/servicio-administracion` (sin push): el servicio neutral
suma, de forma aditiva dentro de `astm-service/1.0`, `gateways.list` (agentes
PortGate y sus puertos, parámetros serie anunciados, semáforo si se observa e
instrumentos que los usan; nunca adquiere ni configura) y la configuración
autenticada: `admin.challenge`/`admin.authenticate` (firma ECDSA P-256 de un
principal declarado en el archivo local), `instruments.list/put/remove` y
`gateways.put/remove` con revisión, validación contra perfiles y transportes,
verificación contra PortGate sin `SetConfig`, auditoría JSON Lines y escritura
atómica del archivo de configuración. `PortGate.Client` agrega
`PortGateDiscovery`. Diseño: [ADMINISTRACION-SERVICIO](ADMINISTRACION-SERVICIO.md).
Análisis sin implementar: [IDENTIFICACION-ASISTIDA](IDENTIFICACION-ASISTIDA.md).

Evidencia local: `dotnet test Astm.slnx` **625 correctas y una omitida**
(traza privada), repetida (14/13 s), con 21 casos nuevos, incluidos los de
PortGate real (`PORTGATE_EXE` del build del checkout principal, mismo C++ que
`be737c4`). CTest 2/2 repetido (7,67/7,73 s). **NativeAOT no verificado:** la
publicación falla antes de compilar porque la auditoría NuGet trata como error
el aviso alto GHSA-p3jp-9v83-76w9 de `Microsoft.DotNet.ILCompiler` 10.0.13
(NU1903); actualizar el SDK/ILCompiler requiere aprobación humana. Sin
dependencias nuevas, sin cambios en PortGate C++, sin datos reales.

2026-11-03: [servicio neutral local](SERVICIO-NEUTRAL.md) implementado, contrato
`astm-service/1.0`. `Astm.Service` reutiliza motores y contratos; `astm-service`
compone 14 perfiles, sin dependencia de un LIS, Diagnostics o Python.NET.
Sesiones con tenencia exclusiva entre procesos, COM/TCP/PortGate, contenido
completo, operaciones FIFO/cancelación/estado y observadores. Callbacks de
consultas, ingestión íntegra y custodia confirmada por entrada; sin DB/spool ni
reenvío automático de operaciones inciertas. Decimal exacto como texto y
proyección de schemas IPC explícita. UC/UF incorporan lectura incremental
acotada en su plugin. Negocio, cola durable y reconciliación siguen en el host.

Evidencia local final: **601 correctas y una omitida** por traza privada,
repetidas (13/13 s), incluyendo 23 casos nuevos. CTest **2/2** repetido
(8,28/7,97 s). NativeAOT win-x64 ejecutado realmente con Python 3.12.14:
descubrimiento/descripción de los 14 perfiles, inventario canónico, `Deferred`
con AE y parada ordenada; carga sintética de 10.000 mensajes en una sesión
(16,915 s para el recorrido del consumidor y parada). Es una prueba corta sin
SLO de rendimiento ni custodia durable. Verificaciones privadas conservadas
fuera de Git. Compilación sin advertencias; dos ensamblados nuevos con token
066190a23251f202. Ejecutable **Authenticode NotSigned**; sin paquetes/release,
push, instalación ni nuevas dependencias. SHA del NativeAOT y alcance exacto
en el changelog de esta tarea.

Pendientes operativos explícitos: Linux real, COM/hardware por instrumento,
ensayo de varios días con presupuestos/recursos medidos y firma de release.
La persistencia protegida/transaccional del anfitrión y su integración se
validan en ese anfitrión; la demostración usa únicamente memoria y sintéticos.

0.6.7, 2026-11-22: `Lis02Record` y `Hl7Segment` parten cada campo en repeticiones una sola vez y reutilizan el resultado; leer todas las repeticiones de un campo cuesta lo mismo que el campo. Veintidós paquetes 0.6.7 firmados con la clave de la distribución, compilados en Debug.

Incremento #205, 2026-11-02, 0.6.6: [inspección de pacientes y resultados](INSPECCION-DE-MENSAJES.md) en el detalle de Mensajes. Contrato opcional por plugin; nueve perfiles LIS02/HL7 con campos originales/decodificados, fuentes, desconocidos y contexto estructural independiente entre pacientes/muestras/mensajes. Sin importar pacientes, aceptar resultados o inferir demografía sin mapa. UC/UF y CFX conservan sus lectores propios. Evidencia final de pruebas y salidas reales en el changelog de este incremento.

Validación 0.6.6: 578 correctas/una omitida por traza privada, repetidas (13/12 s); Lang real una correcta (343 ms), incluyendo nuevas etiquetas y conservación del catálogo común; CTest repetido 2/2 (9,23/9,81 s). NativeAOT CLI/self-test y GUI MAUI autónoma/self-test de selección de Mensajes correctos, con auditoría de publicación. Fuente/paquetes desde `3ef9529f91d94850dbd7ebdad1e9c45941c127e2`; GUI `0.6.6+3ef9529f91d94850dbd7ebdad1e9c45941c127e2`. Veintidós paquetes/DLL propios con versión 0.6.6.0/token 066190a23251f202, NuGet sin firma/Authenticode NotSigned. Cinco CS8002 de MAUI oficial conservadas sin cambios de confianza.

Incremento #205, 2026-11-02, 0.6.5: [conocimiento por perfil](CONOCIMIENTO-POR-PERFIL.md) de todas las familias reales incluidas, con estado/canal/procedencia en SDK/CLI/Diagnostics/EDC. CS-2500 1.2.0 reconoce máscaras sin error ampliado y conserva R.3.11 y originales sin fabricar estadísticas. SNCS/SUIT y oportunidades documentadas no se confunden con implementación; sin red/dependencias/DB/permisos nuevos ni calibración física.

Conocimiento #205: 47 hechos en 13 perfiles reales (24 implementados, 11 documentados, 11 sin confirmar y una exclusión expresa), con texto/evidencia/source por ensamblado. Suite .NET final: 564 correctas/una omitida por traza privada; Lang real 1 correcta (161 ms), incluyendo seeds nuevos CFX/Ruby y SNCS. CTest repetido 2/2 (9,80/8,49 s). CLI NativeAOT/self-test y consulta JSON correctos; GUI MAUI autónoma/self-test y auditoría de referencias correctos. Se conservan las cinco advertencias CS8002 de MAUI oficial sin Strong Name y la falta de firma NuGet/Authenticode de release, sin cambios de confianza. Resultado del consumidor EDC y commits en el changelog del incremento.

Incremento #205, 2026-11-02, 0.6.4: [calibración ARCHITECT HL7](CALIBRACION-ARCHITECT.md), perfil 1.2.0. OUL/R24 se recibe como informe tipado con original/hash/contexto y éxito/fallo; INR/U06 consulta todos los estados de un módulo y INU/U05 conserva cada INV/ensayo/código. Lotes/identidades/ACK, catálogo/schema, observación y lector de calidad comunes; sin resultados de paciente ficticios ni comandos de ejecución física. ASI no publica capacidades de calibración. Sin dependencias/DB/permisos/timers nuevos. Validación final y distribución: changelog de este incremento; sin homologación física.

Verificación #205: suite .NET repetida, 546 correctas/una omitida por traza privada (13 s por pasada), CTest repetido 2/2 (7,54/7,52 s), CLI NativeAOT win-x64 y self-test correctos, incluyendo preparación de INR y roundtrip de informe/lote con metadata generada. EDC: 27 pruebas correctas (36 s). Paquetes propios 0.6.4: 22 DLL con versión 0.6.4.0/token 066190a23251f202; Authenticode NotSigned y paquetes NuGet sin firma de release. Un intento CTest dentro del sandbox falló al abrir sockets y terminó con SegFault; ambas corridas fuera del sandbox pasaron, sin cambios nativos ni de timers.

Entrega #416, 2026-11-01: contratos neutrales, especialización médica opcional y todos los perfiles incluidos integrados en 0.6.3 / PluginApi 3. Astm.Operations implementa catálogo validado/inmutable, selección exacta de versiones/capacidades, schemas, envelopes y ledger/snapshots; Astm.Abstractions conserva sólo contratos neutrales. Los modelos/host clínicos se trasladaron a Astm.Formats.Medical sin aliases.

MedicalOperationAdapters y MedicalOperationObservers comparten catálogo/datos/lifecycle entre ASTM, HL7, protocolos propietarios y contenido. Sesiones validan antes de preparar/enviar; MedicalExchangeProcessor y el adaptador EDC/ETL usan un host médico común. Se preservan restricciones por equipo y se informa Unknown cuando falta evidencia de una frontera, sin inventar control activo. EDC consume los 22 paquetes propios 0.6.3; LimsInstrumentMonitor publica snapshots y cierre.

Evidencia: solución .NET repetida, 509 correctas/una omitida por traza privada (19,12/15,61 s); CTest repetido sin fallos (10,18/13,07 s). Regresión adicional: ENQ inesperado después de un enlace establecido invalida toda cobertura previa; se usa el estado nullable del enlace, sin lista incompleta de códigos. Pruebas de contrato médico por perfil, correlación concurrente, encoding/paciente, ACK/ejecución, scopes y ETL multiformato. EDC LIMS: 26 correctas (44 s), incluidos cuatro perfiles con proyección de paciente sin mutar el origen; Puertos: 37 correctas (31 s). Presentación LIMS sin advertencias/errores (9,70 s). Una pasada intermedia falló en el caso de ajustes serie PortGate; pasó aislado (206 ms) y en las dos suites finales, sin modificar TLS/timeouts; causa del intermitente no confirmada. Distribución con Strong Name existente; Authenticode/firma NuGet de release pendientes, sin cambios de confianza. [Diseño y matriz](OPERACIONES-Y-CONTRATOS.md), [núcleo](OPERACIONES-NUCLEO.md), [observación](OPERACION-OBSERVADA.md).

#404 continúa resuelto; #408 conserva la validación del driver instalado y firma. No hay instalación de dispositivos ni homologación física en #416.

Entrega local final: paquetes propios 0.6.3 generados desde e71530f; EDC bab32c7243c8730ea43efe774cec8fe75cf23b65 integra contratos, proyección por perfil y 22 paquetes. DLL verificadas directamente desde cada paquete, versión 0.6.3.0/token 066190a23251f202, Authenticode NotSigned y NuGet sin firma. CLI NativeAOT/self-test, MAUI autónomo/self-test (15 perfiles) y auditoría de referencias correctos. Sin push ni instalación. Las limitaciones de firma/ensayo instalado continúan en #408.

## Historial de entregas

Incremento 2026-11-01, EDC #414: `AstmOperationObserver` incremental con `Current.OperationInProgress` nullable, `NoPendingOperations`, estado del enlace separado y evidencia sin payload clínico. Políticas opcionales por plugin; StandardAstmPlugin ofrece explícitamente un mensaje de resultados como operación. Queries/flujo desconocido no se liberan con resultados ajenos; pérdidas/corrupción exigen resincronización. Contratos y bibliotecas afectadas 0.4.0 en fuente, sin actualizar paquetes del host. [Uso y límites](OPERACION-OBSERVADA.md).

Evidencia #414: 25 pruebas nuevas; suite .NET repetida 449 correctas/una omitida (13 s), CTest repetido 855 + 33 sin fallos (7,71/7,69 s). Release con Strong Name obligatorio correcto, cinco DLL afectadas 0.4.0.0/token 066190a23251f202, Authenticode NotSigned pendiente de release. Sin publicación ni cambios de confianza.

Cierre posterior 2026-11-01: por instrucción humana explícita se resuelve EDC #404 con la implementación corregida ASTM c47e630 / EDC 657c2b85. EDC #408 sigue abierto con firma y validación instalada pendientes. La revocación del cierre original que figura debajo pertenece al historial anterior a esta aceptación.

Corrección 2026-11-01, EDC #404: agente/SDK fuente 0.5 y driver experimental 0.2. El observador declara protocolo/preparación/no_pending_operations; guarda opcional de 5000 ms elegida por el usuario, cancelación ante RX/TX y entrega al solicitante exacto después de desconectar sólo el VCOM. Se retiraron el intérprete LIS01 y los IOCTL propietarios del legacy. Disponibilidad posterior según semáforo. [Contrato y límites](COM-VIRTUAL.md). Firma y ensayo instalado/Glyms pendientes #408; el cierre previo de creación fue revocado. Las entradas anteriores conservan evidencia histórica, no describen el diseño vigente.

Evidencia de esta corrección: CTest repetido 855 + 33 verificaciones sin fallos (7,53/7,51 s); solución .NET repetida 424 correctas y una omitida (13 s), builds Release agente/driver e INF/catálogo correctos. Driver/catálogo propios NotSigned; ninguna instalación. [Detalle reproducible](COM-VIRTUAL.md#sdk-y-pruebas).

Incremento 2026-11-01, [EDC #404](https://github.com/kalyx-ar/EDC/issues/404): PortGate/SDK 0.4 agregan aviso de retiro, barrera RX/TX/generación y frontend COM virtual mediante driver propio Windows 10/11 x64. Driver e INF compilados/verificados y pruebas de protocolo/arbitraje; driver aún sin firma, instalación y prueba desde COM Win32/SerialPort. XP no lo ofrece por decisión humana; núcleo portable conservado, TTY/PTY POSIX no implementado. [Arquitectura, provisión y límites](COM-VIRTUAL.md). No se modificaron dispositivos ni confianza del host.

Corrección Alpha del 2026-10-27: nombre **ASTM** en carpeta/repositorio, proyectos y namespaces `Astm.*`, paquetes 0.3.0, ejecutables `astm-*`, metadatos, UI y consumidor EDC. Formatos e identificadores actuales sin compatibilidad con los nombres anteriores. [Alcance](RENOMBRADO-ASTM.md). La evidencia de entregas 0.2.0/0.1.0 siguiente es histórica.

Incremento 2026-10-27: puerto serie de prueba integrado en PortGate (`test://127.0.0.1`), sin instalar drivers. ASTM envía una orden construida por el plugin; el instrumento simulado comprueba muestra/pruebas y responde por PortGate. Escenarios con payloads de trazas locales, ACK/NAK, reintento, consultas y presupuestos del perfil. Diagnostics MAUI adapta COM/TCP/PortGate y ofrece acciones del plugin y **Probar PortGate**. [Detalle, evidencia y límites](PRUEBAS-SERIE.md). Versión de API/paquetes: 0.2.0; EDC consume Runtime/Transport/PortGate.Client mediante su composición de Infrastructure y conserva la custodia de trazas en Application.

Instantánea del 27 de octubre de 2026. Describe lo que existe y lo que se comprobó; no reemplaza a la propuesta ni a la matriz de [IMPLEMENTACION](IMPLEMENTACION.md).

Campos UF de 102 bytes (2026-10-26): 1.981 mensajes de estado/contadores decodificados por estructura, con siete registros de contador/nivel y campos iniciales separados. Las 34.371 lecturas con datos quedan relacionadas con campos de su mensaje: un 06 numérico no aparece como ACK ni un 04 como EOT. El puerto neutral `BinaryFields` conserva rangos, valores y explicaciones traducibles; no hay lógica Sysmex en la presentación. Resumen del bloque con valores y detalle completo sin abrir cada fragmento. Se retiró el reconocimiento especulativo de los 13 bytes como mensaje aislado. Disponibilidad de reactivos es una hipótesis respaldada por la evolución de contadores y referencias del fabricante; siguen pendientes asignación física, unidades y códigos operativos de estado. [Disposición, evidencia y límites](UF-CONTROL-Y-TIEMPOS.md#campos-del-tipo-2).

Salida de campos UF verificada: GUI MAUI autónoma/ReadyToRun y CLI NativeAOT `0.1.0+62aa329e5f755ad5b1c1fc084811c13b3e44aecc`. 391 pruebas .NET en dos pasadas finales, CTest repetido y 542 comprobaciones nativas; Lang real 1 correcta (258 ms). Self-test GUI correcto (7,77 s), NativeAOT y auditoría de dependencias correctos. Corpus: 2.193 mensajes/349 avisos UF binarios, UF ASTM 425/5.006, UC 501/2.251 y AMS 118/9.572, sin pérdida. 19 DLL propias con token de distribución, cinco CS8002 MAUI oficiales y Authenticode pendiente; notas/enlaces retirados ausentes en DLL propias y CLI. La primera pasada tuvo un fallo intermitente de identidad TLS; pasó aislado y en las dos suites finales, sin cambiar TLS ni timeouts. [Informe y límites en #205](https://github.com/kalyx-ar/EDC/issues/205#issuecomment-6419638927).

Entrega de normalización verificada (2026-10-26): GUI MAUI autónoma/ReadyToRun y CLI NativeAOT `0.1.0+33abd2486c15b3cc80e40114ba2f7c8a93219580`. Parser binario/hex neutral con layout declarativo, vocabulario ASTM y traducciones comunes en el SDK, extensiones específicas en plugins. 384 pruebas .NET y 542 comprobaciones nativas repetidas; Lang real 1 correcta (171 ms). Self-tests de ambas salidas y auditoría de dependencias correctos; GUI verifica expansión/contracción sin perder posición y grupos completos en borde de página. Corpus UF binario 2.193 mensajes/349 avisos, UF ASTM 425/5.006, UC 501/2.251 y AMS 118/9.572 sin pérdida. Cadenas de notas/enlaces retiradas comprobadas ausentes en DLL propias y CLI. 19 DLL propias con token de distribución; cinco CS8002 MAUI oficiales y Authenticode pendiente, sin dependencias nuevas. [Informe en #205](https://github.com/kalyx-ar/EDC/issues/205#issuecomment-6409576587).

UF binario y comunicación (2026-10-26): encuadre por longitud en la misma familia Sysmex, 2.193 mensajes completos que cubren los 500.444 bytes de 34.373 entradas. Se extraen 349 avisos técnicos por estructura: cierre, material de control/reactivo caducado, RBC alto y necesidades de mantenimiento; también se muestran los identificadores recibidos. No depende de nombres de archivo ni de una lista cerrada de frases. Trama agrupa bloques completos y sólo repeticiones consecutivas idénticas; las lecturas originales siguen como subfilas. Tiempos HH:mm:ss.fff en Trama/Comunicación, imágenes por referencia comunes a los perfiles y notas de desarrollo retiradas también del código compilado. Respuestas, operación total y proceso permanecen separados; las instrucciones no prueban ejecución. 8 familias, 14 perfiles, 8 vistas y SDK API 2. 384 pruebas .NET. [Evidencia y límites](UF-CONTROL-Y-TIEMPOS.md).

Ampliación de knowledge (2026-10-25): U-WAM incorpora 11 valores de investigación y 19 comentarios de revisión; XN-L, 49 indicadores IP y flags por contexto; CS-2500, los 68 códigos numéricos de evaluación de la tabla 19 y el ejemplo de reactivo insuficiente; QWALYS, tipos/soportes/estados y reacciones documentadas; ARCHITECT, tipos y flags con significado explícito. Valores interpretados traducibles por DisplayText, originales intactos y códigos de investigación/IP fuera de estadísticas numéricas. 326 pruebas .NET. [Cobertura y límites](DIAGNOSTICO-MANTENIMIENTO.md#tablas-de-conocimiento-ampliadas-2026-10-25).

Entrega knowledge verificada: GUI MAUI y CLI NativeAOT 0.1.0+daef5fbaa0fe1da325f87b2397fd87abe1d34720, self-tests correctos y auditoría de referencias correcta. 326 pruebas .NET y 542 comprobaciones nativas repetidas; Lang real: 1 prueba correcta (164 ms). Corpus: UF-5000 425/5.006 y AMS 118/9.572 mensajes/observaciones sin pérdida; UF-5000Control 34.373 entradas recuperadas, aún sin decodificador semántico. 19 DLL propias con token de distribución; cinco CS8002 MAUI oficiales sin Strong Name y Authenticode pendiente. [Informe en #205](https://github.com/kalyx-ar/EDC/issues/205#issuecomment-6405834890). Sin nuevas dependencias ni homologación física.

Incremento Calidad (2026-10-25): Tipo y Unidad independientes, Estado real en lugar de Señales/Una medición, estados mixtos con frecuencias y estados originales por subfila. Fallbacks legibles para todos los perfiles del catálogo, sin valores como /73.5 en el tipo; unidades compuestas vacías/repetidas normalizadas en presentación conservando el original. UF-5000 QC: R.4.2 sólo es formato si contiene un código documentado y O.4.3 identifica el material cuando O.3 está vacío (mapeo derivado de traza); R.3.5 sólo se interpreta como método para A/M. UC-3500: unidades separadas y explícitas cuando están definidas; concentración sin unidad transmitida indica No informada. 00CC muestra Error de solicitud (00CC). [Detalle](CALIDAD-DIAGNOSTICA.md#tipo-y-unidad-independientes-2026-10-25).

Entrega Calidad verificada: GUI MAUI y CLI NativeAOT 0.1.0+ba8b2f405480c05fa1671005029b791df4c97756, self-tests y auditoría de referencias correctos. 290 pruebas .NET y 542 comprobaciones nativas repetidas; Lang real: 1 prueba correcta (170 ms). Corpus: UF-5000 33 registros QC con material conservado y estado Normal; UC-3500 111 resultados 00CC interpretados; AMS 220 códigos 9902 con correspondencia 00CC. Sin inferir unidades de concentración, canales binarios ni homologación física. 19 DLL propias con token de distribución; cinco CS8002 MAUI conocidas y Authenticode pendiente. [Resultado en #205](https://github.com/kalyx-ar/EDC/issues/205#issuecomment-6405151002).

Incremento de interpretación semántica (2026-10-25): tabla K completa U-WAM en el plugin (38 códigos, incluido 0000; variantes UC-3500/UC-1000), tablas de tipos/formatos/origen y flags contextuales. 9902 muestra «Error de solicitud», con correspondencia 00CC en detalle. N muestra únicamente «Normal» y no cuenta como alarma; IF muestra «Imagen» en tipo/resultado, sin estadísticas numéricas ni apertura de referencias. Mensajes conservan identificación/muestra/solicitud, omiten H/L en el resumen, explican consultas por muestra y añaden «Con error» sólo a los mensajes afectados. 271 pruebas .NET y 542 verificaciones nativas; evidencia de la salida final en el changelog de este incremento. [Conocimiento y límites](DIAGNOSTICO-MANTENIMIENTO.md#conocimiento-y-resúmenes-semánticos-2026-10-25).

UF binario: conserva la corrección de 315 lecturas perdidas por decoración entre líneas: 34.373 entradas (34.371 lecturas y 2 eventos), 500.444 bytes y 399.939 NUL, sin diferencias con contadores. Las 34.058 entradas anteriores eran extracción parcial. El encuadre completo ya está reconstruido: 1.981 mensajes tipo 2, 105 tipo 6, 105 tipo 11 y 2 tipo 12. Los patrones de 13 bytes están dentro de los payloads tipo 2 y no se duplican como mensajes independientes. P-15 conserva la semántica de campos numéricos y restantes, integridad, roles físicos y límites de operaciones. El otro log del mismo UF-5000 contiene resultados ASTM (425 mensajes/5.006 observaciones).

Entrega semántica verificada: GUI MAUI y CLI NativeAOT 0.1.0+4df462fc2266a7b25d83306ab614221621c6cfa3, self-tests correctos y auditoría de referencias GUI correcta. 271 pruebas .NET y 542 verificaciones nativas repetidas; Lang real: 1 prueba correcta (159 ms) de Normal/Imagen/9902. Corpus AMS: sus 220 registros 9902 se identifican con correspondencia 00CC; se conservan 118 mensajes/9.572 observaciones. 19 DLL propias con token de distribución y cinco advertencias CS8002 MAUI conocidas; Authenticode pendiente. [Resultado en #205](https://github.com/kalyx-ar/EDC/issues/205#issuecomment-6404375177). Sin nuevas dependencias ni homologación física.

## Implementado

Ajuste de presentación (2026-10-25): hallazgos genéricos UC-3500 abreviados a «Error relacionado con las tiras reactivas», «Error de análisis» y «Error del sistema óptico»; código y referencia permanecen en detalle.

Revisión UF-5000 (2026-10-25): reanálisis de casos antes marcados como incompatibles y reconocimiento de cabeceras partidas por lecturas, sin mezclar RX/TX. Firmas de cabecera en cada plugin mediante IInstrumentHeaderProbe: U-WAM y modelos documentados UF/UC/UD, XN-350/450/550, CS-2500, ASI y CDRuby; sin inferir modelos desde comentarios o nombres. Se mantienen 8 familias/13 perfiles. Lote ausente «-», RAW «Original». [Cobertura y límites por modelo](DIAGNOSTICO-MANTENIMIENTO.md#revisión-de-detección-y-modelos-2026-10-25).

| Pieza | Ubicación | Comprobación |
|---|---|---|
| Contratos neutrales (canal, modelo canónico, `ILabWorkflowHost`, traza, segmentos puros) | `src/Astm.Abstractions` | Compila sin advertencias (`TreatWarningsAsErrors`) |
| Capa baja CLSI LIS01-A2: máquina de estados activa y observador pasivo | `src/Astm.Protocol.Lis01` | Frames, checksum (vector de traza real), ETB, retransmisión, contención, timeouts, interrupción, división del stream; observación de NAK, retransmisión y alteración por el registrador |
| Codec CLSI LIS02-A2 | `src/Astm.Protocol.Lis02` | Delimitadores declarados, escapes, builder, orden de registros |
| Mensajes completos P-01 | `AstmMessageProcessor`, `WholeMessageInstrumentSession` | Bytes/Stream del anfitrión, sin watcher; IDs estables por recepción y límites/EOF |
| HL7 v2.5.1 / ARCHITECT | `Astm.Protocol.Hl7v2`, `Hl7MessageProcessor`, `Hl7InstrumentSession`, `ArchitectHl7Plugin` | OUL/R22, ZOS, OML/ORL, ACK original, MLLP fragmentado y correlación; sólo pruebas sintéticas |
| LAW LAB-27 parcial | `LawQueryMessages` | WOS por contenedor y RSP/K11; no actor LAW/AWOS completo |
| Custodia de trazas | `ITraceSink.EnsureReady`, `InstrumentCommunicationHost` | Comprobación anterior a la fábrica/canal, fallos propagados; persistencia/UI del anfitrión |
| Framing MLLP | `src/Astm.Protocol.Mllp` | Bloques partidos, ruido, desbordamiento |
| SDK de plugins: perfil declarativo, dialecto LIS02-A2 estándar, adaptador regex de logs | `src/Astm.Plugins` | Usado por los plugins Architect, U-WAM y legacy (pruebas) |
| Runtime de sesión ASTM | `src/Astm.Runtime` | Sesión completa con simulador: resultados, consulta con presupuesto, respuesta negativa, descarga de órdenes, reproducción de traza |
| Transporte sobre `Stream` (decisión 2026-10-26): sesiones ASTM/HL7/mensajes completos reciben el transporte abierto por el anfitrión; `TransportKnowledge` en perfiles con evidencia (ARCHITECT, QWALYS, CS-2500, XN-L, U-WAM) | `src/Astm.Abstractions/Transport`, `Astm.Runtime/Sessions` | Ver [TRANSPORTE](TRANSPORTE.md) |
| `Astm.Transport` (opcional) | `src/Astm.Transport` | COM local con `System.IO.Ports` (mapeo probado sin hardware), TCP/TLS cliente y servidor, enrutador; `ReplayStream` en `Astm.Tracing` |
| `Astm.Transport.PortGate` | `src/Astm.Transport.PortGate` | Adapta los parámetros y la apertura del puerto. El SDK de Link, administración y tenencia se mantiene en [PortGate](https://github.com/kalyx-ar/PortGate). |
| Trazas neutrales: real y teórica por el mismo método, pila de eventos, métricas, comparación, anonimizador | `src/Astm.Tracing`, CLI `astm-trace` | Pruebas sintéticas y trazas reales locales (ver abajo) |
| Plugin Abbott ARCHITECT (ASI RS-232) | `src/Instruments/Astm.Plugin.Abbott.Architect` | Mensajes sintéticos según el manual 91407-108 y trazas reales locales |
| Plugin Sysmex U-WAM (LIS2-A2 / E1381-02) y adaptador del monitor de puertos de Sysmex | `src/Instruments/Astm.Plugin.Sysmex.Urinalysis` | Mensajes sintéticos según R315168 rev. 22 y trazas reales locales |
| Plugin Abbott CELL-DYN Ruby (LIS2-A, derivado de trazas) | `src/Instruments/Astm.Plugin.Abbott.CellDynRuby` | Mensajes sintéticos con la estructura de las trazas y trazas reales locales |
| Plugin de pruebas legacy (sólo adaptador de log, fuera del motor neutral) | `src/Instruments/Astm.Plugin.Legacy.Testing` | Log sintético y logs reales locales |
| Analizador ASTM sintético rígido y aleatorizado (sólo pruebas) | `src/Instruments/Astm.Plugin.Testing.Synthetic` | Circuito host ↔ sesión ↔ PortGate (COM de prueba) ↔ analizador con libro de resultados; 10 pruebas, `astm-trace simulate` y panel **Analizador simulado** en Diagnostics, ver [PRUEBAS-SERIE](PRUEBAS-SERIE.md#instrumento-simulado-rígido-y-aleatorizado) |
| Bio-Rad CFX Maestro, CSV/RDML 1.0/1.1 | `src/Instruments/Astm.Plugin.BioRad.Cfx` | Exportaciones sintéticas; referencias/exclusiones/Cq original, sin control directo ni homologación de modelos |
| Sysmex XN-L y CS-2500 | `src/Instruments/Astm.Plugin.Sysmex.XnL`, `Astm.Plugin.Sysmex.Cs2500` | Perfiles de recepción según manual; componentes de prueba/muestra y estados crudos; consultas/órdenes sin implementar |
| DIAGAST QWALYS 3 | `src/Instruments/Astm.Plugin.Diagast.Qwalys` | Recepción ASCII, reacción R.4.7, comentarios C.3, soporte/estados preservados; sin homologación en equipo |
| Diagnóstico MAUI Windows independiente | `src/Astm.Diagnostics.Maui`, `Astm.Diagnostics.Core` | 8 equipos/familias y 13 perfiles técnicos, texto seleccionable en etiquetas/celdas, interpretación/grupos predeterminados, detección de logs/exportaciones, TCP/SerialTunnel y host de mantenimiento; journal DPAPI del usuario, custodia durable y reanálisis; ventana/handler, runtime privado y DPAPI comprobados por self-test |
| UC-3500 serial propio | `Astm.Plugin.Sysmex.Urinalysis`, puerto `IInstrumentTracePlugin` | Reconstrucción pasiva RQ02/CM00/ER, resultados, BCC/SUM/SUM2/NONE, controles y correlación. Captura sin envío; no host activo. 501 mensajes/2.251 observaciones en captura local, sin falsa interpretación ASTM. Ver [UC3500-PROTOCOLO](UC3500-PROTOCOLO.md) |
| PortGate, agente C++17 con TLS (Mbed TLS 4.1.1) | [PortGate.Server](https://github.com/kalyx-ar/PortGate/tree/main/src/PortGate.Server) | 639 verificaciones nativas (CBOR, Link v1, árbitro con tope de tenencia/cuarentena/cierre, configuración CBOR, estado DPAPI, registro de eventos con rotación, administración, cesión, rechazo de kill switch en plano, PSK de instalación); pruebas cruzadas .NET: mTLS, administración restringida por certificado, kill switch/impugnación/cierre y reapertura |
| Administración remota de PortGate (P-16) | `PortGate/src/PortGate.Server/core/src/supervisor.cpp`, `spec/admin-v1.md`, `PortGate/src/PortGate.Client` | Estado protegido sin historial de configuración, arranque con la última configuración, endpoint TLS/plano en un puerto, certificado autogenerado, SetTls sólo por TLS, PSK, ListDevices (SetupAPI), servicio Windows y unidad systemd. `service install` no se ejecutó en esta sesión (requiere elevación); POSIX sin compilar; cambios de dispositivo en caliente y modo iniciado por el agente (salientes con rol asignado por el servidor, TLS con fijación mutua o PSK) probados |
| Especificación PortGate Link v1 y vectores | `spec/link-v1.md`, `conformance/link-v1/vectors.txt` | Iguales en C++ y .NET |
| Datos QC/calibración y consulta | `AnalyticalQualityContext`, `IQualityDataSource`, `ObservationQualityDataSource`, `IQualityResourceContent` | Lote/material/módulo, INV/ZCL, estadísticas/curva CSV CFX y referencias S.7 U-WAM con custodia del lote completo. Sin reglas QC, descarga de archivos ni informe R24. Ver [CALIDAD-Y-CALIBRACION](CALIDAD-Y-CALIBRACION.md) |
| Firma Strong Name con la SNK de la distribución | `Directory.Build.targets` | Mismo token que EDC (`066190a23251f202`); la clave no está en el repositorio |

Pruebas de esta entrega: dotnet test Astm.slnx -c Release --no-restore -p:AstmRequireStrongName=true → 251 correctas, 0 omitidas; ctest → 542 verificaciones, 0 fallos (~0,25 s). Incluye 7 contra el agente compilado, 5 por TLS. Los 20 casos nuevos cubren firmas por modelo, todas las divisiones de la cabecera UF-5000 en ambas direcciones, reanálisis sin mutar evidencia, rechazo de tramas y falsos indicios/ambigüedad. Prueba opcional del Lang real y self-tests de salida: evidencia final en el changelog de esta revisión. Se mantienen visibles cinco advertencias CS8002 de MAUI oficiales sin Strong Name; ensamblados propios firmados, Authenticode pendiente. Sin homologación física.

Salida final de esta revisión: GUI MAUI y CLI NativeAOT 0.1.0+a9ee096d587340c9a6947730a299ce7e72784bc1. Ambas suites repetidas; self-test MAUI PASS/salida 0 (ventana, runtime privado, DPAPI, siete vistas y lote ausente), self-test NativeAOT y auditoría de referencias GUI correctos. Corpus local verificado desde NativeAOT: UF-5000 425/5.006, UC-3500 501/2.251 y U-WAM AMS 118/9.572 mensajes/observaciones. 19 DLL propias con token 066190A23251F202; Authenticode pendiente. No se repitió el test opcional contra Lang real: no cambió su adaptador; sí se comprobó el seed español de las etiquetas modificadas. El usuario autorizó publicar el informe y se envió el 2026-10-25 a [#205](https://github.com/kalyx-ar/EDC/issues/205#issuecomment-6402918370), resolviendo el bloqueo previo de revisión automática. El alcance previo ya estaba registrado en #205 antes de editar.

La intermitencia TLS de Certificate_must_identify_the_declared_controller permanece pendiente. En el incremento UC-3500 también falló una vez Fragmented_MLLP_and_coalesced_blocks_are_acknowledged_individually; pasó aislada en 122 ms y en las corridas finales completas. No se alteraron protocolos existentes ni timeouts para obtener un resultado correcto. Repertorio y límites: [DIAGNOSTICO-MANTENIMIENTO](DIAGNOSTICO-MANTENIMIENTO.md).

Calidad: resumen por material/lote, prueba y tipo/unidad, con mínimo, mediana/resultado compacto, máximo, DE, total de mediciones comunicadas y columna Sin medir; cruces ordinales y límites semicuantitativos con comparadores conservados, distribución completa en detalle, posibles atípicos/alarmas resaltados y originales en subfilas. El detalle separa el conteo numérico usado para estadística del total comunicado. U-WAM único con interpretación automática y opción manual; plugin de familia con conocimiento por contexto. Ver [CALIDAD-DIAGNOSTICA](CALIDAD-DIAGNOSTICA.md).

## Verificación con datos reales (sólo local)

Las trazas reales no salen de `Documentacion/trazas_externas/` (ignorada). Resultados agregados, sin identificadores:

| Fuente | Resultado |
|---|---|
| Sysmex, puerto AMS → LIS (monitor de Sysmex, nivel cable) | 118 transmisiones, 9.572 resultados interpretados por el dialecto U-WAM; 2.064 frames con checksum distinto en el log y aceptados por el LIS: el monitor escribe como espacio el byte 0xB5 (µ de las unidades), confirmado al recalcular el checksum |
| Sysmex, puerto 2 AMS ↔ LIS | 124 consultas, 117 respondidas (latencia p50 252 ms, máx. 1,1 s) y 7 sin respuesta; 5 ENQ de más en cada puerto (reintentos de establecimiento), coherentes con los `Communication time-out` del log de Sysmex |
| Sysmex UF-5000 ↔ U-WAM (log de registros, sin frames) | 425 mensajes, 5.006 resultados y 155 consultas; la traza teórica reconstruye el cable completo (7.354 frames) |
| Real vs teórica (mismo método) | Mensajes idénticos en todos los casos; la comparación aísla lo que hizo el enlace real (reintentos, frames alterados, tiempos de reacción del LIS) |
| Exportaciones ARCHITECT (`Importar/`) | 1.071 resultados; 309 avisos de archivos de control sin registro P |
| Log legacy I1000 (adaptador del plugin de pruebas) | 837 mensajes recibidos, 4.753 resultados, 648 consultas, 1 sin respuesta |
| CELL-DYN Ruby (log legacy, plugin `abbott.celldyn-ruby`) | 7.492 transmisiones con mensajes completos en un frame y sondeos vacíos; 10.962 resultados, 336 alarmas, 2.361 consultas (1.989 `^ALL`), 1.309 respondidas (p50 120 ms) y 18 sin respuesta; los 1.316 mensajes del host legacy fueron rechazados por el equipo (`Parsing Error^RecordID`) |
| Anonimización de las trazas Sysmex y del sistema legacy | 0 hallazgos residuales; ningún nombre real de los registros P en la salida; interpretación idéntica antes y después |

## Diferencias con la propuesta

- Formato de traza v1: JSON Lines (`astm-trace/1`). La aplicación orquestante posee la persistencia; cualquier captura durable del agente requiere custodia cifrada y alcance propio.
- PortGate implementa (2026-10-26, P-09) el rol de conexión invertido, observadores con derecho explícito (tráfico sólo en puertos compartidos; en exclusivos, semáforo y estado; cola por conexión para no afectar al dueño, 2026-10-27) y captura sellada AES-256-GCM con clave del anfitrión, borrado por custodia y huecos explícitos; anuncia `traceCapture = 2` sólo en puertos con captura. Falta la custodia en EDC/SQLCipher (P-13).
- Los bytes recibidos sin dueño se cuentan y se informan en `Granted`; no se entregan.
- TLS del agente con Mbed TLS 4.1.1: servidor TLS 1.2/1.3 con certificado de cliente obligatorio por defecto. El rol de cliente TLS del agente (conexión saliente) no está implementado.
- Catálogo integrado compartido por `astm-trace` y la GUI; la carga/admisión de DLL en caliente corresponde sólo a EDC (decisión 2026-10-25). CFX se analiza desde GUI/API, no con los comandos ASTM de la CLI.

## Pendiente

Detalle, alcance y criterios de aceptación de cada pendiente: [CONTINUACION](CONTINUACION.md).

| Tema | Bloqueo |
|---|---|
| Build Windows XP | Toolset `v141_xp` y prueba en XP real; el código ya prevé la entropía propia (`-DPORTGATE_WINDOWS_XP=ON`) |
| Build Linux / Raspberry | Distro WSL o equipo Linux; adaptador POSIX escrito, no compilado |
| ESP32 | Sin escribir; requiere ESP-IDF y hardware |
| COM local con hardware real | `Astm.Transport` implementado; falta probar con un adaptador físico |
| HL7 / LAW restante | Actor AWOS/LAB-28/LAB-29 y conformidad; R24/estado/inventario del fabricante, traza/anonimización HL7; ver P-02 |
| Manual del CELL-DYN Ruby | El plugin se apoya en trazas; confirmar timers, encuadre del host y respuesta negativa |
| Outbox durable del runtime | Sin implementar |
| Carga dinámica ASTM | Retirada 2026-10-25: sólo EDC carga en caliente; catálogo compilado en ASTM/Diagnostics |

## Decisiones registradas

- **Licencia:** libre uso, según el responsable del proyecto. No hay archivo de licencia formal.
- **Firma:** Strong Name con la misma SNK que EDC; Authenticode en el release.
- **Valores de interfaz:** los fija la documentación de cada marca o serie de equipos, en el perfil del plugin y con su cita.
- **Trazas:** ASTM genérico es neutral. Reconstruye trazas reales y teóricas a partir de contenido puro, y los plugins aportan adaptadores de log de su serie de equipos. El código del sistema legacy vive sólo en un plugin de pruebas; un plugin de integración con el sistema legacy sería un trabajo aparte.
- **Architect:** se envía el sexo del paciente (`SexPolicy.AlwaysUnknown` reproduce el comportamiento legacy); el tipo de resultado F/P/I va en `ResultKind`; página de códigos MS-DOS 850.
- **xUnit 2.9.3** sólo en pruebas, misma versión que EDC.
- **Mbed TLS 4.1 LTS** aprobado para el agente; se usa el parche 4.1.1 ([DEPENDENCIAS](DEPENDENCIAS.md)).
- **UC-3500:** cubierto por R315168. El analizador químico informa al LIS a través de U-WAM en el mismo ASTM (parámetros `C-*`, `C-Error Code` con el apéndice K, límite de 8 s); `UC-3500.txt` es el enlace interno U-WAM↔UC-3500, que el LIS no ve.

## Ampliación humana del 2026-10-24

P-01 y la independencia de LIS01 se entregan mediante mensajes completos. Las trazas pertenecen a la aplicación orquestante; para EDC, Application debe hospedar SQLCipher estándar antes de conectar y la futura UI ofrecerá diagnóstico autorizado, sin fallback plano de datos sensibles. No se implementó esa UI/almacén EDC en la biblioteca neutral. No se agrega spool de disco a SerialTunnel; la captura remota requiere diseño específico. Fuentes, autorización, casos y límites: [MENSAJES-TRAZAS-HL7](MENSAJES-TRAZAS-HL7.md).

## Corrección de GUI y distribución del 2026-10-25

MAUI reemplaza WPF por pedido humano. La publicación anterior fallaba por una referencia faltante al plugin previo al renombrado legacy, con .NET instalado. Ahora se publica en directorio limpio y se valida dependencia/arranque antes de promoverlo. `astm-trace` se compiló y ejecutó con NativeAOT; la GUI MAUI Windows .NET 10 usa self-contained/ReadyToRun. Alcance, advertencias y límites en [MAUI-Y-NATIVEAOT](MAUI-Y-NATIVEAOT.md).

## Usabilidad de Diagnostics (2026-10-25)

Interpretación activable y predeterminada, grupos con contador/subfilas completos, tabla alineada a la izquierda y anchos automáticos al contenido/ventana, controles contrastados y casillas compactas; hexadecimal disponible en el detalle. Lista única de equipos con configuraciones internas (U-WAM comparte intérprete y sólo difiere en presupuesto de consulta). Detección por contenido y orientación Sysmex: UF-5000 vuelve a 5.006 observaciones; UC-3500 dispone ahora de intérprete serial propio, sin pasar por ASTM; ver [UC3500-PROTOCOLO](UC3500-PROTOCOLO.md). Paquete con 3 carpetas de idioma y 4 MUI nativos, sin borrar PRI/DLL. Seeds español neutral y adaptador Lang condicional (compilación + 1 prueba del Lang real con conexión sintética), sin dependencia EDC en la publicación estándar. Se mantiene el límite de inspección visual tras Esc del usuario. Detalles en [USABILIDAD-DIAGNOSTICS](USABILIDAD-DIAGNOSTICS.md).
