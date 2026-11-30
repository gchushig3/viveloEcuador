# Roadmap, despliegue y defensa final

## Fases con aprobación independiente

  ----------------------------------------------------------------------------------------------------
  Fase                    Trabajo                         Evidencia de cierre
  ----------------------- ------------------------------- --------------------------------------------
  R3.0                    Inspección y diagnóstico        Aprobada el 27-11-2026

  R3.1                    Contratos e interoperabilidad   Matrices y pruebas de contrato locales

  R3.1-S                  Seguridad temprana              Remediación de riesgos críticos

  R3.2                    Gateway NestJS y cuatro BFF            Routing, permisos y pruebas

  R3.3                    Base MAUI para Android          Build, MVVM, API client, sesión

  R3.4                    Marketplace móvil               Flujo catálogo-reserva-pago-historial

  R3.5                    Admin e integración ETL/ELT    Admin funcional, diseño/implementación ETL

  R3.6                    Resiliencia y seguridad         Pruebas de fallos y autorización

  R3.7                    Observabilidad                  Trazas, logs, métricas, alertas

  R3.8                    Integración interna y despliegue E2E público, APK Android y rollback

  R3.9                    Documentación y defensa         Documento final, presentación, evidencias
  ----------------------------------------------------------------------------------------------------

Instrumentación y seguridad comienzan desde las primeras fases; R3.6/7 consolidan, no posponen su diseño. Reordenar según brechas reales con aprobación. Semanas 12--16: interoperabilidad, defensa ESB, datos, resiliencia, consolidación respectivamente. \## Despliegue Priorizar Azure e inventariar sus recursos, costos, redes privadas, persistencia, TLS, health/readiness, secretos y backups. CI: lint/build/unit/integration/contract; migraciones aprobadas y compatibles; staging antes de producción; rollback documentado. Publicar Gateway y admin según necesidad, no infraestructura interna. Verificar acceso externo real, cold starts, límites del plan y acceso del APK Android al backend público. La verificación cruzada corresponde a R3-EXT. \## Entregables del enunciado - \[ \] Arquitectura final microservicios. - \[ \] Integración completa operativa con Booking. - \[ \] Marketplace móvil .NET MAUI según sorteo. - \[ \] Administración operativa. - \[ \] Despliegue público y acceso de demostración. - \[ \] Evidencia seguridad, monitoreo, trazabilidad y resiliencia. - \[ \] Documento final: arquitectura híbrida, diagramas, Gateway, eventos/contratos, interoperabilidad, resiliencia y lecciones aprendidas. - \[ \] Presentación y defensa técnica. \## Evidencias Por requisito: ID, fuente, estado, ruta/commit, comando de prueba, resultado, ambiente, fecha, captura/log sanitizado, limitación y responsable. No marcar completo por existencia de código sin prueba. Incluir pruebas automáticas, integración real, capturas Jaeger/Grafana, pruebas de fallos, URLs verificadas, instrucciones de instalación y demo. No publicar credenciales. \## Documento final Contexto y alcance; decisiones y alternativas ESB; diagramas de contexto/contenedores/despliegue y secuencia de reserva/compensación; catálogo contratos; seguridad; integración datos; resiliencia; observabilidad/SLO; pruebas; despliegue; riesgos y lecciones aprendidas reales. Presentación: problema, arquitectura, demo móvil + admin + Booking, fallo controlado y recuperación, traza, decisiones y límites. \## Pendientes de confirmación Conservar evidencia del sorteo MAUI. Pendientes internos: compatibilidad .NET 10, costos Azure, SLO y diseño ETL/ELT. No asumir que los componentes propuestos ya existen.

## R3-EXT — Integración y certificación externa con Booking Central

Línea paralela para indicaciones del equipo y del docente, responsabilidad del BFF Booking, ajustes contractuales aprobados, entorno, procedimiento, pruebas reales multidominio y certificación por Booking Central. Las fases internas avanzan con evidencia local y simulada identificada. El cumplimiento integral requiere la certificación externa.

R3.1 comprende inventario REST (1), gRPC y eventos (2), semántica (3), frontera externa (4), rutas y responsabilidades (5) y evaluación temprana de seguridad (6). R3.1.1 cerrada con ocho discrepancias en [seguimiento](R3_SEGUIMIENTO_CONTRACTUAL.md). R3.1.2 entregada para revisión. R3.1.3 requiere aprobación explícita.
