# Documentación de ASTM

[Notas de ASTM 0.8 beta](versiones/0.8.0-beta.1.md)

ASTM integra equipos por modelo y versión de interfaz. El expediente de cada perfil distingue el protocolo o formato de datos, el transporte y el método de ensayo cuando corresponde. ASTM E1381/E1394 designa los antecedentes de los protocolos clínicos CLSI LIS01/LIS02. ASTM D4052 designa un método de ensayo para densidad. La ficha de cada instrumento identifica la interfaz que utiliza para entregar el resultado.

## Núcleo compartido

| Documento | Contenido |
|---|---|
| [Transporte](TRANSPORTE.md) | Quién abre y configura COM, TCP/TLS o PortGate y cómo entrega el `Stream`. |
| [Operaciones y contratos](OPERACIONES-NUCLEO.md) | Catálogo, versiones, preparación, recibos y estados. |
| [Trazas y recuperación](TRAZAS-Y-RECUPERACION.md) | Evidencia, secuencias y recuperación por operación. |
| [Conocimiento por perfil](CONOCIMIENTO-POR-PERFIL.md) | Registro de manuales, revisión y alcance de lo que entiende cada perfil. |

## Dominios

- [Inventario por industria](../README.md#instrumentos-implementados-por-industria) reúne el total, los equipos por sector y el estado de las pruebas clínicas e industriales.
- [Laboratorio clínico](clinica/README.md) reúne protocolos clínicos, contratos médicos y perfiles en uso.
- [Instrumentación industrial](industrial/README.md) reúne perfiles industriales, su primera integración y los candidatos de laboratorio, hidrocarburos y metrología.

## Uso y mantenimiento

| Documento | Contenido |
|---|---|
| [Servicio .NET local](SERVICIO-NEUTRAL.md) | IPC, configuración y callbacks del catálogo existente, que hoy usa contratos del flujo médico. |
| [Administración del servicio](ADMINISTRACION-SERVICIO.md) · [Configuraciones de ejemplo](ejemplos/README.md) | Instrumentos, agentes y un consumidor sintético. |
| [PortGate Link v1](https://github.com/kalyx-ar/PortGate/blob/main/spec/link-v1.md) · [Administración v1](https://github.com/kalyx-ar/PortGate/blob/main/spec/admin-v1.md) · [Pruebas serie](PRUEBAS-SERIE.md) | Transporte, arbitraje, configuración y pruebas del agente. |
| [Diagnostics](DIAGNOSTICO-MANTENIMIENTO.md) · [Distribución y NativeAOT](MAUI-Y-NATIVEAOT.md) | Herramientas de inspección y modalidades de compilación. |
| [Estado](ESTADO.md) · [Continuación](CONTINUACION.md) | Capacidad implementada, evidencia y trabajo pendiente. |
| [Datos de prueba](DATOS-DE-PRUEBA.md) · [Dependencias](DEPENDENCIAS.md) | Custodia de trazas y manuales, licencias y procedencia de bibliotecas. |

La [propuesta inicial](PROPUESTA-INICIAL.md) conserva la arquitectura y las decisiones históricas de la primera etapa clínica.
