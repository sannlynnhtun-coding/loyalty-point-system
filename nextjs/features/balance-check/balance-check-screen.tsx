"use client";
import { DataTable } from "@/shared/components/elements";
import type { SectionActions } from "@/shared/components/section-actions";
import type { Reconcile } from "./types";
export function BalanceCheck({ scan, scanPending, has, actions, runCheck }: { scan: Reconcile | null; scanPending: boolean; has: SectionActions["has"]; actions: SectionActions; runCheck: (repair?: boolean) => Promise<void> }) {
 return <>
      <div className="actions start"><button className="button primary" onClick={() => void runCheck()} disabled={scanPending}>
        {scanPending ? "Checking…" : "Check balances"}</button>
        {!!scan?.mismatchCount && has("admin.RepairBalances") && <button className="button" onClick={() => actions.edit({
          title: "Repair balances?", description: "Set mismatched balances to the current ledger totals.",
          label: "Repair balances", action: () => runCheck(true),
        })}>Repair balances</button>}</div>
      {scan && <DataTable headings={["Customer", "Stored balance", "Ledger balance"]} empty="All checked balances match their ledger.">
        {scan.mismatches.map(row => <tr key={row.accountId}><td>{row.externalUserId}</td><td>{row.currentBalance}</td><td>{row.expectedBalance}</td></tr>)}
      </DataTable>}
    </>;
}
