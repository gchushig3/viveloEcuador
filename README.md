# Vívelo Ecuador · Sistema de Atracciones

**Entrega técnica del Reto 3 de Integración de Sistemas.** Este monorepo implementa la vertical de atracciones turísticas del ecosistema Booking Prototipo. Un visitante consulta experiencias y cupos, un cliente reserva desde el marketplace o Android y un administrador gestiona catálogo, clientes, reservas y asistencia. Booking puede contratar al proveedor mediante la API de reservas. Ambos canales compiten por el mismo aforo en Inventory.

La evolución del Reto 2 conserva el marketplace Angular y su panel público de acceso administrativo. El Reto 3 añade un cliente nativo .NET MAUI que reutiliza el Gateway, la identidad y la saga de compra. El proyecto compila para Android. La implementación del sistema central y sus otros dominios pertenece al socio integrador. [Arquitectura y recorridos](ARQUITECTURA.md) · [Inventario y preguntas de defensa](ELEMENTOS_Y_GUIA_ESTUDIO.md)

## Tecnologías y estructura

| Pieza | Implementación comprobable |
|---|---|
| Servicios y entrada | Node.js 24, TypeScript, NestJS, REST/JSON, proxy HTTP Nest en Gateway. Catalog fija NestJS 12.3.2 y TypeORM 0.3.31. Cada proyecto conserva su propio manifiesto y lockfile. |
| Integración entre dominios | ESB independiente en JavaScript ESM con servidor HTTP y fetch de Node. Registro de proveedores por entorno. OpenAPI para REST, proto3 y Nest ClientGrpc sobre grpc-js/proto-loader para Inventory. |
| Mensajería y datos | RabbitMQ sobre AMQPS, amqplib y amqp-connection-manager. JSON Schema con Ajv. PostgreSQL por servicio, TypeORM y pg, con conexión Neon en las plantillas de despliegue. |
| Clientes | Angular 22, RxJS y Tailwind CSS 4 para marketplace y administración. C#, XAML, .NET 10 MAUI, CommunityToolkit.Mvvm 8.4.0 y QRCoder 1.6.0 para Android. |
| Operación | Docker y Compose por proyecto, Azure Container Apps, ACR y App Service. OpenTelemetry, Jaeger, Prometheus y Grafana para el Gateway. |
| GraphQL, BFF y Nginx | El proxy compartido y los servicios REST realizan el trabajo de entrada y composición. El árbol ejecutable carece de servidor GraphQL, SDL, resolvers, federación, BFF desplegable separado y configuración Nginx. |

```text
.
├── SocioMobileApp/             Proyecto MAUI Android, pantallas XAML, cliente HTTP y flujo de compra
├── apps/
│   ├── booking-web/            Marketplace, administración Angular y pruebas del navegador
│   ├── gateway/                Proxy Nest, políticas de entrada, health y observabilidad
│   └── esb/                    Registro y despacho REST de proveedores
├── services/                   13 servicios de negocio y soporte (inventario en la guía)
├── packages/shared-infrastructure/  Adaptadores DB, gRPC, RabbitMQ, seguridad, validación y saga
├── contracts/{openapi,grpc}/   Contrato público y tres archivos .proto
├── infrastructure/
│   ├── databases/              SQL de referencia de las bases por dominio
│   └── deployment/azure/       Scripts PowerShell para backend y frontend
├── tests/integration/saga/     Integración transaccional y pruebas del broker TLS
├── scripts/                    Ejecutor de pruebas de controladores
├── security-eslint/            Configuración e informes de análisis estático
├── docs/                       Decisiones, contratos, seguimiento R3 y evidencias de operación
└── .github/workflows/          CI del frontend y despliegue específico de Catalog
```

## Instalación local

1. Instalar Node 24.9+ con npm 11+, Docker con Compose y, para móvil, SDK .NET 10, workload MAUI Android, JDK y Android SDK. Usar PowerShell desde la raíz. La biblioteca compartida debe compilarse antes de instalar sus consumidores.

   ```powershell
   Push-Location packages/shared-infrastructure
   npm ci
   npm run build
   Pop-Location
   Get-ChildItem services -Directory | ForEach-Object {
     Push-Location $_.FullName
     npm ci
     Pop-Location
   }
   ```

2. Preparar configuración por proceso. La [.env.example raíz](.env.example) es un índice. En Identity y Catalog ejecutar `npm run env:local` desde cada carpeta y en Identity también `npm run keys:local`. Para los demás, copiar su propia `.env.example` a `.env` si aún no existe. Completar secretos, destinos y datos locales antes de iniciar.

   | Grupo | Configuración que debe coincidir |
   |---|---|
   | PostgreSQL | `DATABASE_URL` por servicio o `DB_HOST/PORT/USERNAME/PASSWORD/DATABASE` donde el módulo lo admite. Inicializar los esquemas del servicio sobre bases separadas. Compose ejecuta el SQL de inicialización con volúmenes nuevos. |
   | Broker | `AMQP_URL` de un RabbitMQ TLS accesible, vhost y credenciales. Compartir `SAGA_EXCHANGE=booking.saga.v1`; configurar colas de catálogo, reseñas y auditoría según sus plantillas. |
   | Inventario | `INVENTORY_GRPC_URL` en formato host:puerto, TLS coherente con el servidor, `INVENTORY_PROTO_PATH` accesible y `INVENTORY_SERVICE_ID` común. Dar a Catalog e Inventory el mismo `INVENTORY_SYNC_API_KEY` para RPC administrativos. |
   | Credenciales | Identity firma con keyring RSA. Configurar `IDENTITY_BASE_URL` en consumidores y JWKS, issuer y audience en Gateway. Compartir `BOOKING_API_KEY` entre Identity y los consumidores de introspección. `BOOKING_CORE_URL` y `BOOKING_CORE_API_KEY` pertenecen al receptor de stock y asistencia. Para una demo aislada apuntar al receptor de pruebas. |
   | Gateway y ESB | En Gateway establecer los ocho orígenes HTTP de upstream y `CORS_ORIGINS`. En ESB definir `ESB_API_KEY` y el array `ESB_PROVIDERS` con `serviceId`, `baseUrlRest` y `apiKeyEnv`. El ESB envía la clave indicada por `apiKeyEnv`; el control aplicado depende del endpoint del proveedor. |

3. Arrancar dependencias por servicio. Por ejemplo, desde la raíz y con los entornos preparados:

   ```powershell
   docker compose -f services/ms_identity/compose.yaml --env-file services/ms_identity/.env up -d --build --wait
   docker compose -f services/ms-catalog/compose.yaml --env-file services/ms-catalog/.env up -d --wait postgres
   docker compose -f services/ms_payment/compose.postgres.yml --env-file services/ms_payment/.env up -d
   ```

   Identity incluye app, PostgreSQL y Mailpit. Para Catalog se propone ejecutar la app en el host para que lea su .env completo, incluida la clave de Inventory. El Compose de Catalog ofrece también una app pero su bloque `environment` requiere añadir explícitamente `INVENTORY_SYNC_API_KEY` para la administración de cupos. Para Cart, Inventory y los demás servicios provisionar su base y ejecutar el SQL aplicable del dominio. El [SQL común](infrastructure/databases/02_microservicios_v2_bases_de_datos.sql), las carpetas `database/` de los servicios y los montajes de cada Compose describen el esquema. Los puertos y colisiones están en la [guía de estudio](ELEMENTOS_Y_GUIA_ESTUDIO.md).

4. Ejecutar `npm run start:dev` en terminales separadas desde `services/ms_inventory`, `ms-catalog`, `ms_cart`, `ms_payment`, `ms-cliente` y los dominios adicionales que se vayan a probar, con Inventory disponible antes de reservar. En los .env del host usar destinos locales alcanzables, por ejemplo `localhost:50051` para gRPC sin TLS en desarrollo. Clientes también dispone de Compose para su app contra una base ya configurada. Los participantes de la saga necesitan AMQPS desde el arranque.

5. Levantar la entrada y la web. En Docker Desktop, los orígenes del Gateway hacia procesos del host usan `host.docker.internal`. Configurar también su health gRPC si se usa. Compose del Gateway arranca cuatro contenedores, sin arrancar los dominios.

   ```powershell
   Push-Location apps/gateway
   if (!(Test-Path .env)) { Copy-Item .env.example .env }
   docker compose up -d --build
   Pop-Location
   Invoke-RestMethod http://localhost:3000/health/live
   Invoke-RestMethod http://localhost:3000/health/ready
   Push-Location apps/booking-web
   npm ci
   npm start
   ```

   Web local en `http://localhost:4200/admin`. La configuración de desarrollo Angular contiene destinos directos para Identity y Catalog y un destino de carrito en el puerto 3000. Revisar esos prefijos al probar el proxy. Swagger del Gateway en `http://localhost:3000/docs`, métricas en `/metrics`, Jaeger en 16686, Prometheus en 9090 y Grafana en 3001. Un 503 de readiness identifica una dependencia caída aunque liveness responda.

6. Compilar la app desde `SocioMobileApp` con `dotnet workload restore`, `dotnet restore` y `dotnet build -f net10.0-android`. Para el APK usar `dotnet publish -f net10.0-android -c Release`. La base HTTPS está fijada en [Api.cs](SocioMobileApp/Api.cs). Para probar el backend local desde un dispositivo configurar allí una URL HTTPS alcanzable con certificado de confianza. El localhost del emulador pertenece al dispositivo.

## Superficies de integración

| Consumidor | Operaciones principales |
|---|---|
| Público móvil/web, base Gateway `/api/v1` | `GET /catalog/atracciones`, `POST /catalog/atracciones/search`, detalle y `GET /catalog/atracciones/{id}/disponibilidad?fecha=YYYY-MM-DD&personas=2`. |
| Comprador autenticado, misma base | `POST /auth/login`, `GET /auth/me`, `POST /auth/refresh`, `POST /clients/web/register`, `POST /cart/items`, `POST /cart/checkout`, `GET /cart/reservations/{id}` y `POST /cart/reservations/{id}/cancel`. |
| Administración | `POST /api/v1/identity/users/administrators` y `GET /api/v1/cart/admin/reservations`. Las vistas de usuarios, cupos, clientes, check-in y observabilidad están en `/admin`. |
| Booking → proveedor Catalog | `GET /api/v3/atracciones/health`, `GET /api/v3/atracciones/promociones/contrato`, `POST /api/v3/atracciones/reservas`, cancelación relativa `/{id}/cancel`. El ESB tiene además ruta de despacho de check-in. Verificar el handler y autenticación de destino antes de habilitarla para un socio. |
| Eventos | El sobre contiene `eventoId, tipo, fechaISO, origen, correlationId, data`. Para la saga, `data.reservationId = correlationId`. El intercambio, bindings, confirmaciones y contratos se detallan en [ARQUITECTURA.md](ARQUITECTURA.md). |

El contrato [OpenAPI de Atracciones](contracts/openapi/atracciones-openapi-v3.yaml) incluye operaciones propuestas y de compatibilidad. Para determinar cuáles expone el proveedor, contrastar método y prefijo con los controladores y la [matriz contractual REST](docs/rda-3/R3.1.1_INVENTARIO_REST.md). Las versiones de entrada v1/v2/v3 del Gateway seleccionan el mismo upstream configurado. No hay endpoint `/graphql` que probar.

## Prueba de Booking sin afectar producción

1. Arrancar Catalog, Cliente e Inventory en un entorno de pruebas, configurar un perfil publicado y un turno de prueba con dos cupos a más de 24 horas de la demostración. En `apps/esb/.env` seleccionar `PORT=3020` (Payment usa 3010), apuntar el proveedor `atracciones-dilan` a `http://localhost:3014/api/v3/atracciones` y suministrar la clave del proveedor. Desde `apps/esb` ejecutar `npm start`.
2. Desde otra terminal preparar la misma clave de entrada del ESB en `$env:ESB_API_KEY`, el UUID de la atracción en `$env:TEST_ITEM_ID` y la fecha del turno de las 10:30 en `$env:TEST_SLOT_DATE`. Conservar la clave y el cuerpo entre los dos envíos.

   ```powershell
   $uri = 'http://localhost:3020/api/v1/providers/atracciones-dilan/reservations'
   $headers = @{'X-Api-Key'=$env:ESB_API_KEY; 'Idempotency-Key'=[guid]::NewGuid().ToString()}
   $body = @{atraccion_id=$env:TEST_ITEM_ID; fecha=$env:TEST_SLOT_DATE; hora='10:30'; personas=2; cliente_nombre='Cliente Demo'; cliente_email='demo@example.test'} | ConvertTo-Json
   $reserva = Invoke-RestMethod -Uri $uri -Method Post -Headers $headers -ContentType 'application/json' -Body $body
   $replay = Invoke-RestMethod -Uri $uri -Method Post -Headers $headers -ContentType 'application/json' -Body $body
   $reserva.reserva_id -eq $replay.reserva_id
   ```

3. El resultado esperado es `True` y cero cupos disponibles. Un segundo pedido con clave nueva para el turno completo debe recibir 409 `OUT_OF_STOCK`. Enviar `POST $uri/{reserva_id}/cancel` con otra clave y cuerpo JSON, y comprobar que repetir la cancelación deja dos cupos. Para validar la sincronización externa contrastar el stock absoluto recibido por el receptor de pruebas y el log `booking_stock_synchronized` de Inventory.
4. Pruebas automatizadas desde la raíz. Preparar con `npm run build` Identity, Cart, Payment, Inventory y Catalog. La primera suite usa PostgreSQL 16 temporal, HTTP/gRPC reales, dobles de consultas auxiliares y entrega programática de eventos. La segunda usa RabbitMQ TLS en Docker y requiere OpenSSL. El ESB usa servidores HTTP locales.

   ```powershell
   node --test apps/esb/test/esb.test.mjs
   node --test tests/integration/saga/integration.mjs
   node --test tests/integration/saga/broker.integration.mjs
   ```

## Despliegue y direcciones de referencia

El [acta del panel](docs/operations/DEPLOY-ADMIN-LIVE-2026-11-13.md) registra la publicación de [Administración](https://viveloecuador-hufhcvg6eah6e2fm.brazilsouth-01.azurewebsites.net/admin) y las verificaciones del 13 de noviembre de 2026. El móvil y Angular de producción apuntan al [Gateway de Azure](https://api-gateway.yellowsky-d7d7b363.brazilsouth.azurecontainerapps.io/health/live) por HTTPS/443. Estas direcciones proceden del repositorio. El estado actual y la versión servida requieren comprobación en el entorno.

1. Preparar Azure CLI autenticada, Docker, permisos de ACR/Container Apps, bases y vhost AMQPS. Revisar grupo, región, VNet y nombres en [deploy.ps1](infrastructure/deployment/azure/deploy.ps1). El script consume archivos .env por servicio y `infrastructure/deployment/azure/.secrets.json` según su cabecera. Configurar también los secretos y URLs de Booking Core en Catalog e Inventory para las salidas habilitadas.
2. Desde la raíz ejecutar `.\infrastructure\deployment\azure\deploy.ps1 -Tag r3-v1` en la suscripción de destino. Para actualizar un servicio usar `-Only ms-inventory` o `-Only ms-catalog`. En una actualización de contratos publicar primero Inventory y después Catalog. Inventory necesita permisos DDL sobre su base. Revisar las revisiones y el ingress HTTP/2 de gRPC antes de cambiar tráfico.
3. Compilar Angular con `npm ci` y `npm run build` en `apps/booking-web`; desde la raíz ejecutar [deploy-frontend.ps1](infrastructure/deployment/azure/deploy-frontend.ps1) para publicar el contenido de `dist/booking-frontend/browser` en App Service. Comprobar carga directa de `/admin`, autenticación y readiness del Gateway. El [workflow de Catalog](.github/workflows/deploy-azure.yml) empaqueta ese servicio a una App Service distinta, `booking-atracciones-api`, usando el secreto `AZURE_WEBAPP_PUBLISH_PROFILE`. El script de Container Apps no publica automáticamente el ESB ni el APK.

Los contenedores anteriores a una reorganización conservan sus montajes. Desde el directorio correcto usar `docker compose up` para recrearlos con la configuración vigente. Conservar el nombre de proyecto y los volúmenes al actualizar PostgreSQL.
