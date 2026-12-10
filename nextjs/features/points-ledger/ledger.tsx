"use client";
import { ArrowDownLeft, ArrowUpRight } from "lucide-react";
import { type LedgerView } from "@/features/points-ledger/types";
import { formatDate, formatNumber } from "@/shared/api/client";
import { DataTable } from "@/shared/components/elements";
export function Ledger({ rows }: { rows: LedgerView[] }) {
  return <DataTable headings={["Event", "Customer", "Date", "Points"]} empty="No transactions found." className="ledger-table">
    {rows.map(row => <tr key={row.id}>
      <td><div className="ledger-event">
        <span className={`ledger-icon ${row.pointDelta > 0 ? "credit" : "debit"}`} aria-hidden="true">
          {row.pointDelta > 0 ? <ArrowDownLeft size={16} /> : <ArrowUpRight size={16} />}
        </span><span><strong>{row.eventKey}</strong><small>{row.description}</small></span>
      </div></td>
      <td>{row.externalUserId || "—"}</td><td className="whitespace-nowrap">{formatDate(row.createdAt)}</td>
      <td className={row.pointDelta > 0 ? "positive" : row.pointDelta < 0 ? "negative" : undefined}>
        {row.pointDelta > 0 ? "+" : ""}{formatNumber(row.pointDelta)}
      </td>
    </tr>)}
  </DataTable>;
}
