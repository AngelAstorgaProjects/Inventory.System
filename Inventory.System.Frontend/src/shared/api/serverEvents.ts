export type ServerEvent = { event: string; data: string };

// Reads server-sent events from a fetch response: EventSource cannot send the access token.
// Only the fields that the API uses, "event" and one line of "data".
export async function* readServerEvents(body: ReadableStream<Uint8Array>): AsyncGenerator<ServerEvent> {
  const reader = body.getReader();
  const decoder = new TextDecoder();
  let text = "";
  let current: ServerEvent = { event: "message", data: "" };
  try {
    for (;;) {
      const { done, value } = await reader.read();
      if (done) return;
      // A chunk can end in the middle of a line: the rest waits for the next one
      const lines = (text + decoder.decode(value, { stream: true })).split("\n");
      text = lines.pop()!;
      for (const line of lines.map((item) => item.replace(/\r$/, ""))) {
        if (line.startsWith("event: ")) current.event = line.slice(7);
        else if (line.startsWith("data: ")) current.data = line.slice(6);
        else if (!line) {
          yield current;
          current = { event: "message", data: "" };
        }
      }
    }
  } finally {
    // A connection that already failed has nothing to cancel
    reader.cancel().catch(() => undefined);
  }
}
