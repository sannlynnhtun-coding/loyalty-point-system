import assert from "node:assert/strict";
import { test } from "node:test";
import { GET, POST } from "../server/api/handler";
import { emptyState } from "../domain/model";
import { eventSchema } from "@/features/point-rules/schemas";
import { processEvent } from "@/features/point-rules/server/award";

const context = (path: string) => ({ params: Promise.resolve({ segments: path.split("/") }) });

test("integration credential failures keep plain text and no-store without accessing storage", async () => {
  for (const path of ["events/process", "events/process/async", "redemption/claim", "rewards/active", "accounts/lookup/customer"]) {
    const response = await GET(new Request(`https://example.test/api/v1/${path}`, {
      method: path.startsWith("events") || path.startsWith("redemption") ? "POST" : "GET",
    }), context(path));
    assert.equal(response.status, 401);
    assert.equal(response.headers.get("Cache-Control"), "no-store");
    assert.match(response.headers.get("Content-Type")!, /text\/plain/);
    assert.equal(await response.text(), "Valid x-system-id and x-api-key headers are required.");
  }
});

test("job status and admin missing credentials remain JSON errors before storage access", async () => {
  const job = await GET(new Request("https://example.test/api/v1/jobs/sample"), context("jobs/sample"));
  assert.equal(job.status, 401);
  assert.deepEqual(await job.json(), { error: "The purchase status token is required." });
  const admin = await GET(new Request("https://example.test/api/v1/accounts"), context("accounts"));
  assert.equal(admin.status, 401);
  assert.equal(admin.headers.get("Cache-Control"), "no-store");
  assert.match(admin.headers.get("Content-Type")!, /application\/json/);
});

test("registration rejects malformed JSON and oversized bodies before storage access", async () => {
  for (const [body, status] of [["{", 400], [JSON.stringify({ value: "x".repeat(40_001) }), 413]] as const) {
    const response = await POST(new Request("https://example.test/api/v1/merchants/register", {
      method: "POST", headers: { "Content-Type": "application/json" }, body,
    }), context("merchants/register"));
    assert.equal(response.status, status);
    assert.match(response.headers.get("Content-Type")!, /application\/json/);
  }
});

test("awards preserve optional contacts, zero-point creation and existing profile behavior", () => {
  const state = emptyState();
  state.rules.push({ id: 1, systemId: "shop", eventKey: "PURCHASE", calculationType: "Percentage", value: 10, status: "Published", publishedAt: null });
  const base = { externalUserId: "customer", eventKey: "PURCHASE", customerAmount: 0 };
  assert.deepEqual(processEvent(state, "shop", eventSchema.parse(base)), { value: { currentBalance: 0 }, changed: false });
  assert.equal(state.accounts.length, 0);
  processEvent(state, "shop", eventSchema.parse({ ...base, customerAmount: 755, mobile: "09912345678", email: "first@example.test", referenceId: "order-1" }));
  processEvent(state, "shop", eventSchema.parse({ ...base, customerAmount: 10, mobile: "new", email: "new@example.test", fullName: "Alex", referenceId: "order-2" }));
  assert.equal(state.accounts[0].mobile, "09912345678");
  assert.equal(state.accounts[0].email, "first@example.test");
  assert.equal(state.accounts[0].fullName, "Alex");
  assert.equal(state.accounts[0].currentBalance, 76);
  assert.equal(state.accounts[0].lifetimePoints, 76);
});
