export { claimInput, claimStatusInput } from "@/features/reward-claims/schemas";
export { claimReward, updateClaim } from "@/features/reward-claims/server/claims";
export { eventSchema } from "@/features/point-rules/schemas";
export { processEvent } from "@/features/point-rules/server/award";
import { createAccount, findAccount } from "@/features/customers/server/accounts";
import { validTotal } from "@/domain/points/ledger";
export { createAccount, findAccount, adjustPoints } from "@/features/customers/server/accounts";
export { createAccountInput, updateAccountInput, adjustmentInput } from "@/features/customers/schemas";

import { ApiError } from "./errors";
import { type State } from "@/domain/model";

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
