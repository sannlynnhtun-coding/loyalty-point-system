import { byRecent, matches, page } from "@/shared/utils/query";
import type { AdminContext, Output } from "@/server/api/context";
export function handleLedger(context: AdminContext): Output | undefined {
    const { state, method, path, query, id, access, only, response, search, account, prefix } = context;
    if (method === "GET" && prefix === "admin/ledger" && path.length === 3 && ["search", "search-paged"].includes(path[2])) {
        access(path[2] === "search" ? "admin.SearchLedger" : "admin.SearchLedgerPaged");
        const userId = query.get("userId");
        const accountIds = new Set(only(state.accounts).filter(row => !userId || row.externalUserId === userId || row.id === userId).map(row => row.id));
        const rows = only(state.ledger).filter(row => accountIds.has(row.accountId) && matches(search, row.eventKey, row.description, row.referenceId))
            .sort(byRecent).map(({ metadata, ...row }) => ({ ...row, externalUserId: state.accounts.find(account => account.id === row.accountId)?.externalUserId ?? "" }));
        return response(path[2] === "search" ? rows : page(rows, query));
    }
}
