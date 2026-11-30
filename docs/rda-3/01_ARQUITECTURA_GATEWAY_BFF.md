# Arquitectura final e integración

## Requisitos

Mantener microservicios, integración Booking, API Gateway, Event Bus, administración y marketplace móvil. Conservar marketplace y administración Angular, los 13 microservicios y el ESB REST. \## Diseño propuesto API Gateway NestJS existente como entrada HTTPS; cuatro BFF requeridos, Web, Mobile y Admin en NestJS y base técnica de Booking; servicios de dominio existentes; REST/gRPC síncronos y RabbitMQ asíncrono; propiedad de datos por dominio. No acceder directamente a bases ajenas. No trasladar lógica de negocio al Gateway o BFF.

``` mermaid
flowchart TD
 W[Web] --> G[Gateway NestJS]
 M[MAUI] --> G
 A[Admin] --> G
 %% La entrada de Booking sigue sus contratos vigentes.
 G --> BW[BFF Web]
 G --> BM[BFF Mobile]
 G --> BA[BFF Admin]
 G -.- BB[BFF Booking pendiente de alcance]
 BW --> S[Microservicios]
 BM --> S
 BA --> S
 %% Las operaciones del BFF Booking se acuerdan en R3-EXT.
 S <--> Q[RabbitMQ]
 S --> D[Bases de datos por dominio]
```

## Implementación

-   Inventariar rutas, consumidores, autenticación, dependencias y contratos. Proponer matriz ruta pública → BFF → servicio → permiso → contrato.
-   BFF Web: composición para navegador; Mobile: payload reducido, paginación, imágenes, errores uniformes; Admin: operaciones y reportes autorizados; Booking: preparar su base técnica. La asignación de operaciones requiere acuerdo con Booking Central y el docente.
-   Confirmar con docente alcance exacto de BFF Booking antes de fijar rutas. No confundir BFF Booking con servicio de reservas ni orquestador Saga.
-   Gateway NestJS: rutas, TLS, CORS restringido para web, límites por consumidor/ruta, tamaño máximo, timeouts, propagación de contexto. Verificar políticas efectivas en Gateway y dominios. Evitar bypass público de servicios internos.
-   Seguridad: verificar firma, emisor, audiencia, expiración y permisos JWT según contrato; RBAC y propiedad de recursos en dominio; credenciales de servicio para integración externa según acuerdo. No confiar en headers de identidad enviados por clientes.
-   Documentar REST OpenAPI, gRPC Proto y eventos con versión, productor, consumidor, esquema, correlación, errores y compatibilidad. No modificar contratos unilateralmente.
-   Probar routing, 401/403, aislamiento administrativo, acceso cruzado a recursos, rate limiting, contratos y fallo de dependencias. \## Defensa semana 13 Comparar ESB centralizado (transformación/orquestación central, gobernanza, riesgo de cuello de botella) con integración distribuida (autonomía, escalado independiente, mayor complejidad operativa). Justificar híbrida REST/gRPC/eventos y Gateway sin lógica central de dominio. \## Aceptación Diagrama contrastado con despliegue real; cuatro BFF verificables conforme indicación docente; pruebas locales identificadas y certificación externa en R3-EXT; admin funcional; rutas públicas documentadas y servicios internos protegidos.
