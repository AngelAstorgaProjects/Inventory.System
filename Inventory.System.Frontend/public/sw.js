// Only for push notifications (ADR-025). There is no fetch handler: nothing is cached, so the app never shows an old version.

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
