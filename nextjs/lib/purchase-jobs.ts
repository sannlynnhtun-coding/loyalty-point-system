import { Client, Receiver } from "@upstash/qstash";
import { Redis } from "@upstash/redis";
import { createHash, randomBytes } from "node:crypto";
import { z } from "zod";
import { constantEqual } from "./auth";
import { ApiError, requireCondition } from "./errors";
import { eventSchema, findAccount, processEvent } from "./loyalty";
import { storage, transact } from "./store";

const digest = (value: string) => createHash("sha256").update(value).digest("hex");
const lifetime = 7 * 24 * 60 * 60;
const callbackPath = "/api/queue/purchases";
const jobIdSchema = z.string().regex(/^[a-f0-9]{64}$/);
const messageSchema = z.object({ jobId: jobIdSchema });

export const purchaseInput = eventSchema.safeExtend({
  referenceId: z.string().max(100).refine(value => value.trim().length > 0, "Enter an order reference."),
}).refine(input => input.customerAmount !== undefined || input.eventValue !== undefined, {
  path: ["customerAmount"], message: "Enter the purchase amount.",
});

type Purchase = z.infer<typeof purchaseInput>;
type Outcome =
  | { status: "succeeded"; currentBalance: number }
  | { status: "failed" | "unconfirmed"; error: string };
type Job = {
  systemId: string;
  fingerprint: string;
  statusToken: string;
} & ({ status: "pending"; input: Purchase } | Outcome);

function configuration() {
  const redisUrl = process.env.UPSTASH_REDIS_REST_URL ?? process.env.KV_REST_API_URL;
  const redisToken = process.env.UPSTASH_REDIS_REST_TOKEN ?? process.env.KV_REST_API_TOKEN;
  const { QSTASH_TOKEN: queueToken, QSTASH_CURRENT_SIGNING_KEY: currentSigningKey,
    QSTASH_NEXT_SIGNING_KEY: nextSigningKey, LOYALTY_QUEUE_ORIGIN: origin,
    GOOGLE_SHEETS_ID: sheetId } = process.env;
  requireCondition(redisUrl && redisToken && queueToken && currentSigningKey && nextSigningKey && origin && sheetId,
    503, "The purchase queue is not configured.");
  return {
    redis: new Redis({ url: redisUrl, token: redisToken, signal: () => AbortSignal.timeout(5000) }),
    queue: new Client({ token: queueToken, retry: false }).queue({ queueName: "loyalty-purchases-" + digest(sheetId).slice(0, 24) }),
    receiver: new Receiver({ currentSigningKey, nextSigningKey }),
    url: new URL(callbackPath, origin).href,
  };
}

const jobKey = (jobId: string) => "loyalty:purchase-job:" + jobId;
const fingerprint = (purchase: Purchase) => digest(JSON.stringify(purchase, (_key, value: unknown) =>
  value && typeof value === "object" && !Array.isArray(value)
    ? Object.fromEntries(Object.entries(value).sort(([left], [right]) => left < right ? -1 : left > right ? 1 : 0))
    : value));

function view(jobId: string, job: Job) {
  switch (job.status) {
    case "pending": return { jobId, status: job.status };
    case "succeeded": return { jobId, status: job.status, currentBalance: job.currentBalance };
    default: return { jobId, status: job.status, error: job.error };
  }
}

export async function enqueuePurchase(systemId: string, input: Purchase) {
  const { redis, queue, url } = configuration();
  const jobId = digest(JSON.stringify([systemId, input.eventKey, input.referenceId]));
  const key = jobKey(jobId);
  const { eventValue, ...purchase } = input;
  const normalized = { ...purchase, customerAmount: input.customerAmount ?? eventValue };
  const entry: Job = {
    systemId, fingerprint: fingerprint(normalized), status: "pending", input: normalized,
    statusToken: randomBytes(32).toString("base64url"),
  };

  const created = await redis.set(key, entry, { nx: true, ex: lifetime });
  const job = created ? entry : await redis.get<Job>(key);
  requireCondition(job, 503, "Could not read the purchase job. Retry with the same referenceId.");
  requireCondition(job.fingerprint === entry.fingerprint, 409, "This order reference already has a different purchase request.");
  if (job.status === "pending") {
    // Re-publish on retries so a failed or ambiguous publish cannot strand the job.
    await queue.enqueueJSON({
      url, body: { jobId }, deduplicationId: jobId,
      failureCallback: url + "/failed", timeout: "60s",
    });
  }
  return { ...view(jobId, job), statusToken: job.statusToken, statusUrl: "/api/v1/jobs/" + jobId };
}

export async function purchaseStatus(jobId: string, statusToken: string) {
  const { redis } = configuration();
  const key = jobIdSchema.safeParse(jobId);
  const job = key.success ? await redis.get<Job>(jobKey(key.data)) : null;
  requireCondition(job && constantEqual(job.statusToken, statusToken), 404, "Purchase job not found.");
  return view(jobId, job);
}

async function settle(redis: Redis, jobId: string, job: Job, outcome: Outcome) {
  const updated: Job = {
    systemId: job.systemId, fingerprint: job.fingerprint, statusToken: job.statusToken, ...outcome,
  };
  // A retry or late callback must not replace an already recorded final outcome.
  await redis.eval(`
    local job = redis.call("GET", KEYS[1])
    if job and cjson.decode(job).status == "pending" then
      return redis.call("SET", KEYS[1], ARGV[1], "KEEPTTL")
    end
  `, [jobKey(jobId)], [JSON.stringify(updated)]);
}

export async function handlePurchaseDelivery(request: Request, exhausted = false) {
  const { redis, receiver, url } = configuration();
  const signature = request.headers.get("upstash-signature");
  if (!signature) return new Response(null, { status: 401 });

  const body = await request.text();
  const verified = await receiver.verify({ signature, body, url: exhausted ? url + "/failed" : url }).catch(() => false);
  if (!verified) return new Response(null, { status: 401 });

  const message = JSON.parse(body);
  const { jobId } = messageSchema.parse(exhausted
    ? JSON.parse(Buffer.from(z.object({ sourceBody: z.string() }).parse(message).sourceBody, "base64").toString("utf8"))
    : message);
  const job = await redis.get<Job>(jobKey(jobId));
  if (!job || job.status !== "pending") return new Response(null, { status: 204 });

  let outcome: Outcome;
  if (exhausted) {
    // A Sheet write may have committed before a timeout or Redis failure.
    const snapshot = await storage().read().catch(() => null);
    const account = snapshot && findAccount(snapshot.state, job.systemId, job.input.externalUserId);
    const saved = account && snapshot?.state.ledger.some(row =>
      row.accountId === account.id && row.eventKey === job.input.eventKey && row.referenceId === job.input.referenceId);
    outcome = saved
      ? { status: "succeeded", currentBalance: account.currentBalance }
      : { status: "unconfirmed", error: "Delivery retries ended before the award could be confirmed." };
  } else {
    try {
      const result = await transact(storage(), state => {
        requireCondition(state.systems.some(system => system.systemId === job.systemId), 400, "This loyalty system no longer exists.");
        return processEvent(state, job.systemId, job.input);
      });
      outcome = { status: "succeeded", ...result };
    } catch (error) {
      if (!(error instanceof ApiError) || ![400, 409].includes(error.status)) throw error;
      outcome = { status: "failed", error: error.message };
    }
  }
  await settle(redis, jobId, job, outcome);
  return new Response(null, { status: 204 });
}
