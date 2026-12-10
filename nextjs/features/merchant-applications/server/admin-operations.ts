import { byRecent, matches, page } from "@/shared/utils/query";
import { merchantApplicationView, reviewMerchantApplication } from "@/features/merchant-applications/server/operations";
import { merchantStatus } from "@/domain/model";
import type { AdminContext, Output } from "@/server/api/context";
export function handleApplications(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (prefix === "admin/merchant-applications") {
        access("systems.CreateSystem");
        if (method === "GET" && path.length === 2) {
            const status = merchantStatus.optional().parse(query.get("status") || undefined);
            const rows = state.merchantApplications.filter(row => (!status || row.status === status) &&
                matches(search, row.shopName, row.email)).sort(byRecent).map(merchantApplicationView);
            return response(page(rows, query));
        }
        if (method === "POST" && path.length === 4 && (path[3] === "approve" || path[3] === "reject")) {
            return saved(reviewMerchantApplication(state, path[2], path[3], actor.username));
        }
    }
}
