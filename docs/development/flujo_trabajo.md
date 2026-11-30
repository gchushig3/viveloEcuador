# Flujo de trabajo maestro — Sistema de Atracciones

**Alcance:** evolución del sistema existente y cumplimiento del Reto 3 (semanas 12–16). Actualización al 27/11/2026.

## 1. Autoridad documental y reglas del agente

Este documento gobierna el proceso de trabajo. Los documentos `docs/rda-3/00_INSTRUCCIONES_AGENTE.md` a `06_ROADMAP_ENTREGABLES.md` desarrollan los requisitos técnicos; consultar solo los relevantes para la fase. Consultar además `docs/decisions/R3_BASE_ARQUITECTONICA.md`, `docs/rda-3/R3_SEGUIMIENTO_CONTRACTUAL.md` y las evidencias de fases anteriores. Los contratos OpenAPI, Proto, AsyncAPI, SQL, migraciones y código son fuentes para contrastar la implementación; ante contradicciones, registrar y solicitar decisión, no corregir unilateralmente. Las guías originales de semanas 1–3 y 1–7 se conservan como antecedentes académicos, no como arquitectura vigente.

- Inspeccionar el repositorio y `git status` antes de actuar; preservar cambios ajenos. No reinicializar Git ni recrear servicios existentes.
- Presentar plan breve: objetivo, alcance, archivos, dependencias, riesgos, pruebas y criterios de aceptación. Esperar aprobación antes de implementar; una autorización explícita que cubra el plan permite ejecutar ese alcance.
- Ejecutar únicamente la fase aprobada, con cambios pequeños y verificables. No introducir dependencias, cambios incompatibles, migraciones destructivas ni despliegues sin autorización correspondiente.
- Verificar compilación, pruebas positivas/negativas, contratos y persistencia según el alcance. Registrar comandos, resultados, archivos y limitaciones; distinguir evidencia local, simulada, histórica y externa.
- Entregar resumen de cambios, criterios cumplidos, riesgos pendientes y propuesta de siguiente fase. Esperar aprobación explícita antes de avanzar.
- Ahorrar tokens: referenciar documentación existente, leer archivos pertinentes, evitar repetir matrices y crear documentos redundantes. No confundir documentación con implementación.

## 2. Línea base arquitectónica

Conservar los 13 microservicios reportados: `ms_identity`, `ms-cliente`, `ms-catalog`, `ms_cart`, `ms_inventory`, `ms_payment`, `ms_refund`, `ms_audit`, `ms_billing_profile`, `ms_coupon`, `ms_location`, `ms_review`, `ms_support`. Verificar nombres y ubicaciones en el repositorio.

| Componente | Decisión de trabajo |
|---|---|
| Gateway | NestJS existente; Kong no obligatorio, no introducir segundo gateway |
| BFF | Web, Mobile, Admin en NestJS; base de Booking sin fijar responsabilidades externas |
| Clientes | Angular marketplace y administración existentes; .NET MAUI Android, C#, XAML, MVVM, APK instalable |
| Compra móvil | Cart/Saga y pago simulado; separado de reserva B2B |
| Integración | REST/OpenAPI, gRPC/Proto, RabbitMQ/eventos, ESB REST existente |
| Datos | PostgreSQL por dominio; reutilizar ORM y esquema reales |
| Infraestructura | Priorizar Azure existente; verificar topología, proveedores y TLS antes de cambios |
| Observabilidad | OpenTelemetry, Jaeger, Prometheus, Grafana y logs estructurados |

```mermaid
flowchart TD
 W[Angular Web] --> G[Gateway NestJS]
 M[MAUI Android] --> G
 A[Angular Admin] --> G
 G --> BW[BFF Web]
 G --> BM[BFF Mobile]
 G --> BA[BFF Admin]
 BW --> S[Microservicios existentes]
 BM --> S
 BA --> S
 S <--> R[RabbitMQ]
 S --> D[Datos por dominio]
 E[Booking Central] <--> F[Frontera B2B vigente / ESB]
 F <--> S
 BB[BFF Booking: alcance pendiente] -.-> F
```

Diagrama objetivo conceptual, no evidencia de rutas desplegadas. No migrar GraphQL ni introducirlo obligatoriamente por la guía antigua; decidir según consumidores y contratos. Mantener rutas y versiones vigentes, incluidos alias del Gateway; nuevas rutas v2 cuando corresponda al contrato aprobado. Swagger `/api/docs` donde esté establecido; respetar `/docs` del Gateway existente hasta aprobar cambios. Render y Railway de las guías históricas no son mandatos de migración.

## 3. Flujo técnico reutilizable

### REST y persistencia
1. Identificar propietario, operación y contrato; validar rutas, DTO, códigos, permisos y esquemas. Revisar SQL maestro, SQL local, migraciones y DDL real.
2. Reutilizar módulos NestJS, controllers, services, repositorios y validadores (`class-validator`, AJV cuando aplique). No exponer entidades ni secretos; no acceder a BD de otro dominio.
3. Mantener configuración por entorno, lockfiles, validación de entradas, errores controlados y documentación Swagger sincronizada. No activar `synchronize` sobre esquemas existentes sin aprobación.
4. Probar casos válidos, inválidos, inexistentes, permisos, persistencia tras reinicio y compatibilidad. Aplicar CRUD solo cuando el contrato lo requiera.

### gRPC y eventos
1. Contrastar Proto con servidores/clientes reales; preservar packages, números de campo y tipos. Configurar deadlines, errores, metadata, autenticación y TLS según topología verificada.
2. Inventariar exchange, routing key, queue, bindings, productor, consumidor y payload. Validar esquema, versión y compatibilidad; no renombrar eventos unilateralmente.
3. Revisar publisher confirms, ACK tras commit, NACK, reintentos acotados, DLQ, persistencia, recuperación y duplicados. No prometer exactly-once.
4. Reutilizar Saga, Outbox e Inbox; verificar atomicidad local, compensaciones y reconciliación. Cart confirma solo cuando registra pago y confirmación de inventario, según informe R3.1.2; verificar código antes de implementar clientes.
5. Probar broker y PostgreSQL aislados además de dobles; no usar producción.

### Gateway y BFF (R3.2)
1. Inventariar rutas actuales y consumidores; diseñar matriz ruta → Gateway → BFF → servicio → permiso → contrato → prueba.
2. Reutilizar JWT, RBAC, throttling y correlación del Gateway; verificar autorización por recurso en dominio, ingress privado, CORS y límites. No confiar solo en el Gateway.
3. Implementar BFF Web (marketplace), Mobile (respuestas compactas y agregación), Admin (operaciones administrativas autorizadas). Definir DTOs y contratos propios compatibles; no duplicar reglas de negocio, persistencia ni Saga.
4. Preparar base técnica de BFF Booking sin inventar endpoints, responsabilidades o credenciales. Preservar frontera B2B y ESB actuales.
5. Probar routing, permisos, errores parciales, timeouts, contratos y compatibilidad con Angular. Migrar consumidores progresivamente; no romper rutas existentes.

### MAUI Android (R3.3–R3.4)
1. Validar SDK .NET, workload MAUI, Android SDK/JDK, emulador o dispositivo, compilación y firma. .NET 10 es línea propuesta sujeta a compatibilidad.
2. Crear solución con Views XAML, ViewModels MVVM, DTOs, Services/Repositories, DI, Shell y HttpClient. Usar toolkit solo si aporta valor y es compatible.
3. Consumir Gateway/BFF Mobile por HTTPS; nunca BD, RabbitMQ ni servicios internos directamente. Configurar URL por entorno. Guardar tokens en SecureStorage, no en logs; gestionar expiración y cierre de sesión.
4. Implementar autenticación, catálogo, detalle, disponibilidad, carrito, checkout, pago simulado, historial y estados de compra; otras funciones solo según contrato. Mantener clave de idempotencia estable por intención de compra. No confirmar compra por un HTTP exitoso si Saga sigue pendiente; recuperar estado tras pérdida de red.
5. Manejar carga, errores, accesibilidad y conectividad. Caché de catálogo opcional; no confirmar reservas/pagos offline. Mapear Guid, IDs opacos, fechas locales e instantes, centavos/decimales y estados desconocidos según contratos.
6. Probar ViewModels, serialización, integración y dispositivo real/emulador. Generar APK instalable, verificar instalación y recorrido contra backend público. No se exige iOS ni Play Store.

### Interoperabilidad y datos (R3.1 y R3.5)
- Técnica: protocolos, transporte, autenticación y conectividad. Sintáctica: OpenAPI/Proto/AsyncAPI, esquemas y versiones. Semántica: propietarios, IDs, unidades, estados, fechas, zonas horarias, nulos y errores.
- Contrastar fuentes y documentar transformaciones; no equiparar usuario y cliente ni reserva Cart y B2B por nombre. Conservar significado de `amountCents`, moneda y precio histórico según evidencia.
- Diseñar ETL/ELT conceptual o práctico conforme al reto; propuesta preferida: proyección mínima para administración mediante APIs/eventos, sin escritura cruzada de BD. Definir fuentes, granularidad, fórmulas, deduplicación, checkpoints, upsert, calidad, conciliación y tratamiento de datos personales. Evitar doble conteo Cart/B2B. Aprobar diseño antes de implementar.
- Mantener administración Angular operativa; validar permisos, reportes y consistencia de datos.
- Justificar arquitectura híbrida: Gateway para acceso, BFF para adaptación, ESB para integración existente, microservicios para dominios, RabbitMQ para eventos. No agregar ESB o plataforma ETL nueva sin necesidad.

### Seguridad y resiliencia (R3.1-S y R3.6)
- Evaluar temprano autenticación B2B, acceso directo, PII, fusión de clientes, propiedad de recursos, TLS PostgreSQL/gRPC y obligatoriedad de idempotencia. Confirmar exposición real antes de clasificar riesgo definitivo.
- Aplicar JWT/RBAC, credenciales entre sistemas según contrato, mínimo privilegio, validación estricta, secretos por entorno, HTTPS/TLS con certificados verificados y logs redactados.
- Definir timeout/deadline, retry acotado con backoff/jitter solo si seguro, circuit breaker, límites de concurrencia y fallback sin falsear disponibilidad ni éxito.
- Idempotencia persistente y atómica: alcance, clave, hash de solicitud, unicidad, respuesta/estado y conflicto según contrato. Reconciliar resultados desconocidos; no repetir cobros ciegamente.
- Revisar Outbox/Inbox, DLQ, compensaciones, reembolsos pendientes, reencolamiento ilimitado y llamadas de red bajo bloqueo. No modificar esquemas ni contratos sin aprobación.
- Probar duplicados, pérdida de respuesta tras commit, último cupo concurrente, caída de dependencias, redelivery, DLQ y recuperación de reembolsos en entorno aislado.

### Observabilidad (transversal y R3.7)
1. Instrumentar OpenTelemetry antes de inicializar NestJS; nombres de servicio únicos, versiones compatibles, exportación OTLP y cierre ordenado. Jaeger para trazas; Collector para centralizar cuando corresponda.
2. Verificar propagación W3C `traceparent` por HTTP, metadata gRPC y headers AMQP; conservar contexto en Outbox cuando sea necesario. Diferenciar trace_id, span_id y correlation_id funcional.
3. Usar instrumentación automática y spans manuales de unidades de trabajo significativas (validación de reserva, persistencia, pago, compensación), no por línea ni duplicados técnicos. Registrar errores y atributos no sensibles.
4. Logs estructurados con servicio, entorno, nivel, timestamp, trace_id y correlation_id; redactar secretos y PII.
5. Prometheus/Grafana: éxito HTTP, p95, throughput, 5xx y profundidad de colas; añadir duración/fallos Saga y compensaciones. Verificar nombres reales de métricas antes de consultas; no usar IDs como labels.
6. Definir SLI, SLO, ventana, elegibilidad y error budget; distinguir rechazo de negocio de fallo técnico y aceptación HTTP de confirmación Saga. Para 10.000 solicitudes elegibles, 99,5% permite 50 fallos y 99,9% permite 10; objetivo definitivo pendiente de aprobación. Definir alertas burn rate y umbrales tras baseline.
7. Sampling completo en pruebas controladas; producción según volumen y riesgo, priorizando errores y trazas críticas. Evidenciar recorrido completo y diagnóstico métrica → traza → log.

### CI, despliegue y entrega (R3.8–R3.9)
- Reutilizar GitHub Actions y Dockerfiles existentes; npm ci, build, lint y pruebas pertinentes, compatibilidad de contratos, pruebas aisladas PostgreSQL/RabbitMQ. Para MAUI, build Android y APK con configuración segura.
- Verificar topología Azure, ingress, TLS, secretos, migraciones, health/readiness, recursos y rollback. Desplegar solo con aprobación, preferir staging aislado; no asumir proveedor o entorno cruzado definitivo.
- Validar URL pública, Angular Web/Admin, APK instalado, flujos E2E, errores y compensaciones, observabilidad y documentación. No declarar certificación externa por pruebas simuladas.
- Entregar arquitectura híbrida, diagramas, contratos, interoperabilidad, resiliencia, seguridad, monitoreo, pruebas, despliegue, APK, lecciones y defensa técnica. Registrar limitaciones y declaración de uso de IA cuando aplique.

## 4. Roadmap y puertas de aprobación

| Fase | Resultado exigido |
|---|---|
| R3.0 | Inspección y diagnóstico; aprobada según conversación |
| R3.1.1 | Inventario REST; cerrada según informe |
| R3.1.2 | gRPC y eventos; cierre aprobado con observaciones y pruebas de infraestructura pendientes |
| R3.1.3 | Interoperabilidad semántica; autorizada y [entregada para revisión](../rda-3/R3.1.3_INTEROPERABILIDAD_SEMANTICA.md) |
| R3.1.4 | Frontera externa vigente y simulación |
| R3.1.5 | Matriz rutas y responsabilidades BFF |
| R3.1.6 | Evaluación temprana de seguridad |
| R3.1-S | Remediaciones críticas aprobadas antes de nuevas rutas públicas |
| R3.2 | Gateway y BFF |
| R3.3 | Base MAUI Android |
| R3.4 | Marketplace móvil |
| R3.5 | Administración y ETL/ELT |
| R3.6 | Resiliencia y seguridad integral |
| R3.7 | Observabilidad integral |
| R3.8 | Integración interna, APK y despliegue público |
| R3.9 | Documentación final y defensa |
| R3-EXT | Línea paralela: alcance BFF Booking, entorno cruzado y certificación por equipo Booking Central |

Seguridad, pruebas y observabilidad se aplican desde el inicio, no se posponen íntegramente a sus fases finales. R3-EXT no bloquea tareas independientes, pero la certificación sigue pendiente para cumplimiento integral.

## 5. Seguimiento inmediato

Según informes del agente (no verificación independiente): ocho discrepancias REST abiertas; 14 paths/16 operaciones generales, tres sin handler equivalente acreditado; exportación Identity desactualizada. R3.1.2 reporta 9/12 RPC implementados, Pricing sin servidor/cliente localizado, `pago.fallido` y `pago_fallido` con distinta evidencia de productores, ventana de reembolso pendiente y 50 pruebas locales aprobadas. Docker Desktop no respondió; suites reales PostgreSQL/RabbitMQ pendientes. Mantener registro existente, no duplicarlo. Resolver pruebas de infraestructura antes de acreditar garantías de resiliencia y entrega final; anticipar las que sean necesarias para cada cambio. No implementar Pricing ni renombrar eventos por mera existencia de discrepancia.

## 6. Plantilla breve para cada autorización

> Apruebo [fase anterior] con [observaciones]. Autorizo [fase siguiente]. Objetivo: [resultado]. Consulta este flujo, decisiones y documentos técnicos pertinentes. Conserva pendientes y cambios ajenos. Presenta plan y ejecuta solo alcance aprobado. Entrega cambios, pruebas, evidencias y limitaciones; espera aprobación para avanzar.

**Criterio final:** sistema funcional y verificable, no cantidad de documentos. No declarar completado un requisito sin evidencia correspondiente.
