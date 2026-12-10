import { randomUUID } from "node:crypto";
import { requireCondition } from "@/domain/errors";
import { points, type State, type Account } from "@/domain/model";
export const validTotal = (value: number) => points.safeParse(value).success;

export function postLedger(state: State, account: Account, entry: {
  eventKey: string; pointDelta: number; referenceId: string | null; description: string; metadata?: unknown;
}, earn: boolean) {
  const today = new Date();
  const expiry = new Date(today);
  expiry.setUTCFullYear(expiry.getUTCFullYear() + 1);
  const balance = account.currentBalance + entry.pointDelta;
  const lifetime = account.lifetimePoints + (earn ? entry.pointDelta : 0);
  requireCondition(validTotal(balance) && validTotal(lifetime), 400, "The resulting balance is outside the supported range.");

  if (entry.pointDelta < 0) {
    let remaining = -entry.pointDelta;
    const credits = state.ledger
      .filter(row => row.accountId === account.id && row.remainingPoints > 0)
      .sort((a, b) => (a.expiryDate ?? a.createdAt).localeCompare(b.expiryDate ?? b.createdAt));
    requireCondition(credits.reduce((total, row) => total + row.remainingPoints, 0) >= remaining, 409, "Point history requires reconciliation.");
    for (const row of credits) {
      const used = Math.min(remaining, row.remainingPoints);
      row.remainingPoints -= used;
      remaining -= used;
      if (!remaining) break;
    }
  }

  state.ledger.push({
    id: randomUUID(), systemId: account.systemId, accountId: account.id,
    ...entry, remainingPoints: Math.max(0, entry.pointDelta), createdAt: today.toISOString(),
    expiryDate: entry.pointDelta > 0 ? expiry.toISOString() : null,
  });
  account.currentBalance = balance;
  account.lifetimePoints = lifetime;
  account.updatedAt = today.toISOString();
}
