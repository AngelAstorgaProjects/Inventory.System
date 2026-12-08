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

## Phone as barcode reader

With the same user on both devices, "Escanear para venta" (only in the phone menu) sends each barcode to the sale open on the computer ([ADR-029](../docs/adr/ADR-029-telefono-como-lector-con-sse.md)). The code is in `src/features/sales/scan/`.

If the proxy that serves `/api` holds server-sent events, as Render static sites do, build with `VITE_SCANS_ORIGIN` set to the origin of the API, without a trailing slash. Only the connection that listens to the scans uses it, and `Auth:AllowedOrigins` of the API must have the origin of the frontend.

## Offline sales

Only sales work without a connection ([ADR-028](../docs/adr/ADR-028-ventas-sin-conexion.md)). `src/features/offline/` has the device database and the queue of pending sales, and the build adds the list of files to save to `sw.js`. In development nothing is saved: to try it, run `pnpm build` and `pnpm preview`.
