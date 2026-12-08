"use client";

import { ArrowRight, Boxes, Gift, TrendingUp, Users } from "lucide-react";
import type { ClaimView, Insights, LedgerView, Stats } from "./client";
import { formatDate, formatNumber } from "./client";
import { DataTable, Status } from "./elements";

export type OverviewData = { stats?: Stats; insights?: Insights; ledger?: LedgerView[]; claims?: ClaimView[] };

export function Overview({ data, go }: { data: OverviewData; go: (view: "ledger" | "claims") => void }) {
  const { stats, insights, ledger, claims } = data;
  const metrics = [
    { label: "Points issued", value: insights?.issuedPoints, foot: "Last 7 days", icon: TrendingUp, color: "mint" },
    { label: "Customers", value: stats?.userCount, foot: "Loyalty accounts", icon: Users, color: "sky" },
    { label: "Pending claims", value: stats?.pendingRedemptions, foot: "Awaiting action", icon: Gift, color: "peach" },
    { label: "Low stock rewards", value: stats?.lowStockRewards, foot: "5 or fewer available", icon: Boxes, color: "lilac" },
  ].filter(metric => metric.value !== undefined);
  const movement = insights?.dailyPointMovement ?? [];
  const maximum = Math.max(1, ...movement.flatMap(day => [day.issuedPoints, day.redeemedPoints]));
  return <>
    {!!metrics.length && <div className="metrics">{metrics.map(metric => <article className="metric" key={metric.label}>
      <div className="metric-top"><span>{metric.label}</span><span className={"metric-icon " + metric.color}><metric.icon size={18} /></span></div>
      <strong>{formatNumber(metric.value!)}</strong><small>{metric.foot}</small>
    </article>)}</div>}
    {!stats && !insights && !ledger && !claims && <p className="panel quiet">Your role has access to the sections listed in the sidebar.</p>}
    {(insights || claims) && <div className="overview-row">
      {insights && <section className="panel chart-panel">
        <div className="panel-heading"><div><h2>Point activity</h2><p>Daily points issued and redeemed · UTC</p></div><span className="range">Last 7 days</span></div>
        {movement.some(day => day.issuedPoints || day.redeemedPoints) ? <>
          <div className="chart">
            <div className="chart-grid" aria-hidden="true"><i /><i /><i /><i /></div>
            {movement.map(day => <div className="chart-day" key={day.date}>
              <div className="bars" role="img" aria-label={formatDate(day.date) + ", " + day.issuedPoints + " issued, " + day.redeemedPoints + " redeemed"}>
                <span title={formatNumber(day.issuedPoints) + " issued"} style={{ height: 100 * day.issuedPoints / maximum + "%" }} />
                <span title={formatNumber(day.redeemedPoints) + " redeemed"} style={{ height: 100 * day.redeemedPoints / maximum + "%" }} />
              </div><small>{formatDate(day.date)}</small>
            </div>)}
          </div>
          <div className="chart-legend"><span><i /> Issued</span><span><i /> Redeemed</span></div>
        </> : <p className="quiet">Point activity for this period will appear after the first transaction.</p>}
      </section>}
      {claims && <section className="panel">
        <div className="panel-heading"><div><h2>Claim queue</h2><p>Rewards awaiting fulfillment</p></div></div>
        {claims.length ? <ul className="claim-list">{claims.map(claim => <li key={claim.id}>
          <span className="claim-icon"><Gift size={18} /></span><span><strong>{claim.rewardName}</strong><small>{claim.externalUserId} · {formatNumber(claim.pointCost)} pts</small></span>
          <Status value={claim.status} />
        </li>)}</ul> : <p className="quiet">No reward claims are waiting.</p>}
        <button className="link-button" onClick={() => go("claims")}>Open reward claims <ArrowRight size={16} /></button>
      </section>}
    </div>}
    {ledger && <section className="panel">
      <div className="panel-heading"><div><h2>Recent transactions</h2><p>Latest entries in the points ledger</p></div>
        <button className="button" onClick={() => go("ledger")}>View ledger <ArrowRight size={15} /></button>
      </div>
      <Ledger rows={ledger} />
    </section>}
  </>;
}

export function Ledger({ rows }: { rows: LedgerView[] }) {
  return <DataTable headings={["Event", "Customer", "Date", "Points"]} empty="No transactions found.">
    {rows.map(row => <tr key={row.id}>
      <td><strong>{row.eventKey}</strong><small>{row.description}</small></td>
      <td>{row.externalUserId || "—"}</td><td className="whitespace-nowrap">{formatDate(row.createdAt)}</td>
      <td className={row.pointDelta > 0 ? "positive" : "negative"}>{row.pointDelta > 0 ? "+" : ""}{formatNumber(row.pointDelta)}</td>
    </tr>)}
  </DataTable>;
}
