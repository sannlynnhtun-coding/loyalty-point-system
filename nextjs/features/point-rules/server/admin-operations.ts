import { ruleInput } from "@/features/point-rules/schemas";
import { matches, page } from "@/shared/utils/query";
import { ruleView } from "@/features/point-rules/server/views";
import { requireCondition } from "@/domain/errors";
import type { AdminContext, Output } from "@/server/api/context";
export function handleRules(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (prefix === "admin/rules") {
        if (method === "GET" && (path.length === 2 || (path.length === 3 && path[2] === "paged"))) {
            access(path[2] ? "admin.GetRulesPaged" : "admin.GetRules");
            const rows = only(state.rules).filter(row => matches(query.get("eventKey") ?? search, row.eventKey) &&
                (!query.get("status") || row.status === query.get("status"))).map(ruleView);
            return response(path[2] ? page(rows, query) : rows);
        }
        if (method === "POST" && path.length === 2) {
            access("admin.CreateRule");
            const input = ruleInput.parse(body);
            const id = Math.max(0, ...state.rules.map(row => row.id)) + 1;
            const row = { ...input, id, systemId: tenant(), status: "Draft" as const, publishedAt: null };
            state.rules.push(row);
            return saved(ruleView(row), 201);
        }
        if (method === "POST" && path.length === 4 && path[3] === "publish") {
            access("admin.PublishRule");
            const row = currentRule();
            requireCondition(row.status === "Draft", 409, "Only draft rules can be published.");
            for (const rule of state.rules) {
                if (rule.systemId === row.systemId && rule.eventKey === row.eventKey && rule.status === "Published")
                    rule.status = "Archived";
            }
            row.status = "Published";
            row.publishedAt = new Date().toISOString();
            return saved(ruleView(row));
        }
        if (method === "PUT" && path.length === 3) {
            access("admin.UpdateRule");
            const row = currentRule();
            requireCondition(row.status === "Draft", 409, "Only draft rules can be edited.");
            Object.assign(row, ruleInput.parse(body));
            return saved(ruleView(row));
        }
        if (method === "DELETE" && path.length === 3) {
            access("admin.DeleteRule");
            currentRule().status = "Archived";
            return saved();
        }
    }
}
