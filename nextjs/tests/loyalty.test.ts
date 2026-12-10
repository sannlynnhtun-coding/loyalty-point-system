import assert from "node:assert/strict";
import { randomUUID } from "node:crypto";
import { test } from "node:test";
import { claimReward, updateClaim } from "@/features/reward-claims/server/claims";
import { eventSchema } from "@/features/point-rules/schemas";
import { processEvent } from "@/features/point-rules/server/award";
import { reconcile } from "@/features/balance-check/server/reconcile";
import { emptyState, type State } from "../domain/model";
import { transact, type Store } from "../server/storage/store";

function fixture() {
  const state = emptyState();
  const rewardId = randomUUID();
  state.rules.push({ id: 1, systemId: "a", eventKey: "PURCHASE", calculationType: "Ratio", value: 5,
    status: "Published", publishedAt: null });
  state.rewards.push({ id: rewardId, systemId: "a", name: "Coffee", description: "", pointCost: 20, stockQuantity: 1, isActive: true });
  return { state, rewardId };
}

const event = { externalUserId: "customer", eventKey: "PURCHASE", eventValue: 250, referenceId: "purchase-1" };

function concurrentStore(initial: State) {
  let version = 0;
  let state = initial;
  return {
    async read() { return { version, state: structuredClone(state), rows: 0 }; },
    async compareAndSet(snapshot, update) {
      if (version !== snapshot.version) return false;
      state = structuredClone(update);
      version++;
      return true;
    },
  } satisfies Store;
}

test("concurrent retries post one award", async () => {
  const store = concurrentStore(fixture().state);
  const call = () => transact(store, state => processEvent(state, "a", event));
  assert.deepEqual(await Promise.all([call(), call()]), [{ currentBalance: 50 }, { currentBalance: 50 }]);
  const { state } = await store.read();
  assert.equal(state.ledger.length, 1);
  assert.equal(state.accounts[0].currentBalance, 50);
  assert.equal(state.accounts[0].lifetimePoints, 50);
});

test("ratio rules floor the decimal result without rounding binary fractions down", () => {
  const { state } = fixture();
  state.rules[0].value = 0.1;
  assert.deepEqual(processEvent(state, "a", { ...event, eventValue: 0.3 }), {
    value: { currentBalance: 3 }, changed: true,
  });
});

test("purchase amounts and names work with percentage, ratio, and flat rules", () => {
  const { state } = fixture();
  const rule = state.rules[0];
  rule.calculationType = "Percentage";
  rule.value = 10;
  const purchase = eventSchema.parse({
    externalUserId: "customer", fullName: " Alex Rivera ", eventKey: "PURCHASE",
    customerAmount: 755, referenceId: "percentage-order",
  });
  assert.equal(processEvent(state, "a", purchase).value.currentBalance, 75);
  assert.equal(state.accounts[0].fullName, "Alex Rivera");
  assert.equal(processEvent(state, "a", { ...purchase, fullName: "Changed" }).changed, false);
  assert.equal(state.ledger.length, 1);

  rule.calculationType = "Ratio";
  rule.value = 10;
  assert.equal(processEvent(state, "a", eventSchema.parse(event)).value.currentBalance, 100);
  assert.equal(state.accounts[0].fullName, "Alex Rivera");

  rule.calculationType = "Flat";
  rule.value = 20;
  const flat = eventSchema.parse({ ...purchase, customerAmount: undefined, fullName: "Changed", referenceId: "flat-order" });
  assert.equal(processEvent(state, "a", flat).value.currentBalance, 120);
  assert.equal(state.accounts[0].fullName, "Alex Rivera");

  state.accounts[0].fullName = null;
  processEvent(state, "a", { ...purchase, referenceId: "new-order" });
  assert.equal(state.accounts[0].fullName, "Alex Rivera");
  assert.throws(() => eventSchema.parse({ ...event, customerAmount: 755 }), /must match/);
  assert.doesNotThrow(() => eventSchema.parse({ ...event, customerAmount: event.eventValue }));
});

test("concurrent claims cannot reserve a second unit of the same reward", async () => {
  const { state, rewardId } = fixture();
  processEvent(state, "a", event);
  const store = concurrentStore(state);
  const outcomes = await Promise.allSettled(["first", "second"].map(referenceId =>
    transact(store, data => claimReward(data, "a", { ...event, rewardId, referenceId }))));
  assert.deepEqual(outcomes.map(outcome => outcome.status).sort(), ["fulfilled", "rejected"]);
  const result = (await store.read()).state;
  assert.equal(result.rewards[0].stockQuantity, 0);
  assert.equal(result.accounts[0].currentBalance, 30);
  assert.equal(result.claims.length, 1);
});

test("cancelling restores the original cost and stable references replay the closed claim", () => {
  const { state, rewardId } = fixture();
  processEvent(state, "a", event);
  const request = { externalUserId: event.externalUserId, rewardId, referenceId: "claim-1" };
  claimReward(state, "a", request);
  assert.equal(state.ledger[0].remainingPoints, 30);
  state.rewards[0].pointCost = 35;
  updateClaim(state, state.claims[0], { status: "Cancelled", cancelReason: "Customer request" }, "staff");
  assert.deepEqual(claimReward(state, "a", request), { value: { success: true }, changed: false });
  assert.throws(() => claimReward(state, "a", { ...request, rewardId: randomUUID() }), { status: 409 });
  assert.throws(() => claimReward(state, "other", request), { status: 400 });
  assert.throws(() => updateClaim(state, state.claims[0], { status: "Cancelled", cancelReason: "Replay" }, "staff"), { status: 409 });
  assert.equal(state.accounts[0].currentBalance, 50);
  assert.equal(state.accounts[0].lifetimePoints, 50);
  assert.equal(state.rewards[0].stockQuantity, 1);
  assert.deepEqual(reconcile(state, "a", false), { mismatchCount: 0, mismatches: [] });
});

test("an imported legacy claim replays even though the old database did not store the reference", () => {
  const { state, rewardId } = fixture();
  processEvent(state, "a", event);
  state.accounts[0].id = "1a2b3c4d-1111-2222-3333-444455556666";
  state.ledger[0].accountId = state.accounts[0].id;
  const request = { externalUserId: event.externalUserId, rewardId, referenceId: "legacy-claim" };
  claimReward(state, "a", request);
  assert.equal(state.claims[0].id, "52df598f-4b02-5e30-ddfc-ac1685fdad5b");
  state.claims[0].referenceId = null;
  assert.equal(claimReward(state, "a", request).changed, false);
});
