"use client";
import { type View } from "@/shared/layout/navigation";
import { BalanceCheck } from "@/features/balance-check/balance-check-screen";
import { DailyReport } from "@/features/daily-report/daily-report-screen";
import type { Reconcile } from "@/features/balance-check/types";
import type { Daily } from "@/features/daily-report/types";

import { type Account } from "@/features/customers/types";
import { type Actor } from "@/shared/types/actor";
import { type ClaimView } from "@/features/reward-claims/types";
import { type LedgerView } from "@/features/points-ledger/types";
import { type Page } from "@/shared/api/types";
import { type Reward } from "@/features/rewards/types";
import { type RuleView } from "@/features/point-rules/types";
import { type SystemView } from "@/features/systems/types";

import { LoadingRows } from "@/shared/components/elements";
import { MerchantApplications, type MerchantApplicationView } from "@/features/merchant-applications/applications-screen";
import { Ledger } from "@/features/points-ledger/ledger";
import { Overview, OverviewLoading, type OverviewData } from "@/features/overview/overview-screen";

import { Access, type AccessData } from "@/features/team-access/team-access-screen";
import { ApiGuide } from "@/features/integrations/api-guide";
import { ClaimRows } from "@/features/reward-claims/claims-screen";
import { CustomerRows } from "@/features/customers/customers-screen";
import { type SectionActions } from "@/shared/components/section-actions";
import { RewardRows } from "@/features/rewards/rewards-screen";
import { RuleRows } from "@/features/point-rules/point-rules-screen";
import { SystemRows } from "@/features/systems/systems-screen";
export function WorkspaceContent({ view, systemsLoading, systems, actions, scan, scanPending, has, runCheck, loading, data, navigate, allowed, account, actor }: { view: View; systemsLoading: boolean; systems: SystemView[]; actions: SectionActions; scan: Reconcile | null; scanPending: boolean; has: SectionActions["has"]; runCheck: (repair?: boolean) => Promise<void>; loading: boolean; data: unknown; navigate: (next: View, filter?: string) => void; allowed: (view: View) => boolean; account: Account | null; actor: Actor; }) {
    if (view === "integrations") return <ApiGuide />;
    if (view === "systems") return systemsLoading && !systems.length ? <LoadingRows /> : <SystemRows rows={systems} actions={actions} />;
    if (view === "reconciliation") return <BalanceCheck scan={scan} scanPending={scanPending} has={has} actions={actions} runCheck={runCheck} />;
    if (loading) return view === "overview" ? <OverviewLoading /> : <LoadingRows />;
    if (!data) return null;
    if (view === "overview") return <Overview data={data as OverviewData} go={navigate} canOpen={allowed} />;
    if (view === "customers") return account ? <Ledger rows={data as LedgerView[]} /> : <CustomerRows rows={(data as Page<Account>).items} actions={actions} />;
    if (view === "rewards") return <RewardRows rows={(data as Page<Reward>).items} actions={actions} />;
    if (view === "rules") return <RuleRows rows={(data as Page<RuleView>).items} actions={actions} />;
    if (view === "claims") return <ClaimRows rows={(data as Page<ClaimView>).items} actions={actions} />;
    if (view === "ledger") return <Ledger rows={(data as Page<LedgerView>).items} />;
    if (view === "merchants") return <MerchantApplications rows={(data as Page<MerchantApplicationView>).items} actions={actions} />;
    if (view === "access") return <Access data={data as AccessData} actor={actor} actions={actions} />;
    return <DailyReport report={data as Daily} />;
  }
