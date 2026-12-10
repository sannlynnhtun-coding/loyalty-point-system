import { DataTable } from "@/shared/components/elements";
import { formatNumber } from "@/shared/api/client";
import type { Daily } from "./types";
export function DailyReport({ report }: { report: Daily }) {
 return <DataTable headings={["Metric", "Total"]}>{([
      ["Points issued", report.issuedPoints], ["Points redeemed", report.redeemedPoints],
      ["Current pending claims", report.pendingClaims], ["Current low-stock rewards", report.lowStockRewards],
    ] as const).map(([name, value]) => <tr key={name}><td><strong>{name}</strong></td><td>{formatNumber(value)}</td></tr>)}</DataTable>;
}
