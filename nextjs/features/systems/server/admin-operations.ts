import { systemInput } from "@/features/systems/schemas";
import { randomUUID } from "node:crypto";
import { matches, page } from "@/shared/utils/query";
import { systemView } from "@/features/systems/server/views";
import { requireCondition } from "@/domain/errors";
import { name } from "@/domain/model";
import type { AdminContext, Output } from "@/server/api/context";
export function handleSystems(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (path[0] === "systems") {
        if (method === "GET" && (path.length === 1 || (path.length === 2 && path[1] === "paged"))) {
            const viewer = access(path[1] ? "systems.GetSystemsPaged" : "systems.GetSystems");
            const rows = visibleSystems.filter(row => matches(search, row.displayName, row.systemId)).map(row => systemView(row, viewer));
            return response(path[1] ? page(rows, query, 12) : rows);
        }
        if (method === "POST" && path.length === 1) {
            const viewer = access("systems.CreateSystem");
            const input = systemInput.parse(body);
            requireCondition(!state.systems.some(row => row.systemId === input.systemId), 409, "System already exists.");
            const system = { ...input, apiKey: randomUUID(), createdAt: new Date().toISOString(), lastApiKeyRotatedAt: null };
            state.systems.push(system);
            return saved(systemView(system, viewer));
        }
        if (method === "PUT" && path.length === 2) {
            const viewer = access("systems.UpdateSystem");
            const system = found(visibleSystems.find(row => row.systemId === path[1]), "System not found.");
            system.displayName = name.parse(body.displayName);
            return saved(systemView(system, viewer));
        }
        if (method === "DELETE" && path.length === 2) {
            access("systems.DeleteSystem");
            const system = found(visibleSystems.find(row => row.systemId === path[1]), "System not found.");
            requireCondition(!state.members.some(row => row.systemId === system.systemId), 409, "This system has a merchant account.");
            requireCondition(![state.accounts, state.rewards, state.rules, state.ledger, state.claims, state.stock]
                .some(rows => rows.some(row => row.systemId === system.systemId)), 409, "This system contains loyalty records.");
            state.systems = state.systems.filter(row => row !== system);
            return saved(undefined, 204);
        }
    }
}
export function handleKeyRotation(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (method === "POST" && prefix === "admin/systems" && path.length === 4 && path[3] === "rotate-api-key") {
        access("admin.RotateApiKey");
        const row = found(visibleSystems.find(row => row.systemId === path[2]), "System not found.");
        row.apiKey = randomUUID();
        row.lastApiKeyRotatedAt = new Date().toISOString();
        return saved({ systemId: row.systemId, apiKey: row.apiKey, lastRotated: row.lastApiKeyRotatedAt });
    }
}
