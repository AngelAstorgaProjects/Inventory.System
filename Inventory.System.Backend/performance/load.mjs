// Five users working at once for a minute (RNF-007). Started by run.sh, which prepares the API and its data.
import { randomInt, randomUUID } from "node:crypto";
import { request } from "node:http";
import { setTimeout as sleep } from "node:timers/promises";

const api = new URL(process.argv[2]);
const users = 5;
const durationMs = 60_000;
// Below the API limit of 300 requests per minute per user
const pauseMs = 250;
const limits = { login: 2000, products: 1000, sale: 1000, export: 10_000 };
const times = { login: [], products: [], sale: [], export: [] };
const failures = [];

function send(method, path, { token, body, from } = {}) {
  return new Promise((resolve, reject) => {
    const payload = body && JSON.stringify(body);
    const headers = {
      ...(token && { Authorization: `Bearer ${token}` }),
      ...(payload && { "Content-Type": "application/json", "Content-Length": Buffer.byteLength(payload) }),
    };
    const req = request(new URL(path, api), { method, headers, localAddress: from }, (res) => {
      const chunks = [];
      res.on("data", (chunk) => chunks.push(chunk));
      res.on("end", () => resolve({ status: res.statusCode, body: Buffer.concat(chunks) }));
      res.on("error", reject);
    });
    req.on("error", reject);
    req.setTimeout(30_000, () => req.destroy(new Error("No answer in 30 s")));
    req.end(payload);
  });
}

async function measure(operation, expected, ...args) {
  const start = performance.now();
  try {
    const response = await send(...args);
    if (response.status !== expected) throw new Error(`HTTP ${response.status} ${response.body.toString().slice(0, 200)}`);
    return response.body;
  } catch (error) {
    failures.push(`${operation}: ${error.message}`);
  } finally {
    times[operation].push(performance.now() - start);
  }
}

// The API allows 5 logins per minute per IP: each round uses its own loopback address
const tokens = [];
for (let round = 1; round <= 8; round++) {
  await Promise.all(Array.from({ length: users }, async (_, index) => {
    const body = { username: `perf${index + 1}`, password: "Perf-password-1" };
    const answer = await measure("login", 200, "POST", "/api/auth/login", { body, from: `127.0.0.${round + 1}` });
    if (answer) tokens[index] = JSON.parse(answer).accessToken;
  }));
}
if (tokens.filter(Boolean).length < users) throw new Error(`Login failed: ${failures[0]}`);

const shift = await send("POST", "/api/cash/shifts", { token: tokens[0], body: { openingBalance: 0 } });
if (shift.status !== 201) throw new Error(`The shift did not open: HTTP ${shift.status}`);

const end = performance.now() + durationMs;

async function work(token) {
  while (performance.now() < end) {
    // A different product each time, by barcode or by page, as the sales and the products screens do
    const barcode = "750" + String(randomInt(1, 5001)).padStart(10, "0");
    const query = randomInt(2) ? `search=${barcode}` : `page=${randomInt(1, 501)}&search=Producto`;
    const page = await measure("products", 200, "GET", `/api/products?${query}`, { token });
    await sleep(pauseMs);

    const items = page ? JSON.parse(page).items.slice(0, 3) : [];
    if (items.length === 0) {
      failures.push(`products: no results for ${query}`);
      continue;
    }
    const total = items.reduce((sum, item) => sum + item.unitPrice, 0);
    await measure("sale", 201, "POST", "/api/sales", {
      token,
      body: { id: randomUUID(), items: items.map((item) => ({ productId: item.id, quantity: 1 })), expectedTotal: total, amountReceived: total },
    });
    await sleep(pauseMs);
  }
}

// While the others sell, one user also exports the 50,000 movements of January
async function exportReports(token) {
  for (let count = 0; count < 5; count++) {
    await measure("export", 200, "GET", "/api/inventory/movements/export?from=2026-01-01T00:00:00Z&to=2026-02-01T00:00:00Z&timeZone=UTC", { token });
    await sleep(5000);
  }
}

await Promise.all([...tokens.map(work), exportReports(tokens[0])]);

const percentile = (sorted, p) => sorted[Math.ceil(sorted.length * p) - 1];
let passed = failures.length === 0;
console.table(Object.entries(times).map(([operation, values]) => {
  const sorted = values.sort((a, b) => a - b);
  const p95 = percentile(sorted, 0.95);
  const ok = p95 <= limits[operation];
  passed &&= ok;
  return { operation, requests: sorted.length, "p50 ms": Math.round(percentile(sorted, 0.5)), "p95 ms": Math.round(p95), "max ms": Math.round(sorted.at(-1)), "limit p95 ms": limits[operation], result: ok ? "PASSED" : "FAILED" };
}));
console.log(`Failed requests: ${failures.length}`);
for (const failure of failures.slice(0, 10)) console.log(failure);
console.log(passed ? "PASSED" : "FAILED");
process.exitCode = passed ? 0 : 1;
