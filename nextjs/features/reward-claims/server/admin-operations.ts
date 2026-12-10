import { byRecent, matches, page } from "@/shared/utils/query";
import { claimView } from "@/features/reward-claims/server/views";
import { history } from "@/features/points-ledger/server/history";
import { claimStatusInput } from "@/features/reward-claims/schemas";
import { updateClaim } from "@/features/reward-claims/server/claims";
import type { AdminContext, Output } from "@/server/api/context";
export function handleClaims(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (prefix === "admin/redemptions") {
        if (method === "GET" && path.length === 3 && ["pending", "history"].includes(path[2])) {
            access(path[2] === "pending" ? "admin.GetPendingRedemptions" : "admin.GetRedemptionHistory");
            const desired = path[2] === "pending" ? "Pending" : query.get("status");
            const rows = only(state.claims).filter(row => desired ? row.status === desired : row.status !== "Pending")
                .sort(byRecent).map(row => claimView(state, row))
                .filter(row => matches(search, row.externalUserId, row.rewardName, row.id));
            return response(page(rows, query));
        }
        if (method === "PUT" && path.length === 4 && path[3] === "status") {
            const viewer = access("admin.UpdateRedemptionStatus");
            const claim = found(only(state.claims).find(row => row.id === path[2]), "Reward claim not found.");
            const input = claimStatusInput.parse({ ...body, cancelReason: body.cancelReason ?? body.reason });
            return saved(claimView(state, updateClaim(state, claim, input, viewer.username)));
        }
    }
}
