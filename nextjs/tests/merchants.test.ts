import assert from "node:assert/strict";
import { randomUUID } from "node:crypto";
import { test } from "node:test";
import { adminOperation } from "../server/api/admin";
import { hashPassword, login, verifyToken } from "../server/auth/auth";
import { reviewMerchantApplication, submitMerchantApplication } from "../features/merchant-applications/server/operations";
import { merchantRegistration } from "@/features/merchant-registration/schemas";
import { emptyState, stateSchema, type State } from "../domain/model";

process.env.LOYALTY_DEMO = "1";

const password = "synthetic-only-password";
function operation(state: State, token: string, method: string, path: string, requestedSystem?: string, body = {}) {
  const request = new Request("https://example.invalid", { headers: { "x-admin-token": token } });
  return adminOperation(state, verifyToken(request), method, path.split("/"), new URLSearchParams(), requestedSystem, body);
}

async function apply(state: State, shopName: string, email: string) {
  const valid = merchantRegistration.parse({ shopName, email, password });
  submitMerchantApplication(state, { shopName: valid.shopName, email: valid.email, passwordHash: await hashPassword(valid.password) });
  return state.merchantApplications.at(-1)!;
}

test("a merchant cannot sign in before approval, and approval creates one account and shop", async () => {
  const state = emptyState();
  const row = await apply(state, "Oak Shop", " OWNER@example.test ");
  assert.equal(row.email, "owner@example.test");
  assert.equal(state.systems.length, 0);
  assert.equal(state.members.length, 0);
  await assert.rejects(login(state, { username: row.email, password }), { status: 403 });
  await assert.rejects(login(state, { username: row.email, password: "wrong password" }), { status: 401 });
  await assert.rejects(apply(state, "Duplicate Shop", row.email), { status: 409 });

  const approved = reviewMerchantApplication(state, row.id, "approve", "platform-admin");
  assert.equal(approved.status, "Approved");
  assert.ok(!Object.hasOwn(approved, "passwordHash"));
  assert.equal(row.passwordHash, null);
  assert.equal(approved.systemId, state.systems[0].systemId);
  assert.equal(state.members[0].systemId, state.systems[0].systemId);
  assert.throws(() => reviewMerchantApplication(state, row.id, "approve", "platform-admin"), { status: 409 });
  assert.equal(state.systems.length, 1);
  assert.equal(state.members.length, 1);
  assert.equal((await login(state, { username: "Owner@example.test", password })).actor.systemId, approved.systemId);
});

test("rejection leaves no login or shop and allows a fresh application", async () => {
  const state = emptyState();
  const row = await apply(state, "Willow Shop", "willow@example.test");
  reviewMerchantApplication(state, row.id, "reject", "platform-admin");
  assert.equal(row.status, "Rejected");
  assert.equal(row.passwordHash, null);
  assert.equal(state.systems.length, 0);
  await assert.rejects(login(state, { username: row.email, password }), { status: 401 });
  assert.equal((await apply(state, "Willow Shop", row.email)).status, "Pending");
});

test("merchant tokens scope reads, writes, and key rotation to the merchant's shop", async () => {
  const state = emptyState();
  const owner = await apply(state, "Juniper Shop", "juniper@example.test");
  const { systemId } = reviewMerchantApplication(state, owner.id, "approve", "platform-admin");
  assert.ok(systemId);
  const other = { systemId: "another-shop", displayName: "Another Shop", apiKey: randomUUID(),
    createdAt: new Date().toISOString(), lastApiKeyRotatedAt: null };
  state.systems.push(other);
  state.rules.push({ id: 1, systemId: other.systemId, eventKey: "OTHER", calculationType: "Flat",
    value: 10, status: "Published", publishedAt: null });

  const { token } = await login(state, { username: owner.email, password });
  const shopList = operation(state, token, "GET", "systems").body as State["systems"];
  assert.deepEqual(shopList.map(row => row.systemId), [systemId]);
  assert.equal(shopList[0].apiKey, state.systems[0].apiKey);
  assert.deepEqual(operation(state, token, "GET", "admin/rules").body, []);
  assert.throws(() => operation(state, token, "GET", "admin/rules", other.systemId), { status: 403 });
  assert.throws(() => operation(state, token, "PUT", "admin/rules/1", undefined,
    { eventKey: "TRY", calculationType: "Flat", value: 2 }), { status: 404 });
  assert.throws(() => operation(state, token, "POST", "admin/systems/another-shop/rotate-api-key"), { status: 404 });
  assert.throws(() => operation(state, token, "PUT", "systems/another-shop", undefined, { displayName: "Changed" }), { status: 404 });
  assert.throws(() => operation(state, token, "GET", "admin/merchant-applications"), { status: 403 });
  assert.throws(() => operation(state, token, "GET", "admin/rbac"), { status: 403 });

  const created = operation(state, token, "POST", "admin/rules", undefined,
    { systemId: other.systemId, eventKey: "PURCHASE", calculationType: "Flat", value: 5 });
  const draft = created.body as State["rules"][number];
  assert.equal(draft.systemId, systemId);
  operation(state, token, "POST", "admin/rules/" + draft.id + "/publish");
  assert.equal(state.rules.find(row => row.id === draft.id)?.status, "Published");
});

test("legacy exports load without merchant fields", () => {
  const { merchantApplications: _merchantApplications, ...legacy } = emptyState();
  assert.deepEqual(stateSchema.parse(legacy).merchantApplications, []);
});
