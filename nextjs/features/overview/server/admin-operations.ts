import { byRecent } from "@/shared/utils/query";
import { claimView } from "@/features/reward-claims/server/views";
import { report } from "@/features/daily-report/server/report";
import type { AdminContext, Output } from "@/server/api/context";
export function handleOverview(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (method === "GET" && path.join("/") === "admin/workspace/overview") {
        const has = (permission: string) => actor.permissions.includes(permission);
        return response({
            ...(has("admin.GetDashboardStats") && { stats: report(state, id, query, "stats") }),
            ...(has("admin.GetDashboardInsights") && { insights: report(state, id, query, "insights") }),
            ...(has("admin.GetPendingRedemptions") && { claims: only(state.claims).filter(row => row.status === "Pending")
                    .sort(byRecent).slice(0, 5).map(row => claimView(state, row)) }),
            ...(has("admin.SearchLedgerPaged") && { ledger: only(state.ledger).sort(byRecent).slice(0, 5)
                    .map(({ metadata, ...row }) => ({ ...row, externalUserId: state.accounts.find(account => account.id === row.accountId)?.externalUserId ?? "" })) }),
        });
    }
}
export function handleStats(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (method === "GET" && path.length === 2 && prefix === "admin/stats") {
        access("admin.GetDashboardStats");
        return response(report(state, id, query, "stats"));
    }
}
