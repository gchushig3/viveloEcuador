# Línea base arquitectónica del Reto 3

**Decisión aprobada por la estudiante el 27 de noviembre de 2026**, tras el informe R3.0. Registra el alcance planificado. El estado de implementación se acredita por separado.

| Área | Decisión |
|---|---|
| Plataforma | Conservar los 13 microservicios, PostgreSQL, REST/OpenAPI, gRPC/Protocol Buffers, RabbitMQ y ESB REST. Usar el Gateway NestJS existente. Un segundo Gateway o un nuevo ms_booking requieren justificación y aprobación independientes. Kong queda fuera del roadmap. |
| Consumidores | Conservar marketplace y admin Angular. Implementar cuatro BFF. Web, Mobile y Admin usarán NestJS. Preparar la base técnica de Booking y asignar responsabilidades solo después del acuerdo con Booking Central y el docente. |
| Compra | El marketplace usa Cart/Saga y pago simulado. La reserva B2B permanece separada. Reutilizar Outbox, Inbox e idempotencia existentes. |
| Móvil | Android, Microsoft .NET MAUI, C#, XAML y MVVM. Validar la compatibilidad de .NET 10. Entregar un APK instalable conectado al backend público. |
| Operación y datos | Priorizar Azure. Evaluar ETL/ELT práctico mínimo con diseño sujeto a aprobación. Incorporar OpenTelemetry, Jaeger, Prometheus y Grafana. Diseñar seguridad, pruebas, observabilidad y resiliencia desde las primeras fases. |
| Certificación | Booking Central certificará la integración. Entorno, procedimiento e indicaciones pendientes se tramitan en R3-EXT. Usar pruebas de contrato y dobles locales para avanzar. Registrar los ajustes posteriores como trabajo independiente sujeto a aprobación. |
| Autorización | R3.0 aprobada. Autorizadas la actualización documental y R3.1.1. Solicitar aprobación antes de cada subfase posterior y de R3.1-S. |

[Roadmap actualizado](../rda-3/06_ROADMAP_ENTREGABLES.md) · [Inventario REST](../rda-3/R3.1.1_INVENTARIO_REST.md)
