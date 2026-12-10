import { createAdminContext, type Output } from "./context";
import { ApiError } from "@/domain/errors";
import type { State } from "@/domain/model";
import type { verifyToken } from "@/server/auth/auth";
export type { Output } from "./context";
import { handleSystems, handleKeyRotation } from "@/features/systems/server/admin-operations";
import { handleAccounts, handleQuickLookup, handleAdjustment } from "@/features/customers/server/admin-operations";
import { handleRewards, handleStock } from "@/features/rewards/server/admin-operations";
import { handleOverview, handleStats } from "@/features/overview/server/admin-operations";
import { handleReports } from "@/features/daily-report/server/admin-operations";
import { handleRules } from "@/features/point-rules/server/admin-operations";
import { handleClaims } from "@/features/reward-claims/server/admin-operations";
import { handleLedger } from "@/features/points-ledger/server/admin-operations";
import { handleReconciliation } from "@/features/balance-check/server/admin-operations";
import { handleApplications } from "@/features/merchant-applications/server/admin-operations";
import { handleAccess } from "@/features/team-access/server/admin-operations";
export function adminOperation(state: State, token: ReturnType<typeof verifyToken>, method: string, path: string[], query: URLSearchParams, requestedSystem: string | undefined, raw: unknown): Output {
    const context = createAdminContext(state, token, method, path, query, requestedSystem, raw);
    {
        const result = handleSystems(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleAccounts(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleRewards(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleOverview(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleStats(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleReports(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleQuickLookup(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleAdjustment(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleStock(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleKeyRotation(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleRules(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleClaims(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleLedger(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleReconciliation(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleApplications(context);
        if (result !== undefined)
            return result;
    }
    {
        const result = handleAccess(context);
        if (result !== undefined)
            return result;
    }
    const { prefix } = context;
    throw new ApiError(prefix === "admin/rbac" || prefix === "admin/merchant-applications" ? 405 : 404, "API route not found.");
}
