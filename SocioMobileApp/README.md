# Vívelo Ecuador para Android

Cliente .NET 10 MAUI del Sistema de Atracciones. El catálogo es público. La compra y el historial requieren la cuenta del comprador. La compra utiliza el carrito de esa cuenta y el pago simulado de la Saga. La pantalla de compra pide confirmación antes de sustituir su contenido.

## Operaciones del cliente

Las rutas son relativas a la base HTTPS del Gateway, configurada en `Api.cs` con el prefijo `/api/v1/`.

| Método y ruta | Datos enviados | Respuesta utilizada |
|---|---|---|
| GET `catalog/atracciones` | `page`, `limit` | Atracciones y, cuando existe, `metadata.total_pages` |
| GET `catalog/atracciones/{id}` | ID del catálogo | Detalle de la atracción |
| GET `catalog/atracciones/{id}/disponibilidad` | `fecha`, `personas` | `horarios` con hora, disponibilidad y cupos |
| DELETE `cart` | Sesión del comprador | Confirmación HTTP |
| POST `cart/items` | `attractionId`, `date`, `timeSlot`, `slotId`, `adults`, `children` | Confirmación HTTP |
| POST `cart/checkout` | Objeto vacío y clave de idempotencia | `reservationId` para consultar la Saga |
| GET `cart/reservations` | Sesión del comprador | Lista de sus reservas |
| GET `cart/reservations/{id}` | UUID de la reserva | Estado y datos del comprobante |
| POST `cart/reservations/{id}/cancel` | Objeto vacío y clave de idempotencia | Resultado HTTP seguido de una consulta del estado |

La sesión usa `auth/login`, `auth/me`, `auth/refresh` y `auth/logout`. El dispositivo guarda los tokens y el intento de compra pendiente en SecureStorage. Desde **Mis reservas** se puede recuperar el intento después de una interrupción.

## Compilación

Desde la carpeta del proyecto, con el workload de MAUI Android y los SDK de Java y Android configurados:

```powershell
dotnet restore
dotnet build -f net10.0-android
dotnet publish -f net10.0-android -c Release -p:AndroidPackageFormat=apk
```

El APK instalable se encuentra en `bin/Release/net10.0-android/publish/` con sufijo `-Signed.apk`.
