
import { reconcile } from "@/features/balance-check/server/reconcile";
import { type State } from "@/domain/model";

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
