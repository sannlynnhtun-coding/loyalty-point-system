import { authorize, type verifyToken } from "@/server/auth/auth";
import { requireCondition } from "@/domain/errors";
import { type State } from "@/domain/model";
export type Output = {
    body?: unknown;
    status?: number;
    changed?: boolean;
};
export function createAdminContext(state: State, token: ReturnType<typeof verifyToken>, method: string, path: string[], query: URLSearchParams, requestedSystem: string | undefined, raw: unknown) {
    const actor = authorize(state, token);
    requireCondition(!actor.systemId || !requestedSystem || requestedSystem === actor.systemId, 403, "This shop is outside your account.");
    const id = actor.systemId ?? requestedSystem;
    const access = (permission: string) => {
        requireCondition(actor.permissions.includes(permission), 403, "Your role does not grant access to this action.");
        return actor;
    };
    const only = <T extends {
        systemId: string;
    }>(rows: T[]) => rows.filter(row => !id || row.systemId === id);
    const visibleSystems = actor.systemId ? only(state.systems) : state.systems;
    const tenant = () => {
        requireCondition(id, 400, "x-system-id header is required.");
        requireCondition(state.systems.some(row => row.systemId === id), 404, "System not found.");
        return id;
    };
    const found = <T>(row: T | undefined, message: string): T => {
        requireCondition(row, 404, message);
        return row;
    };
    const response = (body: unknown, status = 200): Output => ({ body, status });
    const saved = (body?: unknown, status = 200): Output => ({ body, status, changed: true });
    const search = query.get("searchTerm") ?? "";
    const body = raw as Record<string, unknown>;
    const account = () => found(only(state.accounts).find(row => row.id === path[1]?.toLowerCase()), "Customer not found.");
    const reward = (key = path[1]) => found(only(state.rewards).find(row => row.id === key?.toLowerCase()), "Reward not found.");
    const currentRule = () => found(only(state.rules).find(row => String(row.id) === path[2]), "Rule not found.");
    const prefix = path.slice(0, 2).join("/");
    return { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix };
}
export type AdminContext = ReturnType<typeof createAdminContext>;
