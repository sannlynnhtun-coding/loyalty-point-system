import { byRecent, matches, page } from "@/shared/utils/query";
import { claimView } from "@/features/reward-claims/server/views";
import { history } from "@/features/points-ledger/server/history";
import { requireCondition } from "@/domain/errors";
import { adjustPoints, createAccount, findAccount } from "@/features/customers/server/accounts";
import { adjustmentInput, createAccountInput, updateAccountInput } from "@/features/customers/schemas";
import { name, points } from "@/domain/model";
import type { AdminContext, Output } from "@/server/api/context";
export function handleAccounts(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (path[0] === "accounts") {
        if (method === "GET" && path.length === 1) {
            access("accounts.GetAccounts");
            const rows = only(state.accounts).filter(row => matches(search, row.externalUserId, row.fullName, row.email, row.mobile) &&
                (!query.get("tier") || row.tier === query.get("tier")));
            return response(page(rows, query));
        }
        if (method === "GET" && path.length === 3 && path[2] === "history") {
            access("accounts.GetAccountHistory");
            return response(history(state, account().id));
        }
        if (method === "GET" && path.length === 2) {
            access("accounts.GetAccountById");
            return response(account());
        }
        if (method === "POST" && path.length === 1) {
            access("accounts.CreateAccount");
            return saved(createAccount(state, tenant(), createAccountInput.parse(body)), 201);
        }
        if (method === "PUT" && path.length === 2) {
            access("accounts.UpdateAccount");
            const row = account();
            const { fullName, email, mobile, tier } = updateAccountInput.parse(body);
            if (fullName !== undefined)
                row.fullName = fullName;
            if (email !== undefined)
                row.email = email;
            if (mobile !== undefined)
                row.mobile = mobile;
            if (tier !== undefined)
                row.tier = tier;
            row.updatedAt = new Date().toISOString();
            return saved(row);
        }
        if (method === "DELETE" && path.length === 2) {
            access("accounts.DeleteAccount");
            const row = account();
            requireCondition(!state.ledger.some(entry => entry.accountId === row.id) &&
                !state.claims.some(claim => claim.accountId === row.id), 409, "This customer has point history or reward claims.");
            state.accounts = state.accounts.filter(account => account !== row);
            return saved(undefined, 204);
        }
    }
}
export function handleQuickLookup(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (method === "GET" && path.join("/") === "admin/customers/quick-lookup") {
        access("admin.QuickLookup");
        const keys = ["externalUserId", "mobile", "email"] as const;
        requireCondition(keys.some(key => query.get(key)), 400, "Enter a customer ID, mobile number, or email.");
        const row = found(only(state.accounts).find(row => keys.every(key => !query.get(key) || row[key] === query.get(key))), "Customer not found.");
        return response({ ...row, accountId: row.id, recentPointHistory: history(state, row.id).slice(0, 10),
            availableRewards: state.rewards.filter(reward => reward.systemId === row.systemId && reward.isActive &&
                reward.stockQuantity > 0 && reward.pointCost <= row.currentBalance).map(row => ({ ...row, rewardId: row.id })),
            recentClaims: state.claims.filter(claim => claim.accountId === row.id).sort(byRecent).slice(0, 10).map(claim => claimView(state, claim)) });
    }
}
export function handleAdjustment(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (method === "POST" && path.join("/") === "admin/points/adjust") {
        access("admin.AdjustPoints");
        const system = tenant();
        const row = found(typeof body.accountId === "string" ? only(state.accounts).find(row => row.id === body.accountId) :
            findAccount(state, system, name.parse(body.externalUserId)), "Customer not found.");
        const input = adjustmentInput.parse({ ...body, accountId: row.id, direction: body.direction ?? body.adjustmentType });
        const previousBalance = row.currentBalance;
        adjustPoints(state, row, input);
        return saved({ accountId: row.id, externalUserId: row.externalUserId, previousBalance, newBalance: row.currentBalance });
    }
}
