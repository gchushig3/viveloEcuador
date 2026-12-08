# Arquitectura del Sistema de Atracciones

**La unidad de consistencia del aforo es el turno en Inventory.** La app Android y el marketplace crean reservas de Cart mediante una saga. Booking crea reservas del proveedor en Catalog mediante REST y un RPC administrativo sobre ese mismo inventario. Así, dos canales con identificadores y estados de reserva diferentes pueden disputar los últimos dos cupos sin mantener dos contadores independientes. La [prueba integrada de concurrencia](tests/integration/saga/integration.mjs) reproduce esa situación.

## Mapa de ejecución

Las flechas continuas representan llamadas o acceso a datos. Las discontinuas representan entrega diferida o un enlace de integración cuyo consumidor central es externo. La base lógica se indica por servicio. La agrupación de tres servicios auxiliares abrevia sus conexiones individuales.

```mermaid
graph TD
  subgraph clientes["Clientes y socio integrador"]
    mobile["App Android · .NET MAUI"]
    web["Angular · marketplace y administración"]
    central["Booking Prototipo · sistema externo"]
  end
  subgraph entrada["Entrada"]
    gateway["API Gateway NestJS · rutas v1/v2/v3"]
  end
  subgraph integracion["Integración"]
    esb["ESB REST local · registro de proveedores"]
    bus["RabbitMQ · saga, reseñas y auditoría"]
  end
  subgraph negocio["Servicios NestJS"]
    ident["Identity"]
    catalog["Catalog · fachada Booking y reservas del proveedor"]
    cart["Cart · checkout y estado de compra"]
    inv["Inventory · aforo, asignaciones y sincronización"]
    pay["Payment · pago simulado"]
    refund["Refund"]
    audit["Audit"]
    clientSvc["Cliente"]
    review["Review"]
    loc["Location"]
    aux["Billing Profile · Coupon · Support"]
  end
  subgraph datos["PostgreSQL · propiedad por servicio"]
    di[(ms_identity)]
    dc[(ms_catalog)]
    dk[(ms_cart)]
    dv[(ms_inventory)]
    dp[(ms_payment)]
    dr[(ms_refund)]
    da[(ms_audit)]
    du[(ms_cliente)]
    dw[(ms_review)]
    dl[(ms_location)]
    dx["ms_billing_profile · ms_coupon · ms_support"]
  end
  mobile -->|HTTPS REST| gateway
  web -->|HTTPS REST producción| gateway
  central -.->|contrato de despacho de socio| esb
  esb -->|POST v3| catalog
  gateway --> ident
  gateway --> catalog
  gateway --> cart
  gateway --> pay
  gateway --> audit
  gateway --> clientSvc
  gateway -->|proxy HTTP y health gRPC configurable| inv
  cart -->|HTTP| catalog
  cart -->|gRPC| inv
  cart --> clientSvc
  catalog --> clientSvc
  catalog --> loc
  catalog -->|gRPC ListSlots y asignaciones| inv
  inv -.->|outbox de stock por HTTPS| central
  catalog -->|check-in por HTTPS| central
  cart -.-> bus
  bus -.-> cart
  inv -.-> bus
  bus -.-> inv
  pay -.-> bus
  bus -.-> pay
  bus -.-> refund
  bus -.-> audit
  review -.-> bus
  bus -.-> catalog
  catalog -.-> bus
  ident --> di
  catalog --> dc
  cart --> dk
  inv --> dv
  pay --> dp
  refund --> dr
  audit --> da
  clientSvc --> du
  review --> dw
  loc --> dl
  aux --> dx
```

El ESB se invoca explícitamente. La flecha desde Booking representa el contrato que puede consumir un orquestador. La instalación del ESB local en la plataforma central queda sin acreditar. El Gateway enruta nueve familias de paths a ocho orígenes configurables, con Booking y Catalog apuntando normalmente al mismo proceso. La composición ocurre dentro del dominio y en el cliente. No se encontró servidor Nginx, BFF móvil independiente, GraphQL SDL, resolver ni gateway federado. [Proxy](apps/gateway/src/modules/proxy/proxy.controller.ts) · [Configuración del Gateway](apps/gateway/.env.example) · [Despacho ESB](apps/esb/src/server.mjs)

## Tres recorridos de extremo a extremo

### 1. Ver un turno desde Android

1. La pantalla pide disponibilidad a `Api.Slots(id, date, persons)`. El cliente escapa parámetros, adjunta correlación y envía `GET /api/v1/catalog/atracciones/{id}/disponibilidad`. El guard admite lectura pública para los formatos de ID permitidos. [Cliente HTTP](SocioMobileApp/Api.cs) · [Reglas de entrada](apps/gateway/src/common/guards/jwt-auth.guard.ts)
2. El proxy conserva query y correlación y construye el destino con `CATALOG_URL` y el prefijo interno v2. El controlador delega a `BookingCatalogService.availability`, que valida fecha y número de personas, obtiene la atracción publicada y lee los horarios de su perfil. La falta de horarios sincronizados produce 503. [Proxy HTTP](apps/gateway/src/modules/proxy/proxy.service.ts) · [Controlador](services/ms-catalog/src/modules/attractions/booking-contract.controller.ts)
3. Catalog llama a `InventoryAdminService.ListSlots` con UUID de ítem y rango de un día. El cliente Nest carga el proto, adjunta la clave de sincronización en metadata y espera con timeout. Inventory consulta su base y devuelve cupos por turno. La operación de disponibilidad usa **ListSlots**. La búsqueda con filtro de aforo también dispone de un cliente de **GetSlotAvailability** para comprobar un turno. [Composición](services/ms-catalog/src/booking/booking-catalog.service.ts) · [Cliente administrativo](services/ms-catalog/src/booking/inventory-admin.service.ts) · [Cliente de consulta](services/ms-catalog/src/booking/inventory-availability.service.ts)
4. Catalog cruza los horarios con los slots, calcula `available_spots` y compara con el grupo solicitado. Un turno cerrado o sin registro válido ofrece cero plazas. Android lee `horarios[]` y permite seleccionar un turno disponible. Entre lectura y compra puede cambiar el aforo. La garantía definitiva llega al asignar el cupo en Inventory.

### 2. Comprar desde el móvil y sincronizar Booking

1. Tras autenticar al comprador y confirmar la sustitución de su carrito, MAUI persiste el intento por usuario en SecureStorage, añade los ítems y ejecuta `POST cart/checkout`. Guarda la clave para recuperar una respuesta perdida. El historial consulta el estado por UUID. [Flujo móvil](SocioMobileApp/BookingFlow.cs)
2. Cart persiste la reserva y el evento `reserva.creada` en la outbox dentro de la transacción local. El publicador transmite al exchange topic durable `booking.saga.v1`. La aceptación de checkout proporciona una reserva consultable mientras el estado converge. [Cart](services/ms_cart/src/cart/cart.service.ts) · [Almacén transaccional](packages/shared-infrastructure/src/saga/store.ts)
3. Inventory verifica y retiene plazas o emite `reserva.rechazada`. Payment consume los eventos relacionados y procesa el pago simulado cuando se cumplen las condiciones. `pago.procesado` permite confirmar inventario. En caso de fallo o expiración, los participantes liberan cupos y, cuando corresponde, tramitan el reembolso. Cart consume los resultados para actualizar la reserva y Refund recibe `pago.reembolsado`. [Inventory](services/ms_inventory/src/inventory-saga.service.ts) · [Payment](services/ms_payment/src/saga/payment-saga.service.ts) · [Bindings](packages/shared-infrastructure/src/saga/contracts.ts)
4. Dentro de Inventory, triggers sobre disponibilidad, slots y horarios insertan o actualizan una fila por disponibilidad en `booking_stock_outbox`. Un worker cada 2 s procesa hasta 50 filas usando `FOR UPDATE ... SKIP LOCKED`. Lee el aforo vigente y envía **stock absoluto** al Core con `POST /api/v3/inventory/stock`, clave de socio y versión temporal. Comprueba HTTP 200, `success`, `acknowledged` y coincidencia de campos antes de marcar la fila entregada. Si falla, incrementa intentos y programa el siguiente envío a 30 s. El efecto visible en Booking es eventual. Este recorrido sale directamente por HTTPS. [Worker, SQL y contrato de acuse](services/ms_inventory/src/booking-stock-sync.service.ts)

### 3. Reservar por el canal del integrador y registrar asistencia

1. Un consumidor autorizado envía al ESB `POST /api/v1/providers/{serviceId}/reservations` con JSON, clave de entrada e idempotencia. El registro selecciona una URL fija y la credencial del proveedor. El ESB traduce la ruta a `/reservas`, cambia la API key, propaga correlación y conserva el cuerpo. Una falta de stock vuelve al orquestador como 409. [Registro](apps/esb/src/config.mjs) · [Servidor](apps/esb/src/server.mjs)
2. Catalog normaliza el payload externo, registra una reserva `PENDIENTE` y llama a `ReserveBooking` por gRPC. El UUID estable identifica la asignación. Tras el éxito, Catalog cambia el estado a `CONFIRMADA`. En cancelación marca `CANCELANDO`, ejecuta `ReleaseBooking` y finaliza en `CANCELADA`. Los estados intermedios permiten reanudar después de perder una respuesta. El plazo de cancelación usa el inicio del turno en UTC−05:00 y exige al menos 24 h. [Reserva](services/ms-catalog/src/booking/booking-reservations.service.ts) · [Reglas de cancelación](services/ms-catalog/src/booking/cancellation.ts)
3. Para asistencia, el controlador de Catalog admite el check-in administrativo autenticado. Guarda la asistencia local, luego notifica al Core por HTTPS con documento y guía. Solo marca la notificación exitosa al confirmar el estado remoto. La respuesta local puede indicar `booking_notificado: false`. El ESB puede despachar una ruta de check-in, pero usa API key de proveedor y el handler administrativo tiene su propio control de acceso. Probar las credenciales reales antes de afirmar interoperabilidad de esa operación. [Controlador](services/ms-catalog/src/modules/attractions/clients-checkin.controller.ts) · [Notificación](services/ms-catalog/src/booking/booking-checkin.service.ts)

## Contratos e interoperabilidad

| Nivel | Qué acuerdan las partes | Cómo comprobarlo |
|---|---|---|
| Técnica | REST/HTTPS para clientes y proveedores, HTTP/2 binario gRPC para cupos, AMQPS para entregas diferidas. TLS y direcciones se eligen por enlace. | [gRPC compartido](packages/shared-infrastructure/src/grpc.ts), [servidor híbrido HTTP/gRPC/RMQ](services/ms_inventory/src/main.ts) y [transporte saga](packages/shared-infrastructure/src/saga/transport.ts). |
| Sintáctica | OpenAPI publica verbos y modelos. Los números de campo de proto3 unen stubs y handlers. JSON Schema/Ajv comprueba sobre y líneas de reserva. El exchange saga lleva versión en el nombre. La compatibilidad REST v2/v3 del proveedor es distinta de los alias de entrada del Gateway. | [OpenAPI](contracts/openapi/atracciones-openapi-v3.yaml), [Inventory](contracts/grpc/inventory.proto), [validación de eventos](packages/shared-infrastructure/src/saga/contracts.ts). |
| Semántica | Un ítem externo, la atracción interna y un turno son entidades distintas. Inventory correlaciona proveedor, ítem, fecha, hora y slot. Una cantidad de personas consume unidades de un turno. Un cupo cerrado reporta cero aunque tenga capacidad nominal. | [Normalización de slots](services/ms_inventory/src/slot.ts), [composición de disponibilidad](services/ms-catalog/src/booking/booking-catalog.service.ts), [stock externo](services/ms_inventory/src/booking-stock-sync.service.ts). |

El formato `slot-YYYYMMDD-HHMM` evita depender de una hora visual como «10:30 a.m.». La saga representa los BIGINT como strings, la moneda como USD y el importe como centavos enteros. Valida que la suma de las líneas coincida con el total y que el origen corresponda al tipo. El contrato exige UUID de evento, fecha ISO y correlación igual al UUID de reserva. El identificador HTTP de la interacción puede ser diferente. [Esquemas y validación semántica](packages/shared-infrastructure/src/saga/contracts.ts)

**Tres contratos gRPC.** Inventory declara sincronización unaria, streaming de deltas del cliente, consulta de turno y un servicio administrativo separado. Health declara `grpc.health.v1.Health/Check`. Pricing declara consulta unaria y dos streams de servidor, sin servicio Pricing ejecutable identificado. Una declaración de contrato por sí sola no demuestra un despliegue. [Inventory](contracts/grpc/inventory.proto) · [Health](contracts/grpc/health.proto) · [Pricing](contracts/grpc/pricing.proto)

## Fiabilidad y límites de cada garantía

| Caso | Implementación y consecuencia |
|---|---|
| Petición HTTP repetida | Cart usa propietario, operación y clave, bloqueo y hash del payload. Devuelve la respuesta persistida o 409 si cambian los datos. En Catalog el índice único de clave y el UUID de asignación protegen el canal Booking. La clave es obligatoria en el ESB y opcional en la creación directa de Catalog. [Store](packages/shared-infrastructure/src/saga/store.ts) · [Reservas Booking](services/ms-catalog/src/booking/booking-reservations.service.ts) |
| Caída entre commit y publicación | `saga_outbox` retiene el evento. Puede haber redelivery tras una confirmación perdida. `saga_inbox` registra ID y hash junto al trabajo de consumo. Así se puede repetir transporte con efectos de negocio deduplicados. [SQL](packages/shared-infrastructure/sql/saga-runtime.sql) · [Store](packages/shared-infrastructure/src/saga/store.ts) |
| Mensaje inválido o fallo transitorio | Una cola por participante con binding por tipo, mensajes persistentes, publisher confirms y ACK manual. La ruta común hace NACK sin requeue para errores permanentes y requeue tras pausa para fallos transitorios. El DLX fanout y su cola se llaman `<exchange>.dead`. Revisar los handlers de Payment/Refund para sus ramas específicas. Falta un límite general de reentregas. [Transporte](packages/shared-infrastructure/src/saga/transport.ts) · [Topología detallada](docs/rda-3/R3.1.2_TOPOLOGIA_RABBITMQ.md) |
| Dependencia lenta | Gateway aplica `PROXY_TIMEOUT_MS` y `HEALTH_TIMEOUT_MS`. Catalog aplica timeout RxJS a RPC. ESB limita tiempo y tamaño y devuelve el error al llamador, que decide el replay. La salida de stock aplica 5 s y reprogramación persistente. No se identifica un circuit breaker con umbral, estado abierto y sondeo semiabierto. [Proxy](apps/gateway/src/modules/proxy/proxy.service.ts) · [ESB](apps/esb/src/server.mjs) · [Stock](services/ms_inventory/src/booking-stock-sync.service.ts) |
| Fallback real | El panel escucha eventos por SSE. Tras fallos recuperables reintenta dos veces y pasa a polling de 3 s. Si se deniega el acceso, interrumpe la lectura. MAUI serializa la renovación de tokens y reenvía una petición tras 401. [Panel](apps/booking-web/src/app/features/admin/admin-observability.ts) · [Sesión móvil](SocioMobileApp/Api.cs) |

## Seguridad, observabilidad y decisión arquitectónica

Identity emite tokens RS256 y publica JWKS. El Gateway verifica firma, tipo `identity-access+jwt`, issuer, audience, caducidad, uso y claims de usuario, sesión y roles. Mapea CLIENTE a CUSTOMER y OPERADOR a PARTNER. Aplica RBAC por ruta y método, sanea los headers de identidad y reenvía contexto derivado del token. La allowlist admite login y determinadas lecturas y búsquedas públicas del catálogo. Catalog consulta la sesión en Identity mediante `POST /auth/booking/introspect` y exige ADMIN en su guard administrativo. El rate limit por usuario o IP vive en memoria por réplica. [JWT](apps/gateway/src/common/guards/jwt-auth.guard.ts) · [Guard administrativo](services/ms-catalog/src/common/guards/administrative-access.guard.ts) · [Roles](apps/gateway/src/common/guards/roles.guard.ts) · [Límites](apps/gateway/src/common/guards/rate-limit.guard.ts)

**Cobertura de scopes.** Payment declara nombres como `payment:simulate`, con anotaciones sobre su alcance real. El Gateway implementa roles. Un nombre de permiso en el contrato no acredita autorización OAuth2 por scopes de extremo a extremo. El ESB usa una clave de entrada y otra del proveedor. Los RPC administrativos de Inventory verifican metadata propia. En Catalog, creación y cancelación directas tienen `@PublicEndpoint()`: documentar la exposición efectiva al elegir ingress, aunque el ESB requiera clave. [Permisos de Payment](services/ms_payment/src/security/permissions/payment-permissions.ts) · [Controlador de reservas](services/ms-catalog/src/modules/attractions/booking-contract.controller.ts) · [Controlador gRPC](services/ms_inventory/src/inventory.controller.ts)

**Cómo investigar una compra.** Empezar por `X-Correlation-Id` del HTTP y el access log JSON del Gateway. Con OTel habilitado, seguir `traceId/spanId` y contexto W3C en Jaeger. Obtener el UUID de reserva devuelto por checkout y usarlo como correlación AMQP en outbox, inbox, auditoría y estado de Cart. Buscar por `eventoId` para distinguir una reentrega. El worker de stock registra `dis_id`; el ACK se contrasta por proveedor, ítem, fecha y cantidad. Una traza HTTP no acredita cobertura automática de todos los consumidores AMQP. El panel de observabilidad de Angular presenta eventos persistidos de navegador y «Ver saga» muestra estados de negocio. [Trazas](apps/gateway/src/observability/tracing.ts) · [Métricas](apps/gateway/src/observability/gateway-metrics.service.ts) · [Configuración local](apps/gateway/docker-compose.yml) · [Evidencia del panel](docs/operations/DEPLOY-ADMIN-LIVE-2026-11-13.md)

**Por qué combinar ESB, Gateway y microservicios.** El Gateway concentra tareas comunes de clientes. El ESB conoce el registro, la ruta y la credencial de cada proveedor. Inventory conserva el invariante de aforo, Payment el resultado de pago y Cart la vista de la reserva. RabbitMQ permite a cada participante confirmar su propia transacción y procesar compensaciones. Esta división evita introducir inventario, cobro o una transacción global en el ESB. El coste es operativo: hay que reconocer estados pendientes, conciliar sistemas y distinguir recepción del mensaje, aplicación local y acuse del socio. La compensación multidominio de un paquete completo correspondería al orquestador que conoce todas sus reservas. El repositorio solo permite defender las operaciones implementadas en la vertical y el despacho local del ESB.
