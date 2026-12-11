# ASTM

Librerías de integración de instrumentos de laboratorio e industriales. Cada perfil interpreta el protocolo o formato de un instrumento. El anfitrión elige el transporte, custodia los datos y decide cómo usar el resultado. ASTM se puede usar desde EDC, un LIS/LIMS u otra aplicación.

| Área | Qué ofrece |
|---|---|
| [Núcleo compartido](Documentacion/README.md#n%C3%BAcleo-compartido) | Contratos de operación, diagnóstico, trazas y transporte por `Stream` o contenido completo entregado por el anfitrión. |
| [Laboratorio clínico](Documentacion/clinica/README.md) | CLSI LIS01/LIS02, HL7 v2 sobre MLLP y los perfiles de Abbott, Bio-Rad, DIAGAST y Sysmex. |
| [Instrumentación industrial](Documentacion/industrial/README.md) | Pesaje, caudal, punto de rocío, medición eléctrica y perfiles de laboratorio y obra para fuerza, viscosidad, espesor, adherencia, dureza, dimensiones, temperatura, humedad por secado, rebote en concreto y brillo. |
| [PortGate](https://github.com/kalyx-ar/PortGate/blob/main/spec/link-v1.md) | Agente de comunicación serie/TCP con arbitraje. `PortGate.Client` y COM directo son opciones de transporte para el anfitrión. El enlace usa TLS y, si el agente la ofrece, la capa postcuántica ML-KEM-768 (política `PostQuantum`: `Prefer`, `Require` u `Off`; la protección negociada es `Plain`, `Classic` o `Hybrid`). [Detalle](Documentacion/TRANSPORTE.md#capa-postcuántica-de-portgate) |

## Instrumentos implementados por industria

El catálogo de fuentes incluye **42 familias**, 9 clínicas y 33 industriales. Cada familia se cuenta una vez en su sector principal. El recuento agrupa sus variantes de modelo e interfaz e incluye equipos integrados mediante el software del fabricante. La solución reúne 7 bibliotecas clínicas y 24 industriales. [Proyectos de la solución](Astm.slnx)

Clínica está en pruebas reales. El catálogo clínico indica la evidencia por equipo. Los perfiles industriales tienen pruebas de software y su validación física sigue pendiente. [Matriz clínica](Documentacion/clinica/README.md#equipos-implementados-y-pruebas-reales) · [Matriz industrial](Documentacion/industrial/README.md#qué-se-puede-integrar)

### Laboratorio clínico · 9 familias

- **Abbott ARCHITECT** — química clínica e inmunoensayos.
- **Abbott CELL-DYN Ruby** — hematología.
- **Bio-Rad CFX** — resultados de PCR en tiempo real mediante CFX Maestro.
- **DIAGAST QWALYS 3** — inmunohematología.
- **Sysmex CS-2500** — coagulación.
- **Sysmex XN-L** — hematología.
- **Sysmex UF** — sedimento urinario mediante U-WAM.
- **Sysmex UC** — química urinaria mediante U-WAM, con lectura serie directa para UC-3500.
- **Sysmex UD-10** — identificación de la celda en resultados de uroanálisis mediante U-WAM.

[Seguimiento de laboratorio clínico #1](https://github.com/kalyx-ar/ASTM/issues/1)

### Agroalimentos y Bromatología · 4 familias

- [AQUALAB 4TE, LITE y TDL](Documentacion/industrial/perfil-aqualab.md) — actividad de agua y temperatura de muestra.
- [Vaisala PR-33-AC](Documentacion/industrial/perfil-vaisala-pr33.md) — refractometría sanitaria.
- [DICKEY-john GAC 2500 INTL/C](Documentacion/industrial/perfil-gac-2500.md) — humedad, temperatura y peso hectolítrico de granos por RS‑232, con mapa de columnas de la instalación.
- [Minolta CR-300 y CR-310 con DP-301](Documentacion/industrial/perfil-minolta-cr300.md) — color CIELAB en control de alimentos.

[Mediciones para Bromatología](Documentacion/industrial/README.md#mediciones-para-bromatología) · [Seguimiento de Agroalimentos y Bromatología #26](https://github.com/kalyx-ar/ASTM/issues/26)

### Calidad de agua y efluentes · 3 familias

- [YSI EXO con adaptador 599825](Documentacion/industrial/perfil-ysi-exo.md) — pH, conductividad, turbidez y otros parámetros según las sondas instaladas.
- [Hanna HI98190 y HI98191](Documentacion/industrial/perfil-hanna-hi9819x.md) — pH, mV del electrodo y temperatura por USB.
- [Atlas Scientific EZO-pH y EZO-DO](Documentacion/industrial/perfil-atlas-ezo.md) — pH y oxígeno disuelto por UART.

[Seguimiento de calidad de agua y efluentes #27](https://github.com/kalyx-ar/ASTM/issues/27)

### Hidrocarburos y gases de proceso · 5 familias

- [Anton Paar DMA](Documentacion/industrial/perfil-ap-connect.md) — densidad mediante AP Connect.
- [Emerson FloBoss S600+](Documentacion/industrial/perfil-floboss.md) — lectura de puntos del computador de flujo.
- [Endress+Hauser Promass 300 y 500](Documentacion/industrial/perfil-promass.md) — caudal, densidad y temperatura.
- [Vaisala DMT152](Documentacion/industrial/perfil-vaisala-dmt152.md) — punto de rocío y humedad en gases.
- [DeFelsko PosiTector UTG](Documentacion/industrial/perfil-defelsko-posi.md) — espesor de pared en tuberías y tanques.

[Seguimiento de hidrocarburos y gases de proceso #2](https://github.com/kalyx-ar/ASTM/issues/2)

### Construcción, concreto y asfalto · 3 familias

- [Proceq Digi-Schmidt 2000](Documentacion/industrial/perfil-proceq-digi-schmidt.md) — rebote en concreto.
- [DeFelsko PosiTest AT-A](Documentacion/industrial/perfil-defelsko-posi.md) — adherencia por arrancamiento.
- [Brookfield DV-II+Pro](Documentacion/industrial/perfil-brookfield-dvii-pro.md) — viscosidad.

[Seguimiento de construcción, concreto y asfalto #3](https://github.com/kalyx-ar/ASTM/issues/3)

### Metales, superficies y recubrimientos · 8 familias

- [DeFelsko PosiTector 6000](Documentacion/industrial/perfil-defelsko-posi.md) — espesor de recubrimientos sobre metal.
- [DeFelsko PosiTector 200](Documentacion/industrial/perfil-defelsko-posi.md) — espesor de recubrimientos en sustratos como concreto y plástico.
- [DeFelsko PosiTector SPG](Documentacion/industrial/perfil-defelsko-posi.md) — perfil de superficie.
- [DeFelsko PosiTector RTR H](Documentacion/industrial/perfil-defelsko-posi.md) — perfil de superficie con cinta réplica.
- [DeFelsko PosiTector DPM](Documentacion/industrial/perfil-defelsko-posi.md) — condiciones ambientales durante el pintado.
- [DeFelsko PosiTector SST](Documentacion/industrial/perfil-defelsko-posi.md) — sales solubles en superficies.
- [DeFelsko PosiTector PC](Documentacion/industrial/perfil-defelsko-posi.md) — espesor curado previsto de recubrimiento en polvo.
- [Zehntner ZOL 1150](Documentacion/industrial/perfil-zehntner-zol-1150.md) — brillo en línea.

[Seguimiento de metales, superficies y recubrimientos #4](https://github.com/kalyx-ar/ASTM/issues/4)

### Papel, plásticos y envases · 5 familias

- [Mitutoyo LITEMATIC VL-50-B y VL-50S-B](Documentacion/industrial/perfil-mitutoyo-litematic.md) — dimensiones y espesor.
- [Mark-10 Serie 5, incluido M5-2-COF](Documentacion/industrial/perfil-mark10-serie5.md) — fuerza y, en la variante COF, fricción.
- [Mark-10 TT01](Documentacion/industrial/perfil-mark10-tt01.md) — par de apertura y cierre.
- [DeFelsko PosiTector SHD](Documentacion/industrial/perfil-defelsko-posi.md) — dureza Shore.
- [Instron con Bluehill Universal](Documentacion/industrial/perfil-bluehill.md) — resultados de ensayos mecánicos por probeta.

[Seguimiento de papel, plásticos y envases #5](https://github.com/kalyx-ar/ASTM/issues/5)

### Laboratorio industrial y metrología · 5 familias

- [METTLER TOLEDO XPR y XPR Essential](Documentacion/industrial/perfil-mt-sics.md) — peso neto estable.
- [Keysight Truevolt 34461A](Documentacion/industrial/perfil-keysight-truevolt.md) — tensión y resistencia eléctrica.
- [Fluke 1523 y 1524](Documentacion/industrial/perfil-fluke-1523-1524.md) — temperatura de referencia.
- [KERN DAB 100-3](Documentacion/industrial/perfil-kern-dab-100-3.md) — humedad por secado.
- [Rotronic HF5A](Documentacion/industrial/perfil-rotronic-hf5a.md) — humedad relativa, temperatura y punto de rocío.

[Seguimiento de laboratorio industrial y metrología #6](https://github.com/kalyx-ar/ASTM/issues/6)

## Código y pruebas

[Astm.slnx](Astm.slnx) agrupa las bibliotecas compartidas y los perfiles clínicos e industriales. Las bibliotecas están en [src](src/) y los plugins en [src/Instruments](src/Instruments/). El SDK y el agente se desarrollan en [PortGate](https://github.com/kalyx-ar/PortGate). ASTM fija la revisión que usa en `external/PortGate`.

Desde una copia existente, inicializá la dependencia con `git submodule update --init --recursive`. Para clonar desde cero, usá `git clone --recurse-submodules https://github.com/kalyx-ar/ASTM.git`. Las [notas de la beta](Documentacion/versiones/0.8.0-beta.1.md) detallan la migración.

Todo lo compilado queda bajo `.build/`: `bin/` y `obj/` por proyecto y `package/` para los paquetes. PortGate usa su propio `.build/` dentro de `external/PortGate`, con el agente nativo en `.build/native/{plataforma}`. Para mover la salida, pasá `-p:AstmBuildRoot=<ruta>`; EDC la ubica en `EDC/.build/{perfil}/ASTM`.

Para probar los perfiles industriales con archivos y flujos simulados:

```powershell
dotnet test tests/Astm.Tests/Astm.Tests.csproj --filter FullyQualifiedName~Astm.Tests.Industrial
```

Consultá el [índice de documentación](Documentacion/README.md) para alojar el motor, operar el servicio o usar Diagnostics. El [estado](Documentacion/ESTADO.md) distingue la evidencia de pruebas y la validación en equipos. Las instrucciones de contribución y custodia de archivos están en [AGENTS.md](AGENTS.md) y [Datos de prueba](Documentacion/DATOS-DE-PRUEBA.md).
