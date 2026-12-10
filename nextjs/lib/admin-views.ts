import { requireCondition } from "./errors";
import { reconcile } from "./loyalty";
import { type Claim, type Rule, type State, type System } from "@/domain/model";
import { type Actor } from "./auth";

export const ruleView = (rule: Rule) => ({ ...rule, isActive: rule.status === "Published" });
export const systemView = (system: System, actor: Actor) => ({
  ...system, apiKey: actor.permissions.includes("systems.ViewCredentials") ? system.apiKey : null,
});
export const byRecent = <T extends { createdAt: string }>(a: T, b: T) => b.createdAt.localeCompare(a.createdAt);
export const matches = (search: string, ...values: (string | null | undefined)[]) =>
  !search || values.some(value => value?.toLocaleLowerCase().includes(search.toLocaleLowerCase()));

export function page<T>(rows: T[], query: URLSearchParams, defaultSize = 10) {
  const integer = (key: string, fallback: number, max: number) => {
    const value = Number(query.get(key) ?? fallback);
    return Number.isSafeInteger(value) && value > 0 ? Math.min(value, max) : fallback;
  };
  const page = integer("page", 1, Number.MAX_SAFE_INTEGER);
  const pageSize = integer("pageSize", defaultSize, 100);
  return { items: rows.slice((page - 1) * pageSize, page * pageSize), page, pageSize,
    totalCount: rows.length, totalPages: Math.ceil(rows.length / pageSize) };
}

export function claimView(state: State, claim: Claim) {
  return { ...claim, redeemedAt: claim.createdAt,
    externalUserId: state.accounts.find(row => row.id === claim.accountId)?.externalUserId ?? "",
    rewardName: state.rewards.find(row => row.id === claim.rewardId)?.name ?? "" };
}

export function history(state: State, accountId: string) {
  return state.ledger.filter(row => row.accountId === accountId).sort(byRecent).map(row => {
    const claim = state.claims.find(claim => claim.id === row.referenceId && claim.accountId === row.accountId);
    return { ...row, externalUserId: state.accounts.find(account => account.id === accountId)?.externalUserId ?? "",
      rewardId: claim?.rewardId ?? null, redemptionStatus: claim?.status ?? null, redeemedAt: claim?.createdAt ?? null,
      rewardName: claim ? state.rewards.find(reward => reward.id === claim.rewardId)?.name ?? null : null };
  });
}

function pointsMovement(rows: State["ledger"]) {
  const issuedPoints = rows.filter(row => row.pointDelta > 0 && row.eventKey !== "REDEEM_CANCELLED").reduce((total, row) => total + row.pointDelta, 0);
  const redeemedPoints = rows.filter(row => row.eventKey === "REDEEM").reduce((total, row) => total - row.pointDelta, 0);
  return { issuedPoints, redeemedPoints };
}

export function report(state: State, id: string | undefined, query: URLSearchParams, operation: string) {
  const scoped = <T extends { systemId: string }>(rows: T[]) => rows.filter(row => !id || row.systemId === id);
  const accounts = scoped(state.accounts);
  const ledger = scoped(state.ledger);
  const claims = scoped(state.claims);
  const pending = claims.filter(row => row.status === "Pending");
  const lowStockRewards = scoped(state.rewards).filter(row => row.isActive && row.stockQuantity <= 5).length;
  if (operation === "stats") return { systemsCount: id ? 1 : state.systems.length, userCount: accounts.length,
    rulesCount: scoped(state.rules).length, pendingRedemptions: pending.length, lowStockRewards };
  const date = (query.get("date") ?? new Date().toISOString()).slice(0, 10);
  requireCondition(/^\d{4}-\d{2}-\d{2}$/.test(date) && Number.isFinite(Date.parse(date)), 400, "Enter a valid report date.");
  if (operation === "daily") return { date, systemId: id ?? null, ...pointsMovement(ledger.filter(row => row.createdAt.startsWith(date))),
    pendingClaims: pending.length, lowStockRewards };

  const today = new Date(date + "T00:00:00Z");
  const dailyPointMovement = Array.from({ length: 7 }, (_, index) => {
    const day = new Date(today);
    day.setUTCDate(day.getUTCDate() - 6 + index);
    const key = day.toISOString().slice(0, 10);
    return { date: key, ...pointsMovement(ledger.filter(row => row.createdAt.startsWith(key))) };
  });
  const week = ledger.filter(row => row.createdAt.slice(0, 10) >= dailyPointMovement[0].date && row.createdAt.slice(0, 10) <= date);
  const rank = (labels: string[]) => {
    const counts = new Map<string, number>();
    for (const label of labels) counts.set(label, (counts.get(label) ?? 0) + 1);
    return [...counts].map(([label, count]) => ({ label, count })).sort((a, b) => b.count - a.count).slice(0, 5);
  };
  const ages = pending.map(row => Math.max(0, (Date.now() - Date.parse(row.createdAt)) / 3600000));
  return { ...pointsMovement(week), netPointsMovement: week.reduce((total, row) => total + row.pointDelta, 0),
    dailyPointMovement, averagePendingAgeHours: ages.length ? ages.reduce((a, b) => a + b) / ages.length : 0,
    oldestPendingAgeHours: ages.reduce((max, age) => Math.max(max, age), 0), topEventKeys: rank(week.map(row => row.eventKey)),
    topRewards: rank(claims.filter(row => row.createdAt.slice(0, 10) >= dailyPointMovement[0].date && row.createdAt.slice(0, 10) <= date)
      .map(row => claimView(state, row).rewardName)) };
}

export function reconciliation(state: State, systemId: string | undefined, repair: boolean) {
  const systems = state.systems.filter(row => !systemId || row.systemId === systemId);
  const discrepancies = systems.flatMap(system => reconcile(state, system.systemId, repair).mismatches.map(row => ({
    ...row, systemId: system.systemId, systemName: system.displayName,
    storedBalance: row.currentBalance, ledgerBalance: row.expectedBalance,
    difference: row.currentBalance - row.expectedBalance, status: repair ? "Repaired" : "Mismatch",
  })));
  return { mismatchCount: discrepancies.length, mismatches: discrepancies,
    discrepancies, repairedCount: repair ? discrepancies.length : 0 };
}
