# Laboratorio clínico

La integración clínica usa CLSI LIS01/LIS02 (ASTM E1381/E1394), HL7 v2/MLLP y formatos específicos de cada equipo. Las capacidades de órdenes, consulta, resultado, control y calibración se declaran por perfil. `Astm.Formats.Medical` contiene los contratos clínicos, incluido `ILabWorkflowHost`. El anfitrión vincula las observaciones a muestras y aplica sus reglas clínicas.

## Equipos implementados y pruebas reales

El laboratorio clínico está en pruebas reales, según el equipo responsable. El inventario incluye **9 familias**. La evidencia publicada a continuación identifica el canal o modelo efectivamente observado. Los resultados de campo de las demás instalaciones se incorporarán a medida que se documenten. [Evidencia agregada](../ESTADO.md#verificación-con-datos-reales-sólo-local) · [Conocimiento y fuentes por perfil](../CONOCIMIENTO-POR-PERFIL.md)

| Familia | Alcance implementado y evidencia | Qué falta profundizar |
|---|---|---|
| Abbott ARCHITECT | ASI incluye i1000SR, i2000SR, c4000, c8000, c16000 y serie ci. Hay trazas reales y exportaciones. La misma familia también tiene perfiles HL7 para resultados, inventario y calibración. | Documentar por modelo los intercambios HL7 ensayados en campo y completar la cobertura LAW por operación. [Calibración ARCHITECT](../CALIBRACION-ARCHITECT.md) |
| Abbott CELL-DYN Ruby | Resultados, alarmas y consultas interpretados a partir de tráfico real. El histórico registra rechazos a respuestas del host. | Conseguir el manual de interfaz y cotejar en equipo la respuesta a consultas y los tiempos de enlace. |
| Sysmex XN-L | Recepción de hematología para XN-350/450/550 según el manual, con controles e indicadores interpretados. | Contrastar con una captura del modelo instalado y registrar la configuración de QC. |
| Sysmex CS-2500 | Recepción de coagulación según el manual, con máscaras de resultados, diluciones y avisos de calibración. | Contrastar las máscaras y repeticiones con un envío del equipo que las tenga habilitadas. |
| DIAGAST QWALYS 3 | Recepción de inmunohematología documentada, incluidas reacciones y modificaciones. | Verificar con una corrida real la continuidad al anexar resultados y su correlación con la solicitud. |
| Bio-Rad CFX | Cuantificación, RDML y curvas estándar por exportaciones de Maestro. El repositorio registra pruebas con exportaciones sintéticas. | Cotejar archivos reales por versión de Maestro. Las series de fluorescencia y fusión por ciclo requieren ejemplos con sus ejes y unidades. |
| Sysmex UF | U-WAM cubre UF-3000/3000x/4000/5000. Se interpretaron 425 mensajes y 5.006 resultados del UF-5000. El canal binario cuenta además con lectura pasiva de avisos. | Confirmar en equipo las unidades y el significado físico de los contadores binarios. |
| Sysmex UC | U-WAM cubre UC-1000/3500. Para el UC-3500 también existe un lector del enlace serie directo, verificado con 501 mensajes y 2.251 observaciones. | Cotejar por configuración los controles y la suma de comprobación del enlace directo. [Protocolo UC-3500](../UC3500-PROTOCOLO.md) |
| Sysmex UD-10 | El intérprete de U-WAM reconoce el origen y conserva la información de celda que llega en el resultado. El respaldo es el manual R315168 y el perfil común. | Documentar una corrida identificada de UD-10 y comprobar la asociación de la celda con el resultado enviado al LIS. |

U-WAM se cuenta a través de los equipos UF, UC y UD que conecta. Un segundo canal del UC-3500, una configuración de U-WAM o un formato adicional de CFX conserva la misma familia en el recuento.

Para ampliar hematología, **Sysmex XN con interfaz SUIT** tiene documentación de resultados y controles en el manual v8. El primer paso es identificar el modelo y la versión instalados y obtener un intercambio anonimizado con resultados y QC para su intérprete propio. [Evaluación de SUIT](../DIAGNOSTICO-MANTENIMIENTO.md#revisión-de-detección-y-modelos-2026-10-25)

## Documentación

| Tema | Documentación |
|---|---|
| Protocolos y versiones | [Estándares clínicos](../ESTANDARES.md) · [Mensajes, trazas y HL7](../MENSAJES-TRAZAS-HL7.md) |
| Datos y operaciones | [Modelo clínico](../MODELO-CANONICO.md) · [Operaciones médicas por perfil](../OPERACIONES-Y-CONTRATOS.md) |
| Equipos disponibles | [Catálogo y evidencia](../ESTADO.md) · [Inspección de mensajes](../INSPECCION-DE-MENSAJES.md) |
| Control y calibración | [Calidad y calibración](../CALIDAD-Y-CALIBRACION.md) · [ARCHITECT](../CALIBRACION-ARCHITECT.md) |
| Consumo | [Servicio local](../SERVICIO-NEUTRAL.md) · [Integración con EDC](../INTEGRACION-EDC.md) |
