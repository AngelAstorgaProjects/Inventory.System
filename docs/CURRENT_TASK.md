# Unificar los colores de la aplicación

## Objetivo y alcance

Definir todos los colores de la aplicación en un solo lugar, para que cambiar uno no obligue a buscarlo en varios archivos. Incluye quitar el punto final de los títulos y los textos que presentan la aplicación como una demostración o dicen que los datos se guardan en el navegador.

Quedan fuera:

- Cambiar la distribución de las pantallas o la tipografía.
- Conectar Inicio a la API: sigue mostrando datos ficticios.
- Agregar un modo oscuro.

## Punto de partida

| Archivo | Qué definía |
| --- | --- |
| `src/App.tsx` | El tema de Ant Design: color primario, estados, texto, bordes, tablas y botones. |
| `src/App.css` | Los estilos propios, con unos 100 colores escritos directamente. |
| `src/index.css` | El texto y el fondo base, y el contorno del foco. |
| `src/InventoryApp.tsx` | Dos colores escritos en un `style`. |
| `index.html` y `public/manifest.webmanifest` | El color de la barra del navegador y de la app instalada. |

Había dos azules principales: `#244bc3` en el tema y `#2452d6` en los demás archivos, salvo `src/index.css`.

## Decisiones de diseño

- **Fuente única:** los colores se definen en `src/theme.ts`. De ahí los toman el tema de Ant Design y los estilos propios, que los usan como variables CSS, por ejemplo `var(--color-primary)`. No se usan las variables de Ant Design porque solo existen dentro de sus componentes.
- **Azul principal:** `#244bc3`, el que ya tenía el tema.
- **Menos tonos:** los grises, verdes, ámbares y azules casi iguales se reemplazan por un solo tono según su uso.
- **Excepción:** `index.html` y el manifest no pueden leer esas variables. Su color se escribe a mano y una prueba comprueba que coincida.

## Criterios de aceptación

- La aplicación usa un solo azul principal.
- Cambiar `primary` en `src/theme.ts` cambia el color principal en todas las pantallas.
- Ningún otro archivo de `src` tiene colores escritos; una prueba lo comprueba.
- Los títulos no terminan en punto y ninguna pantalla muestra textos de demostración.
- Los textos conservan un contraste legible con su fondo (WCAG AA).

## Cómo comprobar que está listo

1. `pnpm lint`, `pnpm test` y `pnpm build` terminan sin errores.
2. Se revisa cada pantalla en el navegador, en tamaño de escritorio y de celular, incluido el inicio de sesión.
3. Se cambia `primary` de forma temporal y se confirma que no queda ningún elemento con el azul anterior.
