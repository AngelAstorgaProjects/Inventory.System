import { apiRequest, jsonBody } from "../../shared/api/apiRequest.ts";

const notifications = "/api/notifications";

// Null when the server has no push keys
export function getPushPublicKey() {
  return apiRequest<{ publicKey: string | null }>(`${notifications}/public-key`);
}

// subscription is PushSubscription.toJSON(): { endpoint, keys: { p256dh, auth } }
export function savePushSubscription(subscription: PushSubscriptionJSON) {
  return apiRequest<void>(`${notifications}/subscriptions`, jsonBody("POST", subscription));
}

export function deletePushSubscription(endpoint: string) {
  return apiRequest<void>(`${notifications}/subscriptions`, jsonBody("DELETE", { endpoint }));
}
