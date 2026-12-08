import { createHash } from "node:crypto";
import { readdir, readFile, writeFile } from "node:fs/promises";
import { join } from "node:path";
import type { Plugin } from "vite";

type Build = { version: string; files: string[] };

const placeholder = /\/\* BUILD \*\/ .*;/;

export function withBuildFiles(source: string, build: Build) {
  if (!placeholder.test(source)) throw new Error("sw.js has no /* BUILD */ line to fill in.");
  return source.replace(placeholder, () => `${JSON.stringify(build)};`);
}

// Writes into dist/sw.js the files the app needs to open without a connection.
// The version comes from their content, so every deploy with changes makes the browser install a new worker.
export function buildFiles(): Plugin {
  let outDir = "dist";
  return {
    name: "build-files",
    apply: "build",
    configResolved: (config) => {
      outDir = join(config.root, config.build.outDir);
    },
    async closeBundle() {
      const entries = await readdir(outDir, { recursive: true, withFileTypes: true });
      const paths = entries
        .filter((entry) => entry.isFile())
        .map((entry) => join(entry.parentPath, entry.name).slice(outDir.length).replaceAll("\\", "/"))
        // The screenshots are only for the install dialog
        .filter((path) => path !== "/sw.js" && !path.startsWith("/screenshots/"))
        .sort();
      const hash = createHash("sha256");
      for (const path of paths) hash.update(path).update(await readFile(join(outDir, path)));

      const worker = join(outDir, "sw.js");
      // "/" instead of /index.html: some hosts redirect the second one, and a redirect cannot answer a page
      const files = paths.map((path) => (path === "/index.html" ? "/" : path));
      await writeFile(worker, withBuildFiles(await readFile(worker, "utf8"), { version: hash.digest("hex").slice(0, 16), files }));
    },
  };
}
