import assert from "node:assert/strict";
import { createHash, createHmac } from "node:crypto";
import { mkdtempSync, rmSync, rmdirSync } from "node:fs";
import { createServer } from "node:http";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { test } from "node:test";
import { GET, POST } from "../server/api/handler";
import { handlePurchaseDelivery } from "@/server/queue/purchase-jobs";
import { storage, transact } from "../server/storage/store";

test("queues purchases, protects checkout status, and awards each order once", async t => {
  const dir = mkdtempSync(join(tmpdir(), "loyalty-queue-test-"));
  const cwd = process.cwd();
  const jobs = new Map<string, string>();
  const messages = new Map<string, string>();
  let publishUnavailable = false;
  const server = createServer(async (req, res) => {
    const parts: Buffer[] = [];
    for await (const chunk of req) parts.push(chunk);
    const body = Buffer.concat(parts).toString();
    res.setHeader("Content-Type", "application/json");
    if (req.url?.startsWith("/v2/enqueue/")) {
      if (publishUnavailable) {
        res.statusCode = 503;
        return res.end(JSON.stringify({ error: "Unavailable" }));
      }
      assert.equal(req.headers["upstash-failure-callback"], "https://checkout.example/api/queue/purchases/failed");
      const id = String(req.headers["upstash-deduplication-id"]);
      messages.set(id, body);
      return res.end(JSON.stringify({ messageId: id }));
    }
    const commands = JSON.parse(body) as string[][];
    assert.equal(req.url, "/pipeline");
    assert.equal(commands.length, 1);
    const [command, first, second, third, fourth] = commands[0];
    let result: string | null = null;
    if (command === "set" && !jobs.has(first)) {
      jobs.set(first, second);
      result = "OK";
    }
    if (command === "get") result = jobs.get(first) ?? null;
    if (command === "eval" && JSON.parse(jobs.get(third) ?? "null")?.status === "pending") {
      jobs.set(third, fourth);
      result = "OK";
    }
    if (result !== null && req.headers["upstash-encoding"] === "base64")
      result = Buffer.from(result).toString("base64");
    res.end(JSON.stringify([{ result }]));
  });
  await new Promise<void>(resolve => server.listen(0, "127.0.0.1", resolve));
  t.after(() => {
    server.closeAllConnections();
    server.close();
    process.chdir(cwd);
    rmSync(join(dir, "loyalty-demo.json"), { force: true });
    rmdirSync(dir);
  });
  const address = server.address();
  assert.ok(address && typeof address !== "string");
  const local = "http://127.0.0.1:" + address.port;
  const secret = "local-signing-key-for-synthetic-purchase-tests";
  Object.assign(process.env, {
    LOYALTY_DEMO: "1", GOOGLE_SHEETS_ID: "test-sheet",
    LOYALTY_QUEUE_ORIGIN: "https://checkout.example", QSTASH_TOKEN: "test-qstash-token",
    QSTASH_URL: local, QSTASH_CURRENT_SIGNING_KEY: secret, QSTASH_NEXT_SIGNING_KEY: secret,
    UPSTASH_REDIS_REST_URL: local, UPSTASH_REDIS_REST_TOKEN: "test-redis-token",
  });
  delete process.env.VERCEL;
  process.chdir(dir);
  const apiKey = "00000000-0000-4000-8000-00000000000a";
  await transact(storage(), state => {
    state.systems.push({ systemId: "shop", displayName: "Shop", apiKey, createdAt: "", lastApiKeyRotatedAt: null });
    state.rules.push({ id: 1, systemId: "shop", eventKey: "PURCHASE", calculationType: "Percentage", value: 10, status: "Published", publishedAt: null });
    return { changed: true, value: undefined };
  });

  const origin = "https://checkout.example";
  const headers = { "x-system-id": "shop", "x-api-key": apiKey };
  const sale = { externalUserId: "customer-123", fullName: "Alex Rivera", eventKey: "PURCHASE", customerAmount: 750, referenceId: "order-123" };
  const submit = (input: object, async = true) => {
    const segments = async ? ["events", "process", "async"] : ["events", "process"];
    return POST(new Request(origin + "/api/v1/" + segments.join("/"), { method: "POST", headers, body: JSON.stringify(input) }),
      { params: Promise.resolve({ segments }) });
  };
  const poll = (jobId: string, token: string) => GET(new Request(origin + "/api/v1/jobs/" + jobId, {
    headers: { Authorization: "Bearer " + token },
  }), { params: Promise.resolve({ segments: ["jobs", jobId] }) });
  const deliver = (body: string, exhausted = false) => {
    const url = origin + "/api/queue/purchases" + (exhausted ? "/failed" : "");
    const encode = (value: object) => Buffer.from(JSON.stringify(value)).toString("base64url");
    const token = encode({ alg: "HS256" }) + "." + encode({
      iss: "Upstash", sub: url, exp: Math.floor(Date.now() / 1000) + 60,
      body: createHash("sha256").update(body).digest("base64url"),
    });
    const signature = token + "." + createHmac("sha256", secret).update(token).digest("base64url");
    return handlePurchaseDelivery(new Request(url, { method: "POST", body, headers: { "upstash-signature": signature } }), exhausted);
  };

  publishUnavailable = true;
  assert.equal((await submit(sale)).status, 503);
  publishUnavailable = false;
  const received = await submit(sale);
  assert.equal(received.status, 202);
  assert.equal(received.headers.get("Retry-After"), "3");
  const job = await received.json();
  assert.equal((await submit(sale).then(r => r.json())).jobId, job.jobId);
  assert.equal(messages.size, 1);
  assert.equal((await submit({ ...sale, customerAmount: 100 })).status, 409);
  assert.equal((await poll(job.jobId, "b".repeat(43))).status, 404);
  const pending = await poll(job.jobId, job.statusToken).then(r => r.json());
  assert.deepEqual(pending, { jobId: job.jobId, status: "pending" });
  assert.equal((await storage().read()).state.ledger.length, 0);

  const message = messages.get(job.jobId)!;
  const unsigned = await handlePurchaseDelivery(new Request(origin + "/api/queue/purchases", { method: "POST", body: message }));
  assert.equal(unsigned.status, 401);
  assert.equal((await deliver(message)).status, 204);
  assert.equal((await deliver(message)).status, 204);
  assert.equal((await deliver(JSON.stringify({ sourceBody: Buffer.from(message).toString("base64") }), true)).status, 204);
  assert.deepEqual(await poll(job.jobId, job.statusToken).then(r => r.json()), { jobId: job.jobId, status: "succeeded", currentBalance: 75 });
  assert.deepEqual(await submit(sale, false).then(r => r.json()), { currentBalance: 75 });
  assert.equal((await storage().read()).state.ledger.length, 1);

  const invalid = await submit({ ...sale, eventKey: "UNKNOWN", referenceId: "order-124" }).then(r => r.json());
  assert.equal((await deliver(messages.get(invalid.jobId)!)).status, 204);
  assert.equal((await poll(invalid.jobId, invalid.statusToken).then(r => r.json())).status, "failed");

  const timedOut = await submit({ ...sale, referenceId: "order-125" }).then(r => r.json());
  const sourceBody = Buffer.from(messages.get(timedOut.jobId)!).toString("base64");
  assert.equal((await deliver(JSON.stringify({ sourceBody }), true)).status, 204);
  assert.equal((await poll(timedOut.jobId, timedOut.statusToken).then(r => r.json())).status, "unconfirmed");
});
