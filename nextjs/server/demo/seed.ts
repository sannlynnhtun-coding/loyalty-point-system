import { randomUUID } from "node:crypto";
import { claimReward } from "@/features/reward-claims/server/claims";
import { createAccount } from "@/features/customers/server/accounts";
import { processEvent } from "@/features/point-rules/server/award";
import { type State } from "@/domain/model";
import { isDemo, storage, transact } from "@/server/storage/store";

export async function seedDemo() {
  if (!isDemo()) return;
  await transact(storage(), (state: State) => {
    if (state.systems.length) return { value: undefined, changed: false };
    const systemId = "orchard";
    state.systems.push({ systemId, displayName: "Orchard Coffee", apiKey: randomUUID(), createdAt: new Date().toISOString(), lastApiKeyRotatedAt: null });
    state.rules.push({ id: 1, systemId, eventKey: "PURCHASE", calculationType: "Ratio",
      value: 10, status: "Published", publishedAt: new Date().toISOString() });
    const customers = [
      { name: "Nora Chen", id: "OC-1042", sale: 5600 }, { name: "Elias Morgan", id: "OC-1088", sale: 4200 },
      { name: "Maya Patel", id: "OC-1103", sale: 3300 }, { name: "Isabel Lee", id: "OC-1157", sale: 2100 },
    ];
    for (const customer of customers) {
      createAccount(state, systemId, { externalUserId: customer.id, fullName: customer.name });
      processEvent(state, systemId, { externalUserId: customer.id, eventKey: "PURCHASE", customerAmount: customer.sale,
        description: "Cafe purchase", referenceId: "demo-" + customer.id });
      const last = state.ledger.at(-1)!;
      const day = new Date();
      day.setUTCDate(day.getUTCDate() - state.accounts.length + 1);
      last.createdAt = day.toISOString();
    }
    for (const [name, pointCost, stockQuantity] of [
      ["House coffee", 90, 24], ["Almond croissant", 140, 4], ["Orchard tote", 350, 2],
    ] as const) {
      state.rewards.push({ id: randomUUID(), systemId, name, pointCost, stockQuantity, description: "", isActive: true });
    }
    claimReward(state, systemId, { externalUserId: "OC-1042", rewardId: state.rewards[0].id, referenceId: "demo-claim" });
    return { value: undefined, changed: true };
  });
}
