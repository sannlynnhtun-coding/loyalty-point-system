import { reconciliation } from "@/features/balance-check/server/reconciliation";
import type { AdminContext, Output } from "@/server/api/context";
export function handleReconciliation(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (method === "POST" && prefix === "admin/reconcile" && (path.length === 2 || (path.length === 3 && ["check", "repair"].includes(path[2])))) {
        const repair = path[2] === "repair";
        access(repair ? "admin.RepairBalances" : path[2] === "check" ? "admin.CheckBalances" : "admin.RunReconciliation");
        const result = reconciliation(state, id, repair);
        return repair && result.mismatchCount ? saved(result) : response(result);
    }
}
