import { ApiError } from "@/domain/errors";
import { validTotal } from "@/domain/points/ledger";
import type { State } from "@/domain/model";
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
