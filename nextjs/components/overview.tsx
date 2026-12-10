"use client";

import { ArrowDownLeft, ArrowRight, ArrowUpRight, Boxes, CalendarDays, Coins, Gift, UsersRound } from "lucide-react";
import { useState } from "react";
import { Button } from "@/shared/ui/button";
import { Skeleton } from "@/shared/ui/skeleton";
import type { ClaimView, Insights, LedgerView, Stats } from "@/shared/api/client";
import { formatDate, formatNumber } from "@/shared/api/client";
import { DataTable, EmptyState, Status } from "@/shared/components/elements";

export type OverviewData = { stats?: Stats; insights?: Insights; ledger?: LedgerView[]; claims?: ClaimView[] };
type OverviewDestination = "ledger" | "claims" | "customers" | "rewards";

export function OverviewLoading() {
  return <div role="status" aria-label="Loading overview">
    <div className="metrics">{[1, 2, 3, 4].map(item => <Skeleton key={item} className="metric-placeholder" />)}</div>
    <div className="overview-row"><Skeleton className="chart-placeholder" /><Skeleton className="chart-placeholder" /></div>
  </div>;
}

export function Overview({ data, go, canOpen }: {
  data: OverviewData; go: (view: OverviewDestination, filter?: string) => void; canOpen: (view: OverviewDestination) => boolean;
}) {
  const { stats, insights, ledger, claims } = data;
  const metrics = [
    { label: "Points issued", value: insights?.issuedPoints, detail: "Last 7 days", icon: Coins, color: "blue", view: "ledger" },
    { label: "Customers", value: stats?.userCount, detail: "Loyalty accounts", icon: UsersRound, color: "cyan", view: "customers" },
    { label: "Pending claims", value: stats?.pendingRedemptions, detail: "Awaiting fulfillment", icon: Gift, color: "amber", view: "claims" },
    { label: "Low-stock rewards", value: stats?.lowStockRewards, detail: "5 or fewer in stock", icon: Boxes, color: "violet", view: "rewards", filter: "LowStock" },
  ] as const;

  return <>
    {metrics.some(metric => metric.value !== undefined) && <div className="metrics" aria-label="Loyalty metrics">
      {metrics.map(metric => {
        if (metric.value === undefined) return null;
        const content = <>
          <span className="metric-icon-row"><span className={"metric-icon " + metric.color}><metric.icon size={18} aria-hidden="true" /></span>
            {canOpen(metric.view) && <ArrowUpRight className="metric-arrow" size={17} aria-hidden="true" />}</span>
          <span className="metric-label">{metric.label}</span>
          <strong>{formatNumber(metric.value)}</strong>
          <small>{metric.detail}</small>
        </>;
        return canOpen(metric.view)
          ? <button type="button" className="metric metric-link" key={metric.label}
            onClick={() => go(metric.view, "filter" in metric ? metric.filter : undefined)}>{content}</button>
          : <div className="metric" key={metric.label}>{content}</div>;
      })}
    </div>}
    {!stats && !insights && !ledger && !claims && <div className="panel"><EmptyState>No overview data is available for your role.</EmptyState></div>}
    {(insights || claims) && <div className="overview-row">
      {insights && <PointActivity insights={insights} />}
      {claims && <section className="panel queue-panel" aria-labelledby="claim-queue-title">
        <div className="panel-heading">
          <div><h2 id="claim-queue-title">Claim queue</h2><p>Rewards awaiting fulfillment</p></div>
          <span className="queue-count" aria-label={formatNumber(stats?.pendingRedemptions ?? claims.length) + " pending"}>
            {formatNumber(stats?.pendingRedemptions ?? claims.length)}
          </span>
        </div>
        {claims.length ? <ul className="claim-list">{claims.map(claim => <li key={claim.id}>
          <span className="claim-icon"><Gift size={17} aria-hidden="true" /></span>
          <span><strong>{claim.rewardName}</strong><small>{claim.externalUserId} · {formatNumber(claim.pointCost)} pts</small></span>
          <Status value={claim.status} />
        </li>)}</ul> : <EmptyState>No reward claims are waiting.</EmptyState>}
        {canOpen("claims") && <div className="queue-footer">
          <Button type="button" variant="outline" className="button" onClick={() => go("claims")}>View reward claims <ArrowRight size={16} /></Button>
        </div>}
      </section>}
    </div>}
    {ledger && <section className="panel ledger-panel" aria-labelledby="recent-transactions-title">
      <div className="panel-heading"><div><h2 id="recent-transactions-title">Recent transactions</h2><p>Latest entries in the points ledger</p></div>
        {canOpen("ledger") && <Button type="button" variant="outline" className="button" onClick={() => go("ledger")}>View ledger <ArrowRight size={15} /></Button>}
      </div>
      <Ledger rows={ledger} />
    </section>}
  </>;
}

function PointActivity({ insights }: { insights: Insights }) {
  const [selected, setSelected] = useState<string>();
  const movement = insights.dailyPointMovement;
  const max = Math.max(1, ...movement.flatMap(day => [day.issuedPoints, day.redeemedPoints]));
  const magnitude = 10 ** Math.max(0, Math.floor(Math.log10(max / 4)));
  const step = Math.ceil(max / (4 * magnitude)) * magnitude;
  const selectedDay = movement.find(day => day.date === selected);
  const hasActivity = movement.some(day => day.issuedPoints || day.redeemedPoints);
  const unitNumber = Intl.NumberFormat("en", { notation: "compact", maximumFractionDigits: 1 });

  return <section className="panel chart-panel" aria-labelledby="point-activity-title">
    <div className="panel-heading">
      <div><h2 id="point-activity-title">Point activity</h2><p>Points issued and redeemed · UTC</p></div>
      <span className="range"><CalendarDays size={15} aria-hidden="true" /> Last 7 days</span>
    </div>
    {hasActivity ? <>
      <div className="chart-legend" aria-live="polite">
        <span><i className="issued" /><strong>{formatNumber(selectedDay?.issuedPoints ?? insights.issuedPoints)}</strong> issued</span>
        <span><i className="redeemed" /><strong>{formatNumber(selectedDay?.redeemedPoints ?? insights.redeemedPoints)}</strong> redeemed</span>
        {selectedDay && <button type="button" className="link-button chart-reset" aria-label="Reset to weekly totals"
          onClick={() => setSelected(undefined)}>{formatDate(selectedDay.date)} ×</button>}
      </div>
      <div className="chart-frame">
        <div className="chart-axis" aria-hidden="true">{[4, 3, 2, 1, 0].map((tick, index) =>
          <small key={tick} style={{ top: index * 25 + "%" }}>{unitNumber.format(tick * step)}</small>)}</div>
        <div className="chart">
          <div className="chart-grid" aria-hidden="true"><i /><i /><i /><i /><i /></div>
          {movement.map(day => <button type="button" className="chart-day" key={day.date} aria-pressed={selectedDay?.date === day.date}
            aria-label={`${formatDate(day.date)}, ${formatNumber(day.issuedPoints)} issued, ${formatNumber(day.redeemedPoints)} redeemed`}
            onClick={() => setSelected(current => current === day.date ? undefined : day.date)}>
            <span className="bars" aria-hidden="true">
              <span className="issued" style={{ height: `${100 * day.issuedPoints / (4 * step)}%` }} />
              <span className="redeemed" style={{ height: `${100 * day.redeemedPoints / (4 * step)}%` }} />
            </span><small>{formatDate(day.date)}</small>
          </button>)}
        </div>
      </div>
    </> : <EmptyState>Point activity will appear after the first transaction.</EmptyState>}
  </section>;
}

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
