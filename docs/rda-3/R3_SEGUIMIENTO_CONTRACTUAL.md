# Seguimiento contractual y dependencias externas

El 27 de noviembre de 2026 la estudiante aprobó R3.1.1 como inventario y diagnóstico. Las ocho obligaciones siguientes siguen abiertas. Los niveles expresan prioridad técnica local; los futuros cambios de contrato y fases de corrección necesitan aprobación. [Informe original con evidencia por operación](R3.1.1_INVENTARIO_REST.md)

| ID y contrato | Descripción e implementación observada | Evidencia | Severidad e impacto | Dependencia externa y fase propuesta | Criterio de aceptación | Estado |
|---|---|---|---|---|---|---|
| REST-01 · v3 GET /atracciones/reservas/{id} | Declarado; solo se identifica detalle administrativo y detalle de Cart en otras rutas. | OpenAPI:538, controlador admin-reservations:204 | Alta. El socio carece de consulta B2B acreditada. | Validación cruzada R3-EXT; preparar conformidad internamente. | Detalle de la reserva correcta, identidad autorizada y errores contractuales probados. | Abierto |
| REST-02 · v3 GET /atracciones/eventos | Declarado feed incremental; telemetría y outbox de Saga ofrecen otras interfaces. | OpenAPI:784, observability.controller:122 | Alta. Consumidores de cambios no tienen feed verificable. | Trabajo interno propuesto y verificación R3-EXT. | Prueba de esquema, cursor, orden, límite, autorización y continuidad entre páginas. | Abierto |
| REST-03 · v3 PUT /atracciones/promociones/contrato | Solo se identificó GET en el controlador. | OpenAPI:747, booking-contract.controller:232 | Media. No se acredita actualización por socio. | Coordinar titularidad en R3-EXT. | PUT autorizado y posterior lectura compatibles con v3, rechazos verificados. | Abierto |
| REST-04 · seguridad global v3 | Operaciones B2B públicas en origen; el check-in pasa por guard administrativo. | OpenAPI:165, booking-contract.controller:246, clients-checkin.controller:78 | Crítica para escrituras y propiedad; exposición de datos y acciones ajenas. | R3.1-S en origen; coordinar credenciales y transición con Booking. | Verificar operaciones permitidas y denegadas por identidad/propiedad en origen y frontera. | Abierto |
| REST-05 · Idempotency-Key v3 | Clave obligatoria para alta, cancelación y check-in; opcional en las primeras y ausente en la firma de check-in. | OpenAPI:486,588,635,862; booking-contract.controller:247,304 | Alta. Resultado incierto o divergente al reintentar. | R3.1-S evaluación de compatibilidad, R3.6 validación, R3-EXT transición. | Probar clave ausente, misma clave/cuerpo, conflicto y concurrencia para las tres. | Abierto |
| REST-06 · Swagger Catalog / esquemas derivados v3 | Exportación selecciona controladores y generador tolera claves repetidas al leer el documento general. | scripts/export-openapi.mjs y generate-booking-schemas.mjs:12 de Catalog | Media. Un check parcial puede ocultar deriva. | Interna, corrección contractual aprobada antes de generación de clientes. Coordinar cambios en v3. | Inventario exportado trazable a módulos reales y validación estricta de los esquemas acordados. | Abierto |
| REST-07 · OpenAPI Identity v2 | POST users/administrators existe en fuente; falta en exportación guardada. | users.controller.ts:45, export-openapi.mjs:57. Check fallido en R3.1.1. | Alta para cliente administrativo generado. | Interna, corrección documental aprobada antes de BFF Admin. | JSON y YAML concuerdan con build verificado y check reproducible devuelve 0. | Abierto |
| REST-08 · OpenAPI locales Payment/Catalog | Controladores PaymentSaga y administrativos no están íntegramente en los inventarios exportados. | payment-saga.controller.ts:29, admin-reservations.controller.ts:100 y anexo REST | Media. Generación incompleta de clientes. | Interna, revisión aprobada antes de R3.2. | Cada operación consumida tiene contrato vigente, seguridad, errores y prueba. | Abierto |

## Hallazgos de R3.1.2 y asignación

| ID | Hallazgo y consecuencia | Fase propuesta y evidencia de cierre | Estado |
|---|---|---|---|
| MSG-01 | pago_fallido está enlazado sin productor local localizado. | R3.6 identificar consumidor histórico/propietario y probar compatibilidad antes de cualquier cambio. | Abierto |
| MSG-02 | El binding reembolso.solicitado requiere esquema especial y despacho propio en Payment. El validador Saga genérico excluye ms_refund. | R3.6 probar ambos sobres y mensajes inválidos en broker aislado. | Abierto |
| MSG-03 | La compensación automática por expiración puede llegar a Refund sin solicitud previa; el consumidor rechaza la confirmación huérfana. | R3.6 distinguir recuperación automática de cancelación solicitada y demostrar destino y alerta. | Abierto |
| MSG-04 | Consultas de catálogo pueden quedar en una cola principal sin consumidor identificado. Exchange opcional usa sobre distinto del envío a cola. | R3.6 confirmar bindings y contrato del consumidor antes de habilitar replay. | Abierto |
| MSG-05 | Review exige siete campos de agregado en AsyncAPI; el parser de la proyección Catalog consume y valida solo atr_id, promedio, total y version. | R3.6 probar compatibilidad productor/consumidor y documentar qué validación corresponde a cada extremo. | Abierto |
| RPC-01 | Pricing solo declarado. Inventory sirve canal sin TLS en proceso; TLS cliente/ingress dependen del entorno. | R3.1-S verificar red, terminación TLS y credenciales; R3-EXT confirmar consumidores externos. | Abierto |
| OBS-01 | Correlación de reserva disponible, sin cadena W3C RPC/AMQP/outbox ni métricas de Saga verificadas. | R3.7 demostrar una traza y métricas de cola, duración y compensación. | Abierto |

## R3-EXT

R3.1.2 cerrada por aprobación de la estudiante con los pendientes registrados. En R3.1.3 se incorporan tres observaciones semánticas; la [matriz y sus evidencias](R3.1.3_INTEROPERABILIDAD_SEMANTICA.md) detallan el contraste.

| ID | Contrato y efecto | Resolución propuesta y aceptación | Estado |
|---|---|---|---|
| SEM-01 | Alta B2B v3: representación de atracción, turno, visitantes, titular y confirmación diverge del parser y respuesta de Catalog. | Preparar prueba local con request/response v3 y caso SLOT_TIME_MISMATCH; acordar ajustes con propietario y certificar en R3-EXT. | Abierto |
| SEM-02 | Refund.pag_id designa pago en SQL; Cart envía userId y Payment usa correlationId al confirmar. Riesgo de asociación errónea en reportes. | Interna, Cart/Refund/Payment. Acordar identificador e identificar la reserva y el pago correctos para dos compras del mismo usuario. | Abierto |
| SEM-03 | Cancelación B2B depende de precio/moneda del perfil vigente. El recibo puede variar tras editar la tarifa. | Interna para diseño y datos históricos; coordinar efectos contractuales en R3-EXT. Verificar recibo al cambiar o retirar tarifa tras reservar. | Abierto |

Booking Central y el docente tienen pendientes el alcance definitivo del BFF Booking, procedimiento y entorno de certificación. Confirmar en prueba cruzada qué socio usa PushStockUpdate/StreamInventoryChanges y sus acuses, autenticación y deadlines, y contrastar las operaciones REST vigentes. Registrar versión, ambiente, resultado y aceptación de contraparte. Las obligaciones permanecen vigentes y se pueden probar con dobles locales mientras llega esa información. No se obtuvo certificación externa en esta subfase.
