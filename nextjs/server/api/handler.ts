import { z } from "zod";
import { adminOperation, type Output } from "@/server/api/admin";
import { authorize, constantEqual, hashPassword, isBootstrapSession, isBootstrapUsername, login, loginInput, sessionCookie, verifyOrigin, verifyToken } from "@/server/auth/auth";
import { seedDemo } from "@/server/demo/seed";
import { ApiError, requireCondition } from "@/domain/errors";
import { claimInput } from "@/features/reward-claims/schemas";
import { claimReward } from "@/features/reward-claims/server/claims";
import { eventSchema } from "@/features/point-rules/schemas";
import { findAccount } from "@/features/customers/server/accounts";
import { processEvent } from "@/features/point-rules/server/award";
import { submitMerchantApplication } from "@/features/merchant-applications/server/operations";
import { merchantRegistration } from "@/features/merchant-registration/schemas";
import { emptyState, systemId, type State } from "@/domain/model";
import { enqueuePurchase, purchaseStatus } from "@/server/queue/purchase-jobs";
import { purchaseInput } from "@/features/integrations/purchase-schema";
import { storage, transact } from "@/server/storage/store";

type Context = { params: Promise<{ segments: string[] }> };
const noCache = { "Cache-Control": "no-store" };
function send(result: Output) {
  return result.body === undefined
    ? new Response(null, { status: result.status ?? 200, headers: noCache })
    : Response.json(result.body, { status: result.status ?? 200, headers: noCache });
}

async function readBody(request: Request, optional = false) {
  const reader = request.body?.getReader();
  if (!reader && optional) return {};
  requireCondition(reader, 400, "Send a JSON object.");
  const decoder = new TextDecoder();
  let length = 0;
  let raw = "";
  try {
    while (true) {
      const chunk = await reader.read();
      if (chunk.done) break;
      length += chunk.value.byteLength;
      if (length > 40_000) {
        await reader.cancel();
        throw new ApiError(413, "The request body is too large.");
      }
      raw += decoder.decode(chunk.value, { stream: true });
    }
    raw += decoder.decode();
    if (optional && !raw.trim()) return {};
    const body: unknown = JSON.parse(raw);
    requireCondition(body && typeof body === "object" && !Array.isArray(body), 400, "Send a JSON object.");
    return Object.fromEntries(Object.entries(body).map(([key, value]) => [key[0]?.toLowerCase() + key.slice(1), value]));
  } catch (error) {
    if (error instanceof ApiError) throw error;
    throw new ApiError(400, "Send a valid JSON object.");
  }
}

const publicRoutes = new Map([
  ["POST events/process", "event"], ["POST events/process/async", "purchase"],
  ["POST redemption/claim", "claim"], ["GET rewards/active", "rewards"],
]);

function queueError(error: unknown): never {
  if (error instanceof ApiError) throw error;
  throw new ApiError(503, "The purchase queue is temporarily unavailable. Retry with the same referenceId.");
}

async function route(request: Request, context: Context) {
  try {
    const { segments } = await context.params;
    const path = segments.join("/");
    const method = request.method;
    const query = new URL(request.url).searchParams;
    const header = request.headers.get("x-system-id")?.trim() || undefined;
    const publicAction = publicRoutes.get(method + " " + path) ??
      (method === "GET" && segments.length === 3 && segments[0] === "accounts" && segments[1] === "lookup" ? "lookup" : undefined);

    if (method === "GET" && segments[0] === "jobs" && segments.length === 2) {
      const token = request.headers.get("authorization")?.match(/^Bearer ([\w-]{43})$/i)?.[1];
      requireCondition(token, 401, "The purchase status token is required.");
      const job = await purchaseStatus(segments[1], token).catch(queueError);
      return Response.json(job, { headers: { ...noCache, ...(job.status === "pending" && { "Retry-After": "3" }) } });
    }

    if (publicAction) {
      const key = request.headers.get("x-api-key")?.toLowerCase() ?? "";
      if (!systemId.safeParse(header).success || !z.guid().safeParse(key).success)
        return new Response("Valid x-system-id and x-api-key headers are required.", { status: 401, headers: noCache });
      const tenant = header!;
      const authenticate = (state: State) => {
        const system = state.systems.find(row => row.systemId === tenant);
        if (!system || !constantEqual(system.apiKey.toLowerCase(), key)) throw new ApiError(401, "Invalid integration credentials.");
      };
      if (publicAction === "purchase") {
        const input = purchaseInput.parse(await readBody(request));
        authenticate((await storage().read()).state);
        const job = await enqueuePurchase(tenant, input).catch(queueError);
        return Response.json(job, {
          status: job.status === "pending" ? 202 : 200,
          headers: { ...noCache, Location: job.statusUrl, ...(job.status === "pending" && { "Retry-After": "3" }) },
        });
      }
      if (publicAction === "event" || publicAction === "claim") {
        const body = await readBody(request);
        const result = await transact<unknown>(storage(), state => {
          authenticate(state);
          return publicAction === "event" ? processEvent(state, tenant, eventSchema.parse(body)) :
            claimReward(state, tenant, claimInput.parse(body));
        });
        return send({ body: result });
      }
      const { state } = await storage().read();
      authenticate(state);
      if (publicAction === "rewards") return send({ body: state.rewards.filter(row => row.systemId === tenant && row.isActive) });
      const account = findAccount(state, tenant, segments[2]);
      if (!account) return send({ status: 404 });
      const { id: accountId, externalUserId, fullName, currentBalance, lifetimePoints, tier } = account;
      return send({ body: { accountId, externalUserId, fullName, currentBalance, lifetimePoints, tier } });
    }

    if (method !== "GET") verifyOrigin(request);
    if (method === "POST" && path === "merchants/register") {
      const { password, ...input } = merchantRegistration.parse(await readBody(request));
      const passwordHash = await hashPassword(password);
      const body = await transact(storage(), state => ({
        value: submitMerchantApplication(state, { ...input, passwordHash }), changed: true,
      }));
      return send({ status: 201, body });
    }
    if (method === "POST" && path === "admin/auth/login") {
      const input = loginInput.parse(await readBody(request));
      const state = isBootstrapUsername(input.username) ? emptyState() : (await storage().read()).state;
      const { actor, token, expiresAtUtc } = await login(state, input);
      await seedDemo();
      const browser = request.headers.get("x-loyalty-browser") === "1";
      return Response.json({ ...actor, expiresAtUtc, ...(!browser && { token }) }, {
        headers: { ...noCache, "Set-Cookie": sessionCookie(token) },
      });
    }
    const token = verifyToken(request);
    if (path === "admin/auth/me" || path === "admin/auth/logout") {
      requireCondition(method === (path.endsWith("/me") ? "GET" : "POST"), 405, "Method not allowed.");
      const state = isBootstrapSession(token) ? emptyState() : (await storage().read()).state;
      const actor = authorize(state, token);
      return path.endsWith("/me") ? send({ body: actor }) : Response.json({ success: true },
        { headers: { ...noCache, "Set-Cookie": sessionCookie() } });
    }

    const id = header ?? (query.get("systemId") || undefined);
    if (id) requireCondition(systemId.safeParse(id).success, 400, "Enter a valid system ID.");
    const store = storage();
    if (method === "GET") {
      const { state } = await store.read();
      return send(adminOperation(state, token, method, segments, query, id, {}));
    }
    const optional = method === "DELETE" || path.startsWith("admin/reconcile") ||
      /^admin\/(rules\/[^/]+\/publish|systems\/[^/]+\/rotate-api-key|merchant-applications\/[^/]+\/(approve|reject))$/.test(path);
    const body = await readBody(request, optional);
    if (method === "POST" && path === "admin/rbac/users") {
      const state = isBootstrapSession(token) ? emptyState() : (await store.read()).state;
      authorize(state, token, "rbac.Manage");
      const password = z.string().min(14).max(256).parse(body.password);
      body.passwordHash = await hashPassword(password);
      delete body.password;
    }
    return send(await transact(store, state => {
      const result = adminOperation(state, token, method, segments, query, id, body);
      return { value: result, changed: result.changed ?? false };
    }));
  } catch (error) {
    if (error instanceof ApiError) {
      if (error.message === "Invalid integration credentials.") return new Response(error.message, { status: 401, headers: noCache });
      return send({ status: error.status, body: { error: error.message } });
    }
    if (error instanceof z.ZodError) {
      const issue = error.issues[0];
      return send({ status: 400, body: { error: `${issue.path.join(".") || "Request"}: ${issue.message}` } });
    }
    console.error("Loyalty API request failed");
    return send({ status: 500, body: { error: "The request could not be completed." } });
  }
}

export { route as GET, route as POST, route as PUT, route as DELETE };
