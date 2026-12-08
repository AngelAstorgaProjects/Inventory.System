# Inventory System Frontend

React + TypeScript + Vite, with Ant Design components.

## Development

```sh
pnpm install
pnpm dev
```

```sh
pnpm lint
pnpm build
```

## Visual style

Every color is defined in `src/theme.ts`: royal blue (`#244bc3`), white surfaces, soft borders, and 8 px control radii. The Ant Design theme and the stylesheets both take their colors from it, the stylesheets as variables such as `var(--color-primary)`. `index.html` and `public/manifest.webmanifest` repeat the primary and background colors, and a test checks that they match. Page styles are in `src/App.css`; base styles are in `src/index.css`.

Each module is in its own folder in `src/features/`, and every screen reads its data from the API.

## Offline sales

Only sales work without a connection ([ADR-028](../docs/adr/ADR-028-ventas-sin-conexion.md)). `src/features/offline/` has the device database and the queue of pending sales, and the build adds the list of files to save to `sw.js`. In development nothing is saved: to try it, run `pnpm build` and `pnpm preview`.
