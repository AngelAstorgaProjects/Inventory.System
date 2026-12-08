# ADR-019: App instalable y lectura de códigos de barras con la cámara

* **Estado:** Accepted
* **Fecha:** 2026-12-04
* **Autores:** Equipo del proyecto
* **Modificado por:** [ADR-028](ADR-028-ventas-sin-conexion.md) (los archivos de la aplicación se guardan en caché) y [ADR-029](ADR-029-telefono-como-lector-con-sse.md) (una pantalla lee de forma continua, sin cerrar la cámara)

## Contexto

El encargado de mostrador usa la aplicación desde el celular y necesita leer el código de barras de un producto para buscarlo o registrarlo. Se pidió que la aplicación se pueda instalar, pero sin funcionalidad PWA adicional por ahora (sin trabajo sin conexión).

## Opciones consideradas

* **Instalación:** un manifest solo, o un manifest con *service worker* (`vite-plugin-pwa`). El *service worker* permitiría caché y uso sin conexión, pero puede mostrar una versión o datos viejos y exige manejar actualizaciones.
* **Lectura:** un lector de mano USB o Bluetooth (escribe como un teclado; no requiere código), el `BarcodeDetector` del navegador (sin dependencias, pero no existe en Safari ni Firefox) o una librería como ZXing (funciona en todos los navegadores; agrega peso).

## Decisión

* **Instalable solo con manifest:** `public/manifest.webmanifest` con íconos (incluido uno *maskable*), etiquetas para iPhone en `index.html` y capturas `wide` y `narrow` para la ventana de instalación. No hay *service worker*: nada se guarda en caché.
* **Cámara con `@zxing/browser`:** se carga bajo demanda la primera vez que se escanea. Pide la cámara trasera a 1280×720 como ideal, busca solo EAN-13, EAN-8, UPC-A, UPC-E y Code 128 con `TRY_HARDER`, y devuelve el primer código que lee, sin tomar foto.
* `BarcodeScanButton` abre la cámara en un modal; cada lectura crea su propio `<video>`, porque detener un lector limpia su video. `BarcodeInput` es un campo de texto con ese botón para los formularios.
* Los lectores de mano siguen funcionando en cualquier campo de búsqueda, sin cambios.

## Consecuencias

* La cámara y la instalación solo funcionan con `https` o en `localhost`; para probar desde un celular hace falta el despliegue o un certificado en desarrollo.
* En iPhone la aplicación se instala desde Safari con *Compartir → Agregar a inicio*.
* Las cámaras de laptop, con enfoque fijo, pueden no leer códigos pequeños; el uso previsto es el celular o un lector de mano.
* Al cambiar mucho una vista principal, las capturas del manifest deben volver a tomarse con el mismo tamaño declarado.

## Criterios para reconsiderar la decisión

Reevaluar si se necesita vender sin conexión, notificaciones o actualizaciones en segundo plano, o si `BarcodeDetector` llega a todos los navegadores objetivo.
