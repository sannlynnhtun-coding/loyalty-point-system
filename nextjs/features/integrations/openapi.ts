import { z } from "zod";
import { claimInput } from "@/features/reward-claims/schemas";
import { eventSchema } from "@/features/point-rules/schemas";
import { accountSchema, rewardSchema } from "@/domain/model";
import { purchaseInput } from "@/features/integrations/purchase-schema";

export const apiOrigin = "https://loyalty-point-system-two.vercel.app";
const customer = "customer-123";
const reward = {
  id: "00000000-0000-4000-8000-000000000001",
  systemId: "your-system-id",
  name: "Free coffee",
  description: "One regular coffee",
  pointCost: 50,
  stockQuantity: 10,
  isActive: true,
};
const credentials = { "x-system-id": "your-system-id", "x-api-key": "your-api-key" };

function codeSamples(method: "GET" | "POST", path: string, body?: Record<string, unknown>) {
  const url = apiOrigin + path;
  const headers = body ? { ...credentials, "Content-Type": "application/json" } : credentials;
  const curl = [
    `curl --fail-with-body -X ${method} '${url}'`,
    ...Object.entries(headers).map(([key, value]) => `  -H '${key}: ${value}'`),
    ...(body ? [`  --data '${JSON.stringify(body, null, 2)}'`] : []),
  ].join(" \\" + "\n");
  const javascript = [
    `const response = await fetch("${url}", {`,
    `  method: "${method}",`,
    `  headers: ${JSON.stringify(headers, null, 2).replaceAll("\n", "\n  ")},`,
    ...(body ? [`  body: JSON.stringify(${JSON.stringify(body, null, 2).replaceAll("\n", "\n  ")}),`] : []),
    "});",
    "",
    "if (!response.ok) throw new Error(await response.text());",
    "console.log(await response.json());",
  ].join("\n");
  const python = [
    "import requests",
    "",
    `response = requests.${method.toLowerCase()}(`,
    `    "${url}",`,
    `    headers=${JSON.stringify(credentials, null, 4).replaceAll("\n", "\n    ")},`,
    ...(body ? [`    json=${JSON.stringify(body, null, 4).replaceAll("\n", "\n    ")},`] : []),
    "    timeout=30,",
    ")",
    "response.raise_for_status()",
    "print(response.json())",
  ].join("\n");

  return [
    { lang: "bash", label: "cURL example", source: curl },
    { lang: "javascript", label: "JavaScript example", source: javascript },
    { lang: "python", label: "Python example", source: python },
  ];
}

function json(schema: z.ZodType, example?: unknown, io: "input" | "output" = "output") {
  return { "application/json": {
    schema: z.toJSONSchema(schema, { target: "draft-2020-12", io }),
    example,
  } };
}

const unauthorized = {
  description: "Missing or invalid integration credentials.",
  content: { "text/plain": { schema: { type: "string" } } },
};
const error = z.object({ error: z.string() });
const event = { externalUserId: customer, fullName: "Alex Rivera", mobile: "09912345678", email: "alex@example.com", eventKey: "PURCHASE", customerAmount: 750, referenceId: "order-123" };
const claim = { externalUserId: customer, rewardId: reward.id, referenceId: "claim-123" };
const eventPath = "/api/v1/events/process";
const lookupPath = "/api/v1/accounts/lookup/{externalUserId}";
const rewardsPath = "/api/v1/rewards/active";
const claimPath = "/api/v1/redemption/claim";
const queuePath = "/api/v1/events/process/async";
const jobPath = "/api/v1/jobs/{jobId}";
const jobId = "a".repeat(64);
const jobIdentity = z.object({ jobId: z.string().regex(/^[a-f0-9]{64}$/) });
const pendingJob = jobIdentity.extend({ status: z.literal("pending") });
const successfulJob = jobIdentity.extend({ status: z.literal("succeeded"), currentBalance: accountSchema.shape.currentBalance });
const failedJob = jobIdentity.extend({ status: z.literal("failed"), error: z.string() });
const unconfirmedJob = failedJob.extend({ status: z.literal("unconfirmed") });
const jobStatus = z.discriminatedUnion("status", [pendingJob, successfulJob, failedJob, unconfirmedJob]);
const jobCredentials = { statusUrl: z.string(), statusToken: z.string() };
const finishedSubmission = z.discriminatedUnion("status", [
  successfulJob.extend(jobCredentials), failedJob.extend(jobCredentials), unconfirmedJob.extend(jobCredentials),
]);
const queuedJob = { jobId, status: "pending", statusUrl: "/api/v1/jobs/" + jobId, statusToken: "your-job-status-token" };
const balance = accountSchema.pick({ externalUserId: true, fullName: true, currentBalance: true, lifetimePoints: true, tier: true })
  .extend({ accountId: accountSchema.shape.id });

export const openApiDocument = {
  openapi: "3.1.0",
  info: {
    title: "LoyaltyDesk API",
    version: "1.0.0",
    description: [
      "Award loyalty points, look up customer balances, and redeem rewards from your own system.",
      `API base URL: \`${apiOrigin}/api/v1\``,
      "## Integration workflow\n\nFollow a purchase from awarding points through a reward claim. Inspect the request and response at each step. [English](/api-workflow) · [မြန်မာ](/api-workflow?lang=mm)",
      "Find your system ID and API key in **Systems** in LoyaltyDesk. Replace the placeholders in the examples and keep the key on your server.",
      "Use a customer ID from your system, an event key from a published point rule, and a reward ID from **List active rewards**.",
      "Reuse the same reference ID when retrying an award or claim. Use a new reference ID for each intentional transaction.",
    ].join("\n\n"),
  },
  servers: [{ url: "/", description: "Current LoyaltyDesk deployment" }],
  security: [{ SystemId: [], ApiKey: [] }],
  components: {
    securitySchemes: {
      SystemId: { type: "apiKey", name: "x-system-id", in: "header", description: "Your LoyaltyDesk system ID." },
      ApiKey: { type: "apiKey", name: "x-api-key", in: "header", description: "Your system's integration API key." },
      JobToken: { type: "http", scheme: "bearer", description: "The statusToken returned when you submit a purchase job." },
    },
  },
  paths: {
    [eventPath]: {
      post: {
        operationId: "awardPoints",
        summary: "Award points",
        description: [
          "Send the purchase total as `customerAmount`. The API uses `eventKey` to find the published point rule in your system. The rule supplies the calculation type and value.",
          "For a purchase of 750, the same amount can earn different points depending on your configured rule:",
          "| Rule type | Configured value | Points earned |\n| --- | --- | --- |\n| Flat | 20 points | Always **20** |\n| Percentage | 10% | 750 × 10 ÷ 100 = **75** |\n| Ratio | 10 in purchase amount per point | 750 ÷ 10 = **75** |",
          "The API rounds fractional points down. For example, 755 × 10% = 75.5, which awards 75 points. The response gives the customer's total balance after the award.",
          "An event that earns points can create a customer or fill a missing name from `fullName`. If a name is already saved, the account keeps it.",
          "Optional `mobile` and `email` are saved when a points-earning event creates a new customer. Awarding points does not update contact details on an existing customer. The balance lookup response does not include contact details.",
          "Existing integrations can send `eventValue` as an alias for `customerAmount`. If both are sent, their values must match. Omitting both uses zero.",
          "Retry with the same customer, event key, and order reference to get the current balance without awarding points twice.",
        ].join("\n\n"),
        requestBody: { required: true, content: json(eventSchema, event, "input") },
        responses: {
          200: { description: "Current points balance.", content: json(balance.pick({ currentBalance: true }), { currentBalance: 75 }) },
          400: { description: "Invalid request or no published rule for this event key.", content: json(error) },
          401: unauthorized,
        },
        "x-codeSamples": codeSamples("POST", eventPath, event),
      },
    },
    [queuePath]: {
      post: {
        operationId: "enqueuePurchase",
        summary: "Queue purchase points",
        description: "Send a purchase amount and a unique order reference. Show points as pending until job status confirms the award. If a submission times out, retry the same payload and referenceId. Keep statusToken on the checkout server.",
        requestBody: { required: true, content: json(purchaseInput, event, "input") },
        responses: {
          200: { description: "Existing job with a final result.", content: json(finishedSubmission) },
          202: { description: "Purchase job accepted. Use statusUrl to check its status.", content: json(pendingJob.extend(jobCredentials), queuedJob) },
          400: { description: "Purchase amount, order reference, or another input is invalid.", content: json(error) },
          401: unauthorized,
          409: { description: "Order reference already used with a different purchase payload.", content: json(error) },
          503: { description: "Purchase queue temporarily unavailable or unconfigured.", content: json(error) },
        },
        "x-codeSamples": codeSamples("POST", queuePath, event),
      },
    },
    [jobPath]: {
      get: {
        operationId: "getPurchaseJob",
        summary: "Check purchase job status",
        description: "Send the job's statusToken as a bearer token. Wait at least three seconds between pending polls. Treat unconfirmed as a delivery problem and reconcile before creating another reference for the same purchase. Job status expires seven days after submission.",
        security: [{ JobToken: [] }],
        parameters: [{ name: "jobId", in: "path", required: true, schema: { type: "string" }, example: jobId }],
        responses: {
          200: { description: "Job status. Succeeded includes the balance observed when the award was processed.", content: json(jobStatus, { jobId, status: "succeeded", currentBalance: 75 }) },
          401: { description: "Job status bearer token required.", content: json(error) },
          404: { description: "Job unavailable, expired, or token does not match.", content: json(error) },
          503: { description: "Job status temporarily unavailable.", content: json(error) },
        },
      },
    },
    [lookupPath]: {
      get: {
        operationId: "lookUpBalance",
        summary: "Look up a customer balance",
        parameters: [{
          name: "externalUserId", in: "path", required: true, description: "Customer ID in your system.",
          schema: z.toJSONSchema(accountSchema.shape.externalUserId), example: customer,
        }],
        responses: {
          200: { description: "Customer balance and tier.", content: json(balance, {
            accountId: "00000000-0000-4000-8000-000000000002", externalUserId: customer, fullName: event.fullName,
            currentBalance: 75, lifetimePoints: 75, tier: "Bronze",
          }) },
          401: unauthorized,
          404: { description: "No customer with this ID in the authenticated system." },
        },
        "x-codeSamples": codeSamples("GET", lookupPath.replace("{externalUserId}", customer)),
      },
    },
    [rewardsPath]: {
      get: {
        operationId: "listActiveRewards",
        summary: "List active rewards",
        description: "Find reward IDs, point costs, and stock quantities for your system.",
        responses: {
          200: { description: "Active rewards.", content: json(z.array(rewardSchema), [reward]) },
          401: unauthorized,
        },
        "x-codeSamples": codeSamples("GET", rewardsPath),
      },
    },
    [claimPath]: {
      post: {
        operationId: "claimReward",
        summary: "Claim a reward",
        description: "Reserve a reward and deduct its point cost. The customer must have enough points and the reward must be in stock.",
        requestBody: { required: true, content: json(claimInput, claim, "input") },
        responses: {
          200: { description: "Reward reserved or an existing claim returned successfully.", content: json(z.object({ success: z.literal(true) }), { success: true }) },
          400: { description: "Invalid request, unknown customer, unavailable reward, or insufficient balance.", content: json(error) },
          401: unauthorized,
          409: { description: "The customer already used this reference ID for a different reward.", content: json(error) },
        },
        "x-codeSamples": codeSamples("POST", claimPath, claim),
      },
    },
  },
};
