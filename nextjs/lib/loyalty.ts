export { eventSchema } from "@/features/point-rules/schemas";
export { processEvent } from "@/features/point-rules/server/award";
import { createAccount, findAccount } from "@/features/customers/server/accounts";
import { postLedger, validTotal } from "@/domain/points/ledger";
export { createAccount, findAccount, adjustPoints } from "@/features/customers/server/accounts";
export { createAccountInput, updateAccountInput, adjustmentInput } from "@/features/customers/schemas";
import { createHash, randomUUID } from "node:crypto";

import { z } from "zod";
import { ApiError, requireCondition } from "./errors";
import { name, note, points, type Account, type Claim, type State } from "@/domain/model";

export const claimInput = z.object({
  externalUserId: name, rewardId: z.guid(), notes: note.nullish(),
  referenceId: z.string().trim().min(1).max(100).nullish(),
});

function claimIdFor(accountId: string, reference: string) {
  const bytes = createHash("sha256").update(`loyalty-reward-claim:${accountId}:${reference}`).digest().subarray(0, 16);
  // Match the legacy .NET Guid constructor's byte order so imported claims still replay.
  const parts = [bytes.subarray(0, 4).reverse(), bytes.subarray(4, 6).reverse(), bytes.subarray(6, 8).reverse(),
    bytes.subarray(8, 10), bytes.subarray(10)];
  return parts.map(part => part.toString("hex")).join("-");
}

export function claimReward(state: State, systemId: string, input: z.infer<typeof claimInput>) {
  const account = findAccount(state, systemId, input.externalUserId);
  requireCondition(account, 400, "Account not found.");
  const referenceId = input.referenceId ?? null;
  const rewardId = input.rewardId.toLowerCase();
  const claimId = referenceId ? claimIdFor(account.id, referenceId) : randomUUID();
  const existing = referenceId && state.claims.find(row => row.accountId === account.id && (row.id === claimId || row.referenceId === referenceId));
  if (existing) {
    requireCondition(existing.rewardId === rewardId, 409, "Reference ID is already used for a different reward.");
    return { value: { success: true }, changed: false };
  }

  const reward = state.rewards.find(row => row.systemId === systemId && row.id === rewardId && row.isActive);
  requireCondition(reward, 400, "Reward not found or inactive.");
  requireCondition(reward.stockQuantity > 0, 400, "Reward is out of stock.");
  requireCondition(account.currentBalance >= reward.pointCost, 400, "Insufficient balance.");
  const claim: Claim = {
    id: claimId, systemId, accountId: account.id, rewardId, pointCost: reward.pointCost,
    referenceId, status: "Pending", notes: input.notes ?? null, staffNote: null, cancelReason: null,
    createdAt: new Date().toISOString(), handledAt: null, handledBy: null,
  };
  postLedger(state, account, { eventKey: "REDEEM", pointDelta: -reward.pointCost,
    referenceId: claim.id, description: `Exchanged points for ${reward.name}` }, false);
  reward.stockQuantity--;
  state.claims.push(claim);
  return { value: { success: true }, changed: true };
}

export const claimStatusInput = z.object({
  status: z.enum(["Fulfilled", "Cancelled"]), staffNote: note.nullish(), cancelReason: note.nullish(),
});
export function updateClaim(state: State, claim: Claim, input: z.infer<typeof claimStatusInput>, actor: string) {
  requireCondition(claim.status === "Pending", 409, "Only pending claims can be changed.");
  if (input.status === "Cancelled") {
    requireCondition(input.cancelReason, 400, "Enter a cancellation reason.");
    const account = state.accounts.find(row => row.id === claim.accountId);
    const reward = state.rewards.find(row => row.id === claim.rewardId);
    requireCondition(account && reward, 409, "The customer or reward record is missing.");
    requireCondition(validTotal(reward.stockQuantity + 1), 409, "The resulting stock exceeds the supported range.");
    postLedger(state, account, { eventKey: "REDEEM_CANCELLED", pointDelta: claim.pointCost,
      referenceId: claim.id, description: input.cancelReason }, false);
    reward.stockQuantity++;
  }
  Object.assign(claim, {
    status: input.status, handledBy: actor, handledAt: new Date().toISOString(),
    staffNote: input.staffNote || null, cancelReason: input.status === "Cancelled" ? input.cancelReason : null,
  });
  return claim;
}

export function reconcile(state: State, systemId: string, repair: boolean) {
  const totals = new Map<string, number>();
  for (const row of state.ledger) {
    if (row.systemId === systemId) totals.set(row.accountId, (totals.get(row.accountId) ?? 0) + row.pointDelta);
  }
  const mismatches = [];
  for (const account of state.accounts.filter(row => row.systemId === systemId)) {
    const expectedBalance = totals.get(account.id) ?? 0;
    if (account.currentBalance === expectedBalance) continue;
    mismatches.push({ accountId: account.id, externalUserId: account.externalUserId,
      currentBalance: account.currentBalance, expectedBalance });
    if (repair) {
      if (!validTotal(expectedBalance)) throw new ApiError(409, "Point history contains an invalid balance.");
      account.currentBalance = expectedBalance;
      account.updatedAt = new Date().toISOString();
    }
  }
  return { mismatchCount: mismatches.length, mismatches };
}
