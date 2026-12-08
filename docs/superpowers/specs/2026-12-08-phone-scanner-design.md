# Teléfono como lector de códigos para la venta

**Estado:** aprobado por el dueño el 2026-12-08. Implementado; falta comprobarlo en Render y con teléfonos reales.

## Objetivo

Que el cajero escanee con su teléfono y cada producto aparezca en la venta abierta en la computadora.

Flujo: entra con el mismo usuario en los dos dispositivos, abre **Ventas** en la computadora y **Escanear para venta** en el teléfono. Escanea los productos y cobra en la computadora.

## Alcance

Incluye:

- Una entrada de menú en el teléfono, con la cámara abierta entre lecturas.
- Enviar cada código a la computadora y agregar el producto a la venta actual.

Queda fuera:

- Ver o editar la venta desde el teléfono, o cobrar en él lo enviado.
- Usar usuarios distintos en cada dispositivo.
- Enviar códigos sin conexión. Cada dispositivo sigue vendiendo por separado, como ahora.

No debe pasar:

- Que un código llegue a la venta de otro usuario.
- Que un código atrasado aparezca en una venta posterior.
- Que una sola lectura agregue el producto dos veces.

## Enfoques considerados

| Enfoque | A favor | En contra |
| --- | --- | --- |
| **A. SSE con las conexiones en memoria (elegido por el dueño)** | Llega casi al instante. Sin tabla ni dependencias. | Supone una sola instancia de la API. Un código que no llega se vuelve a escanear. |
| B. Tabla y consulta cada segundo | Conserva los códigos durante una desconexión. | Consultas constantes, limpieza y riesgo de códigos viejos en otra venta. |
| C. SignalR | Incluye la reconexión. | Dependencia nueva para mensajes en un solo sentido. |

El SSE se lee con `apiFetch` y no con `EventSource`, que no permite enviar la cabecera `Authorization`.

## Diseño

Salvo el flujo y el enfoque, lo que sigue son propuestas que se pueden corregir.

### API

| Endpoint | Comportamiento |
| --- | --- |
| `GET /api/sales/scans` | Conexión SSE de la computadora. Envía los códigos del usuario y una señal de vida cada 15 segundos. |
| `POST /api/sales/scans` | Recibe `{ "barcode": "..." }`, obligatorio y de hasta 50 caracteres. Responde `204` si lo entregó a una conexión abierta y `409` (`sale.no_scan_listener`) si no hay ninguna. |

- Ambos usan los permisos actuales de ventas. El usuario sale del token, nunca de la petición.
- Un servicio singleton guarda las conexiones de cada usuario. El código va solo a la pantalla que se abrió al último, aunque otra se reconecte después; si se cierra, vuelve a recibir la anterior.
- La conexión se cierra cuando vence el token con el que se abrió (15 minutos). El cliente se reconecta y `apiFetch` renueva la sesión, así que una sesión inválida no sigue escuchando.
- La respuesta pide a los proxies que no la retengan. Se excluye de las métricas de duración HTTP, porque una conexión de minutos las distorsionaría.

### Computadora

- `SaleRegister` escucha mientras está en pantalla con un turno abierto, y pasa cada código a su función `scan`, que ya busca el producto y avisa si no existe.
- Si la conexión se corta o pasa 45 segundos sin señal, se reconecta tras una espera breve. Un fallo aquí no marca la aplicación como sin conexión ni afecta la venta.
- Si llega un código mientras se cobra o mientras la venta espera confirmación, no se agrega. Todo código del teléfono que no se agrega deja un aviso con su número hasta que se cierra.

### Teléfono

- "Escanear para venta" aparece solo en el menú móvil ("Más"), para administradores y encargados.
- La cámara sigue abierta. Se reutiliza el lector de `BarcodeScanButton`, con un modo continuo; los demás usos no cambian.
- El mismo código se vuelve a leer solo después de dejar de verse alrededor de un segundo. Para sumar otra pieza, se retira y se muestra otra vez. El tiempo se ajusta con un teléfono real.
- La pantalla muestra los últimos códigos y si cada uno se envió. Si falla, dice el motivo; por ejemplo: "Abre Ventas en la computadora con tu usuario".
- A los 10 segundos sin respuesta se cancela el envío, para que no llegue tarde a otra venta.
- No hay reintento automático: si se perdió la respuesta, repetirlo podría agregar el producto dos veces. El aviso pide revisar la venta antes de escanear otra vez.

## Límites conocidos

- "Enviado" significa que la API lo entregó a la conexión, no que el producto se agregó. Si la computadora pierde la red de golpe, un código puede perderse antes de que la API lo note. La venta en la computadora es la que vale.
- Con más de una instancia de la API hará falta un canal compartido, como `LISTEN/NOTIFY` de PostgreSQL.

## Cómo comprobar que está listo

- **API:** el código llega al mismo usuario y no a otro; sin conexión abierta responde `409`; con dos conexiones recibe solo la más reciente y, al cerrarse, la anterior; sin sesión responde `401`; un código vacío o demasiado largo responde `400`.
- **Frontend:** lectura de eventos SSE partidos en varios fragmentos, y lecturas repetidas del mismo código.
- **Primero, en Render:** comprobar que el proxy `/api` entrega los eventos al momento. Si los retiene, se detiene el trabajo y se reconsidera el enfoque B. Requiere un despliegue autorizado por el dueño.
- **Al final, con un teléfono y una computadora:** escanear varios productos, repetir uno, cerrar Ventas y cobrar.

Al implementarlo se agrega un ADR y se actualiza `project-documentation.md`.
