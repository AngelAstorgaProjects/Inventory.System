# ADR-025: Notificaciones push de productos agotados con un service worker solo para push

* **Estado:** Accepted
* **Fecha:** 2026-12-04
* **Autores:** Equipo del proyecto
* **Modifica:** [ADR-019](ADR-019-app-instalable-y-lectura-con-camara.md) (agrega un *service worker*, sin caché)
* **Modificado por:** [ADR-028](ADR-028-ventas-sin-conexion.md) (el *service worker* también guarda los archivos de la aplicación, y el aviso incluye las existencias que quedan por debajo de 0)

## Contexto

Cuando una venta deja un producto en 0 existencias, el administrador debe enterarse para reabastecerlo, aunque no tenga la aplicación abierta. ADR-019 decidió no tener *service worker* para no mostrar versiones viejas, y pidió reconsiderarlo si se necesitaban notificaciones.

## Opciones consideradas

* **Aviso dentro de la aplicación:** sin dependencias, pero solo lo ve quien vende y en ese momento.
* **Web Push con `vite-plugin-pwa`:** trae caché y actualizaciones en segundo plano, que ADR-019 evitó a propósito.
* **Web Push con un *service worker* escrito a mano, solo para `push` y `notificationclick`, y la librería `Lib.Net.Http.WebPush` en el backend** (cifrado y firma VAPID con la criptografía de .NET).

## Decisión

* `public/sw.js` solo muestra la notificación y abre la página al tocarla. No tiene manejador `fetch`: nada se guarda en caché, como pedía ADR-019.
* Solo los administradores se suscriben (`POST /api/notifications/subscriptions`), desde el menú del perfil y con un clic, porque el navegador pide permiso. Cualquier usuario puede borrar su propia suscripción, y la aplicación lo hace al cerrar sesión, para que quien use después ese navegador no reciba los avisos.
* La tabla `push_subscriptions` guarda una fila por navegador (`endpoint` `UNIQUE`). Al enviar se leen solo las de administradores activos, así que quien deja de serlo deja de recibirlas.
* `SaleService` reúne los productos cuyo movimiento de venta deja existencias en 0 y, después de confirmar la transacción, envía una notificación con sus nombres y el folio. El envío no ocurre con bloqueos tomados, y un fallo nunca revierte la venta: `IPushNotifier` no lanza excepciones, solo registra en el log.
* Si el servicio de push responde `404` o `410`, la suscripción venció y se borra. Otros errores se registran y se sigue con las demás. El `endpoint` no se escribe en el log, porque funciona como credencial.
* Las claves VAPID van en la sección `Push` de la configuración (`Subject`, `PublicKey`, `PrivateKey`). Sin claves, la API funciona y no envía nada, y la pantalla no ofrece activar notificaciones. Las pruebas de integración las vacían siempre.

## Consecuencias

* La respuesta de la venta espera a que se envíen las notificaciones; con una tienda y pocos administradores es una espera corta. Si crece, se pasa a una cola en segundo plano.
* Una notificación que falla no se reintenta.
* En iPhone las notificaciones solo funcionan con la aplicación instalada en la pantalla de inicio (iOS 16.4 o posterior). Como la cámara, necesitan `https` o `localhost`.
* Cada entorno necesita su par de claves. Se generan, por ejemplo, con Node:
  `node -e "const e=require('crypto').createECDH('prime256v1');e.generateKeys();console.log(e.getPublicKey('base64url'),e.getPrivateKey('base64url'))"`.
  En el despliegue se configuran como variables `Push__Subject`, `Push__PublicKey` y `Push__PrivateKey`. Cambiar las claves invalida las suscripciones existentes.

## Referencias

* [ADR-019](ADR-019-app-instalable-y-lectura-con-camara.md)
* [ADR-024](ADR-024-venta-en-una-transaccion-y-folio-con-secuencia.md)
