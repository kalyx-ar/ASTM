# Propuesta inicial de ASTM

Registro histórico de la propuesta clínica de octubre de 2026 y sus primeras actualizaciones. La documentación vigente se organiza desde el [índice](README.md).

Diagnostics 0.6.6: [inspección estructural de pacientes y resultados](INSPECCION-DE-MENSAJES.md) desde cada plugin, con comparación de campos y originales en Mensajes.

Fecha: 24 de octubre de 2026. Estado: **propuesta en implementación**: núcleo .NET, plugin Architect, herramientas de traza y agente nativo Windows x64 implementados y probados; ver [ESTADO](ESTADO.md).

ASTM es un proyecto **neutral**: un agente de comunicación, un motor genérico de los protocolos de laboratorio (CLSI LIS01-A2 / LIS02-A2, conocidos como ASTM E1381 / E1394, y HL7 v2.5.1 / IHE LAW) y plugins por fabricante. No depende de ningún LIS/LIMS; cada sistema anfitrión implementa un único puerto. El primer anfitrión será EDC ([INTEGRACION-EDC](INTEGRACION-EDC.md)).

El nombre del repositorio se mantiene `ASTM`; en el texto, el protocolo se llama por su nombre normativo.

## Las tres piezas

```mermaid
flowchart LR
    S[Instrumento RS232] <--> G[Agente C++<br/>puerto, arbitraje, traza]
    G <-->|PortGate Link v1 sobre TCP/TLS| C
    N[Instrumento TCP / HL7] <--> C
    F[Archivos del anfitrión] --> E[Scheduler / ETL<br/>custodia y contenido completo]
    E --> M
    subgraph Host .NET
      C[1 · Interfaz de comunicación<br/>IInstrumentChannel] <--> M[2 · Motor genérico<br/>LIS01 · LIS02 · MLLP · HL7v2]
      M <--> P[3 · Plugins por fabricante<br/>perfil + dialecto]
      P <--> K[Modelo canónico]
    end
    K <--> H[ILabWorkflowHost<br/>EDC u otro LIS]
```

| Pieza | Documento |
|---|---|
| 1. Interfaz de comunicación: canales, agente nativo, protocolo PortGate Link, TLS, formato de traza | [INTERFAZ-COMUNICACION](INTERFAZ-COMUNICACION.md) |
| 2. Motor genérico: capas baja/mensaje/sesión/flujos, perfiles | [MOTOR-GENERICO](MOTOR-GENERICO.md) |
| 3. Plugins: contrato, nivel declarativo, aislamiento, kit de conformidad, catálogo inicial | [PLUGINS](PLUGINS.md) |
| Modelo canónico y puerto del anfitrión (LAW/FHIR, LOINC/UCUM) | [MODELO-CANONICO](MODELO-CANONICO.md) |

## Documentos de soporte

| Documento | Contenido |
|---|---|
| [SERVICIO-NEUTRAL](SERVICIO-NEUTRAL.md) | Servicio residente, IPC local versionado, callbacks confirmados, sesiones, operaciones, configuración y consumidor Python sintético |
| [ADMINISTRACION-SERVICIO](ADMINISTRACION-SERVICIO.md) | Listado de agentes y puertos PortGate por IPC; alta, edición y baja autenticada de instrumentos y agentes, con auditoría y escritura atómica |
| [IDENTIFICACION-ASISTIDA](IDENTIFICACION-ASISTIDA.md) | Análisis (sin implementar): sugerir el perfil de un equipo a partir del H de ASTM/LIS2 o el MSH de HL7 |
| [ESTANDARES](ESTANDARES.md) | Normas por capa, ediciones aceptadas y evidencia de manuales/trazas |
| [ARQUITECTURA](ARQUITECTURA.md) | Responsabilidades, despliegues, plataformas, TLS, latencia |
| [CONTRATOS](CONTRATOS.md) | Identidades, arbitraje, generaciones, transferencia de control, estados |
| [TRAZAS-Y-RECUPERACION](TRAZAS-Y-RECUPERACION.md) | Niveles de traza, checkpoints, herramientas y recuperación por operación |
| [IMPLEMENTACION](IMPLEMENTACION.md) | Etapas, matriz de aceptación, migración desde el sistema legacy |
| [ESTADO](ESTADO.md) | Qué está implementado, qué se verificó y qué falta |
| [CONTINUACION](CONTINUACION.md) | Pendientes con alcance y criterios de aceptación, para retomar el trabajo |
| [DIAGNOSTICO-MANTENIMIENTO](DIAGNOSTICO-MANTENIMIENTO.md) | GUI Windows, casos protegidos, catálogo real por modelo y prioridad Argentina |
| [MAUI-Y-NATIVEAOT](MAUI-Y-NATIVEAOT.md) | Presentación MAUI, publicación limpia autónoma y alcance NativeAOT por ejecutable |
| [CALIDAD-Y-CALIBRACION](CALIDAD-Y-CALIBRACION.md) | Investigación por interfaz, contexto QC/estadísticas/recursos externos y puertos de consulta del anfitrión |
| [CONOCIMIENTO-POR-PERFIL](CONOCIMIENTO-POR-PERFIL.md) | Hechos consultables con fuentes/estado/canal, máscaras CS-2500 y oportunidades documentadas por fabricante |
| [DEPENDENCIAS](DEPENDENCIAS.md) | Dependencias externas: origen, versión, licencia, verificación y aprobación |
| [DATOS-DE-PRUEBA](DATOS-DE-PRUEBA.md) | Corpus, privacidad, anonimización, manuales |
| [INTEGRACION-EDC](INTEGRACION-EDC.md) | Cómo lo consume EDC (cuatro capas, ETL, Identidades, distribución) |
| [REFERENCIAS-LEGACY](REFERENCIAS-LEGACY.md) · manifiesto local | Ensamblados legacy en producción, código decompilado y hashes (material local) |
| [CONTEXTO-PARA-EDC](CONTEXTO-PARA-EDC.md) | Texto para transferir a la sesión que implemente en EDC |
| [ejemplos/](ejemplos/README.md) | Configuración sintética de agente e instrumento |

## Decisiones tomadas

1. **Agente C++17 nativo** para RS232 ↔ TCP, con TLS configurable por endpoint y arbitraje exclusivo por instrumento. Plataformas: Windows XP/7/8/10/11, Linux x64/ARM (Raspberry) y ESP32, cada una con build y verificación propios. Sin UDP.
2. **Motor y plugins en C# (`net10.0`)**, alojables en servidor o en cliente local.
3. **El motor recibe un canal binario con eventos**, el mismo para túnel serial, TCP nativo, serial local, mensajes completos aportados por el anfitrión y reproducción de trazas.
4. **El agente no interpreta el protocolo**; el motor implementa el estándar; el plugin sólo el dialecto; el anfitrión decide el negocio.
5. **Recuperación por operación**, con evidencia de traza; no hay política universal de cancelar o reenviar.
6. **Datos reales fuera del repositorio**; el corpus publicado es anonimizado.

## Propuestas nuevas de esta revisión

- Protocolo **PortGate Link v1**: cabecera binaria fija + control en CBOR determinista + bytes crudos; esquemas CDDL y vectores compartidos.
- **Mbed TLS 4.1 LTS** (4.1.1) como backend TLS del agente, aprobado; registro en [DEPENDENCIAS](DEPENDENCIAS.md).
- **HL7 v2.5.1 / IHE LAW** como segundo protocolo del motor; el manual HL7 del ARCHITECT ya está disponible.
- **Modelo canónico** alineado con LAW y proyectable a FHIR, con doble codificación (fabricante + LOINC/UCUM vía LIVD).
- **Host query sincrónico con plazo** y **resultados durables idempotentes**: dos caminos distintos hacia el anfitrión.
- Mensajes completos del anfitrión (P-01 resuelto, sin gestión de archivos en ASTM) y canal `Replay`; **importadores** de logs del sistema legacy y Sysmex al formato de traza ASTM.
- **Kit de conformidad por plugin** ejecutado con `dotnet test` sobre corpus anonimizado.

## Estructura propuesta del repositorio

```text
ASTM/
  README.md  LICENSE  SECURITY.md  CHANGELOG.md
  spec/                  link-v1.cddl, agent-config.schema.json, profile.schema.json, model-v1, trace-v1
  PortGate/                agente C++17 (core, platform/win32|posix|esp32, tls, tools) — CMake
  dotnet/
    src/                 Astm.Abstractions, Astm.Protocol.*, Astm.Runtime, Astm.Transport (opcional), PortGate.Client, Astm.Testing
    plugins/             Astm.Plugin.Abbott.Architect, Astm.Plugin.Abbott.CellDynRuby, Astm.Plugin.Sysmex.Uwam, …
    tools/               astm-trace (importar, anonimizar, ver, comparar), astm-sim (simulador de instrumento)
    tests/
  conformance/           vectores de Link v1 y corpus anonimizado compartido
  Documentacion/         esta carpeta
```

## Orden de trabajo sugerido

1. `spec/` + `Astm.Abstractions` + `Astm.Testing` (canal simulado, reloj virtual).
2. `Astm.Protocol.Lis01` y `Lis02` con casos E01–E05 sintéticos.
3. `astm-trace import/anonymize` sobre las trazas Architect → primer corpus.
4. Plugin Architect sobre `Replay` y `LocalSerial`; luego Ruby y U-WAM.
5. Agente nativo (Windows x64 → XP → Linux → ESP32) y canal `SerialTunnel`.
6. Arbitraje y failover; HL7/LAW.

En paralelo, en EDC: Issue de decisión y adaptador `ILabWorkflowHost` contra el canal `Replay`.

## Pendiente de decidir

- Licencia: decidido, libre uso. Firma: Strong Name con la SNK de EDC y Authenticode en el release (ver [ESTADO](ESTADO.md#decisiones-registradas)).
- Publicación de paquetes NuGet de ASTM para EDC (Mbed TLS ya aprobado).
- DeltaLab por archivo: resuelto por decisión humana, conector EDC/ETL, fuera del motor instrumental.
- Primer instrumento para pruebas de banco y acceso a un equipo de prueba.

## Alcance de esta entrega

La propuesta inicial era sólo documental; lo implementado y comprobado desde entonces está en [ESTADO](ESTADO.md). No se conectaron equipos reales. [verificacion-propuesta.json](verificacion-propuesta.json) registra la comprobación documental de la entrega anterior.

La ampliación [Mensajes, trazas y HL7](MENSAJES-TRAZAS-HL7.md) registra P-01 resuelto, HL7/MLLP y ARCHITECT implementados, LAW parcial y la custodia de trazas por la aplicación orquestante. En EDC se exige SQLCipher preparado antes de comunicar y diagnóstico autorizado por UI; su composición sigue pendiente.

Mejoras de Diagnostics: interpretación por defecto, grupos completos, detección de logs, columnas automáticas/redimensionables, equipos con configuraciones internas y Lang opcional. Ver [usabilidad](USABILIDAD-DIAGNOSTICS.md).
