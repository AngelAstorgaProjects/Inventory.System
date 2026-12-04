import { deletePushSubscription, getPushPublicKey, savePushSubscription } from "./notificationsApi.ts";

export const pushSupported = () =>
  typeof window !== "undefined" && "serviceWorker" in navigator && "PushManager" in window && "Notification" in window;

// The VAPID public key comes in base64url; pushManager.subscribe takes its bytes
export function base64UrlToBytes(text: string) {
  const base64 = (text + "=".repeat((4 - (text.length % 4)) % 4)).replace(/-/g, "+").replace(/_/g, "/");
  return Uint8Array.from(atob(base64), (char) => char.charCodeAt(0));
}

// Asks permission, subscribes this browser and saves it in the API. Must run from a click: browsers ignore the prompt otherwise.
export async function enablePushNotifications() {
  const { publicKey } = await getPushPublicKey();
  if (!publicKey) throw new Error("Las notificaciones no están configuradas en el servidor.");
  if ((await Notification.requestPermission()) !== "granted")
    throw new Error("Permite las notificaciones de este sitio en la configuración del navegador.");

  const registration = await navigator.serviceWorker.register("/sw.js");
  await navigator.serviceWorker.ready;
  const subscription =
    (await registration.pushManager.getSubscription()) ??
    (await registration.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: base64UrlToBytes(publicKey) }));
  await savePushSubscription(subscription.toJSON());
}

// On sign out, so the next user of this browser does not get the previous one's notifications. Never throws.
export async function disablePushNotifications() {
  try {
    if (!pushSupported()) return;
    const subscription = await (await navigator.serviceWorker.getRegistration())?.pushManager.getSubscription();
    if (!subscription) return;
    await deletePushSubscription(subscription.endpoint).catch(() => undefined);
    await subscription.unsubscribe();
  } catch {
    // Sign out goes on even if the browser refuses
  }
}
