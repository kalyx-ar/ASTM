# ASTM

Librerías de integración de instrumentos de laboratorio e industriales. Cada perfil interpreta el protocolo o formato de un instrumento. El anfitrión elige el transporte, custodia los datos y decide cómo usar el resultado. ASTM se puede usar desde EDC, un LIS/LIMS u otra aplicación.

| Área | Qué ofrece |
|---|---|
| [Núcleo compartido](Documentacion/README.md#n%C3%BAcleo-compartido) | Contratos de operación, diagnóstico, trazas y transporte por `Stream` o contenido completo entregado por el anfitrión. |
| [Laboratorio clínico](Documentacion/clinica/README.md) | CLSI LIS01/LIS02, HL7 v2 sobre MLLP y los perfiles de Abbott, Bio-Rad, DIAGAST y Sysmex. |
| [Instrumentación industrial](Documentacion/industrial/README.md) | Pesaje, caudal, punto de rocío, medición eléctrica y perfiles de laboratorio y obra para fuerza, viscosidad, espesor, adherencia, dureza, dimensiones, temperatura, humedad por secado, rebote en concreto y brillo. |
| [PortGate](spec/link-v1.md) | Agente de comunicación serie/TCP con arbitraje. `PortGate.Client` y COM directo son opciones de transporte para el anfitrión. |

## Instrumentos implementados por industria

El código de `0.8.0-preview.3` incluye **38 familias de instrumentos con integración implementada**, **9 clínicas y 29 industriales**. Cada familia se cuenta una vez en su sector principal. Los modelos que comparten una integración se agrupan, al igual que las distintas interfaces de un mismo equipo. El total incluye equipos integrados mediante su software de fabricante. La [solución](dotnet/Astm.slnx) reúne estas integraciones en 7 bibliotecas clínicas y 20 industriales.

| Sector principal | Familias | Equipos incluidos | Seguimiento |
|---|---:|---|---|
| [Laboratorio clínico](Documentacion/clinica/README.md) | 9 | Abbott ARCHITECT y CELL-DYN Ruby, Bio-Rad CFX, DIAGAST QWALYS 3, Sysmex CS-2500, XN-L y las líneas UF, UC y UD-10 de uroanálisis. | [#1](https://github.com/kalyx-ar/ASTM/issues/1) |
| [Agroalimentos y Bromatología](Documentacion/industrial/README.md#mediciones-para-bromatología) | 2 | AQUALAB 4TE/LITE/TDL (actividad de agua) y Vaisala PR-33-AC (refractometría sanitaria). | [#26](https://github.com/kalyx-ar/ASTM/issues/26) |
| [Calidad de agua y efluentes](Documentacion/industrial/perfil-ysi-exo.md) | 1 | YSI EXO con adaptador 599825 y sondas multiparámetro. | [#27](https://github.com/kalyx-ar/ASTM/issues/27) |
| [Hidrocarburos y gases de proceso](Documentacion/industrial/README.md) | 5 | Anton Paar DMA mediante AP Connect, Emerson FloBoss S600+, Endress+Hauser Promass 300/500, Vaisala DMT152 y DeFelsko PosiTector UTG. | [#2](https://github.com/kalyx-ar/ASTM/issues/2) |
| Construcción, concreto y asfalto | 3 | Proceq Digi-Schmidt 2000 (rebote), DeFelsko PosiTest AT-A (arrancamiento) y Brookfield DV-II+Pro (viscosidad). | [#3](https://github.com/kalyx-ar/ASTM/issues/3) |
| Metales, superficies y recubrimientos | 8 | DeFelsko PosiTector 6000, 200, SPG, RTR H, DPM, SST y PC, y Zehntner ZOL 1150. | [#4](https://github.com/kalyx-ar/ASTM/issues/4) |
| Papel, plásticos y envases | 5 | Mitutoyo LITEMATIC VL-50-B/VL-50S-B, Mark-10 Serie 5 incluido M5-2-COF, Mark-10 TT01, DeFelsko PosiTector SHD y máquinas de ensayo Instron mediante Bluehill Universal. | [#5](https://github.com/kalyx-ar/ASTM/issues/5) |
| Laboratorio industrial y metrología | 5 | Balanzas METTLER TOLEDO XPR/XPR Essential, Keysight Truevolt 34461A, termómetros Fluke 1523/1524, analizador de humedad KERN DAB 100-3 y transmisor Rotronic HF5A. | [#6](https://github.com/kalyx-ar/ASTM/issues/6) |

**Clínica está en pruebas reales.** La [matriz clínica](Documentacion/clinica/README.md) identifica los equipos con trazas reales revisadas, los que cuentan con documentación y pruebas de software, y las operaciones pendientes. **En industria sigue pendiente la validación física** de las 29 familias. El [listado industrial](Documentacion/industrial/README.md) detalla qué verificar en cada instalación y qué equipos tienen documentación para la próxima ampliación.

## Código y pruebas

`dotnet/Astm.slnx` agrupa las librerías compartidas, clínicas e industriales. `dotnet/plugins/` contiene los perfiles por fabricante, agrupados en clínica, industrial y pruebas. `PortGate/` contiene el agente nativo y `spec/` y `conformance/` contienen especificaciones y vectores de prueba.

Para probar los perfiles industriales con archivos y flujos simulados:

```powershell
dotnet test dotnet/tests/Astm.Tests/Astm.Tests.csproj --filter FullyQualifiedName~Astm.Tests.Industrial
```

Consultá el [índice de documentación](Documentacion/README.md) para alojar el motor, operar el servicio o usar Diagnostics. El [estado](Documentacion/ESTADO.md) distingue la evidencia de pruebas y la validación en equipos. Las instrucciones de contribución y custodia de archivos están en [AGENTS.md](AGENTS.md) y [Datos de prueba](Documentacion/DATOS-DE-PRUEBA.md).
