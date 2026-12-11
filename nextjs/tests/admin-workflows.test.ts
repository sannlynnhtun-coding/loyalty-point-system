import assert from "node:assert/strict";
import { randomUUID } from "node:crypto";
import { test } from "node:test";
import { adminOperation } from "../server/api/admin";
import { hashPassword, login, verifyToken } from "../server/auth/auth";
import { emptyState, type Account, type Reward, type Rule } from "../domain/model";
import { processEvent } from "../features/point-rules/server/award";
import { claimReward } from "../features/reward-claims/server/claims";

process.env.LOYALTY_DEMO = "1";

async function fixture(role = "Admin", systemId?: string) {
  const state = emptyState();
  state.systems.push({ systemId: "shop", displayName: "Synthetic shop", apiKey: randomUUID(), createdAt: new Date().toISOString(), lastApiKeyRotatedAt: null });
  if (role === "Reader") state.roles.push({ name: role, permissions: ["accounts.GetAccounts"] });
  state.members.push({ id: randomUUID(), username: "synthetic", passwordHash: await hashPassword("synthetic-password"), role, active: true, ...(systemId && { systemId }) });
  const { token } = await login(state, { username: "synthetic", password: "synthetic-password" });
  const session = verifyToken(new Request("https://example.test", { headers: { "x-admin-token": token } }));
  const operation = (method: string, path: string, body: unknown = {}, query = "", tenant = "shop") =>
    adminOperation(state, session, method, path.split("/"), new URLSearchParams(query), tenant, body);
  return { state, operation };
}

test("feature dispatch preserves the setup, purchase, claim and reporting workflow in memory", async () => {
  const { state, operation: op } = await fixture();
  assert.equal((op("GET", "systems").body as unknown[]).length, 1);
  const account = op("POST", "accounts", { externalUserId: "customer", fullName: "Alex" }).body as Account;
  const rule = op("POST", "admin/rules", { eventKey: "PURCHASE", calculationType: "Percentage", value: 10 }).body as Rule;
  op("POST", `admin/rules/${rule.id}/publish`);
  const reward = op("POST", "rewards", { name: "Coffee", pointCost: 50, stockQuantity: 1 }).body as Reward;
  op("POST", `admin/rewards/${reward.id}/stock-adjustments`, { quantity: 2, reason: "Synthetic restock" });
  processEvent(state, "shop", { externalUserId: "customer", eventKey: "PURCHASE", customerAmount: 755, referenceId: "order" });
  claimReward(state, "shop", { externalUserId: "customer", rewardId: reward.id, referenceId: "claim" });
  assert.equal((op("GET", `accounts/${account.id}`).body as Account).currentBalance, 25);
  assert.equal(reward.stockQuantity, 2);
  assert.equal((op("GET", "admin/redemptions/pending").body as { totalCount: number }).totalCount, 1);
  op("PUT", `admin/redemptions/${state.claims[0].id}/status`, { status: "Cancelled", cancelReason: "Synthetic cancellation" });
  assert.equal((op("GET", `accounts/${account.id}`).body as Account).currentBalance, 75);
  assert.equal(reward.stockQuantity, 3);
  op("POST", "admin/points/adjust", { accountId: account.id, direction: "Add", points: 5, reason: "Synthetic adjustment" });
  assert.equal((op("GET", `accounts/${account.id}`).body as Account).currentBalance, 80);
  assert.equal((op("GET", `accounts/${account.id}/history`).body as unknown[]).length, 4);
  assert.equal((op("GET", "admin/customers/quick-lookup", {}, "externalUserId=customer").body as { accountId: string }).accountId, account.id);
  for (const path of ["admin/workspace/overview", "admin/stats", "admin/dashboard/insights", "admin/reports/daily", "admin/ledger/search-paged", "admin/rbac", "admin/merchant-applications"])
    assert.ok(op("GET", path).body, path);
  assert.equal((op("POST", "admin/reconcile/check").body as { mismatchCount: number }).mismatchCount, 0);
  const key = state.systems[0].apiKey;
  op("POST", "admin/systems/shop/rotate-api-key");
  assert.notEqual(state.systems[0].apiKey, key);
});

test("feature dispatch rejects permissions, cross-tenant access and unsupported methods without mutations", async () => {
  const { state, operation: op } = await fixture("Reader", "shop");
  const baseline = structuredClone(state);
  assert.throws(() => op("POST", "admin/rbac/roles", { name: "Forbidden" }), { status: 403 });
  assert.throws(() => op("GET", "accounts", {}, "", "other"), { status: 403 });
  assert.deepEqual(state, baseline);
  const admin = await fixture();
  assert.throws(() => admin.operation("DELETE", "admin/merchant-applications"), { status: 405 });
  assert.throws(() => admin.operation("GET", "unknown"), { status: 404 });
});


test("customer endpoints retire tier without changing legacy stored values", async () => {
  const { state, operation: op } = await fixture();
  const created = op("POST", "accounts", { externalUserId: "customer", tier: "Gold" }).body as Account;
  assert.equal("tier" in created, false);
  state.accounts[0].tier = "Legacy Gold";
  const edited = op("PUT", `accounts/${created.id}`, { fullName: "Updated", tier: "Silver" }).body as Account;
  assert.equal("tier" in edited, false);
  assert.equal(state.accounts[0].tier, "Legacy Gold");
  assert.equal(state.accounts[0].fullName, "Updated");
  const list = op("GET", "accounts", {}, "tier=Bronze").body as { items: Account[] };
  assert.equal(list.items.length, 1);
  assert.equal("tier" in list.items[0], false);
  assert.equal("tier" in (op("GET", `accounts/${created.id}`).body as Account), false);
  assert.equal("tier" in (op("GET", "admin/customers/quick-lookup", {}, "externalUserId=customer").body as Account), false);
});
