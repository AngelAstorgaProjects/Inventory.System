// Opens the app without a connection (ADR-028) and shows the push notifications (ADR-025).

// The build writes here the files of the app (buildFiles.ts). Empty in development: nothing is cached
const build = /* BUILD */ { version: "", files: [] };
const cacheName = "app-" + build.version;
const pageTimeoutMs = 3000;

// No skipWaiting: an open tab keeps the files of its version until it is closed
self.addEventListener("install", (event) => {
  event.waitUntil(
    // reload: never save a copy the browser had from before this version
    caches.open(cacheName).then((cache) => cache.addAll(build.files.map((file) => new Request(file, { cache: "reload" })))),
  );
});

self.addEventListener("activate", (event) => {
  event.waitUntil(
    caches
      .keys()
      .then((names) => Promise.all(names.filter((name) => name.startsWith("app-") && name !== cacheName).map((name) => caches.delete(name))))
      .then(() => self.clients.claim()),
  );
});

// The page of the network, so an update is never hidden. The saved one when there is no answer, it is slow or the server fails
async function page(request) {
  let timer;
  try {
    const timeout = new Promise((_, reject) => {
      timer = setTimeout(() => reject(new Error("timeout")), pageTimeoutMs);
    });
    const response = await Promise.race([fetch(request), timeout]);
    if (response.status < 500) return response;
    return (await caches.match("/")) ?? response;
  } catch {
    return (await caches.match("/")) ?? fetch(request);
  } finally {
    clearTimeout(timer);
  }
}

// The API is never cached
self.addEventListener("fetch", (event) => {
  const { request } = event;
  const url = new URL(request.url);
  if (!build.files.length || request.method !== "GET" || url.origin !== self.location.origin || url.pathname.startsWith("/api/")) return;
  if (request.mode === "navigate") event.respondWith(page(request));
  else if (build.files.includes(url.pathname)) event.respondWith(caches.match(request).then((saved) => saved ?? fetch(request)));
});

self.addEventListener("push", (event) => {
  const { title, body, url } = event.data?.json() ?? {};
  event.waitUntil(
    self.registration.showNotification(title ?? "EasySell", {
      body,
      icon: "/icons/icon-192.png",
      badge: "/icons/favicon-64.png",
      data: { url: url ?? "/" },
    }),
  );
});

// Tapping the notification brings an open tab of the app to the page, or opens one
self.addEventListener("notificationclick", (event) => {
  event.notification.close();
  const url = new URL(event.notification.data.url, self.location.origin).href;
  event.waitUntil(
    self.clients.matchAll({ type: "window", includeUncontrolled: true }).then((windows) => {
      const open = windows.find((window) => new URL(window.url).origin === self.location.origin);
      return open ? open.navigate(url).then((window) => window?.focus()) : self.clients.openWindow(url);
    }),
  );
});
