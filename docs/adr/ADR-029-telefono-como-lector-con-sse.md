# ADR-029: Teléfono como lector de códigos de la venta con SSE

* **Estado:** Accepted
* **Fecha:** 2026-12-08
* **Autores:** Equipo del proyecto

## Contexto

El cajero arma la venta en la computadora y quiere leer los códigos de barras con la cámara de su teléfono. La venta en curso solo existe en la pantalla de la computadora, y los dos dispositivos usan sesiones distintas del mismo usuario.

## Opciones consideradas

* **SSE con las conexiones en memoria:** los códigos llegan casi al instante, sin tabla ni dependencias. Supone una sola instancia de la API, y un código que no llega se vuelve a escanear.
* **Tabla de códigos y consulta cada segundo:** conserva los códigos durante una desconexión. Agrega consultas constantes y limpieza, y un código viejo podría aparecer en otra venta.
* **SignalR:** incluye la reconexión, pero agrega una dependencia al frontend para mensajes en un solo sentido.

## Decisión

Se usa la primera opción:

* El teléfono envía cada código a `POST /api/sales/scans`. La API lo pasa a la conexión abierta con `GET /api/sales/scans` por el mismo usuario, que sale del token. No se guarda nada.
* Si hay varias pantallas de Ventas, recibe la que se abrió al último. Si se cierra, vuelve a recibir la anterior. Al conectar, la API indica la hora de apertura (`openedAt`) y la pantalla la envía al reconectarse, para conservar su lugar. Sin ninguna, la API responde `409` (`sale.no_scan_listener`) y el teléfono lo muestra.
* La conexión se lee con `fetch`, porque `EventSource` no permite enviar la cabecera `Authorization` y el token no debe ir en la URL.
* La API envía una señal cada 15 segundos. El cliente se reconecta tras 45 segundos sin datos o al cerrarse la conexión, con esperas de 1 a 30 segundos.
* La conexión dura hasta que la API deja de aceptar el token, incluido el margen de reloj. Así, al reconectarse hay que renovar la sesión.
* La computadora escucha solo con Ventas en pantalla y un turno abierto. Mientras se cobra o la venta espera confirmación, el código no se agrega. Todo código del teléfono que no se agrega deja un aviso con su número hasta que se cierra.
* La pantalla "Escanear para venta" aparece solo en el menú móvil. La cámara sigue abierta, y un código vuelve a contar después de 1 segundo sin verse. Cada lectura que cuenta suena con un beep, antes de saber si llegó.
* El teléfono no reintenta solo: si se perdió la respuesta, repetir el envío agregaría otra pieza. A los 10 segundos cancela la petición, para que no llegue tarde a otra venta.

## Consecuencias

* "Enviado" significa que la API entregó el código a la conexión, no que el producto se agregó. Un código inexistente se avisa en la computadora, y uno enviado justo cuando ella pierde la red puede perderse.
* Con más de una instancia de la API hará falta un canal compartido, como `LISTEN/NOTIFY` de PostgreSQL.
* El proxy de entrada debe entregar los eventos sin retenerlos. El de los sitios estáticos de Render no lo hace: el 2026-12-08 no entregó ni las cabeceras en 45 segundos. Para esos casos, `VITE_SCANS_ORIGIN` hace que la computadora escuche directamente en la API. Solo `GET /api/sales/scans` permite CORS, para los orígenes de `Auth:AllowedOrigins` y sin cookies. Con un proxy que no retenga los eventos, la variable se deja vacía. La conexión directa se comprobó en Render el mismo día.
* Las conexiones abiertas no cuentan en las métricas de duración HTTP.

## Referencias

* [ADR-010: Manejo de la sesión en el frontend](ADR-010-sesion-en-el-frontend.md)
* [ADR-019: App instalable y lectura con cámara](ADR-019-app-instalable-y-lectura-con-camara.md)
* [Diseño](../superpowers/specs/2026-12-08-phone-scanner-design.md)
