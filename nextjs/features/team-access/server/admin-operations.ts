import { randomUUID } from "node:crypto";
import { z } from "zod";
import { catalog, defaultRoles } from "@/server/auth/auth";
import { requireCondition } from "@/domain/errors";
import { usernameTaken } from "@/features/merchant-applications/server/operations";
import { name } from "@/domain/model";
import type { AdminContext, Output } from "@/server/api/context";
export function handleAccess(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (prefix === "admin/rbac") {
        access("rbac.Manage");
        const roles = [...state.roles, ...defaultRoles.filter(row => !state.roles.some(role => row.name === role.name))];
        if (method === "GET" && path.length === 2)
            return response({
                roles, permissions: catalog, users: state.members.map(({ passwordHash, ...member }) => member),
            });
        if (method === "POST" && path.length === 3 && path[2] === "roles") {
            const value = name.parse(body.name);
            requireCondition(!roles.some(role => role.name.toLowerCase() === value.toLowerCase()), 409, "That role already exists.");
            state.roles.push({ name: value, permissions: [] });
            return saved({ name: value }, 201);
        }
        if (method === "PUT" && path.length === 5 && path[2] === "roles" && path[4] === "permissions") {
            const role = found(roles.find(role => role.name === path[3]), "Role not found.");
            const permissions = [...new Set(z.array(z.string().refine(value => catalog.includes(value))).parse(body.permissions))];
            state.roles = state.roles.filter(row => row.name !== role.name);
            state.roles.push({ name: role.name, permissions });
            return saved();
        }
        if (method === "PUT" && path.length === 5 && path[2] === "users" && path[4] === "role") {
            const member = found(state.members.find(row => row.id === path[3]), "Member not found.");
            requireCondition(!member.systemId, 409, "Merchant permissions are managed by the shop account.");
            member.role = found(roles.find(role => role.name === body.name), "Role not found.").name;
            return saved();
        }
        if (method === "POST" && path.length === 3 && path[2] === "users") {
            const input = z.object({ username: name, passwordHash: z.string().regex(/^[a-f0-9]{32}:[a-f0-9]{128}$/i), role: name }).parse(body);
            requireCondition(!usernameTaken(state, input.username) &&
                !state.merchantApplications.some(row => row.email === input.username.toLowerCase() && row.status === "Pending"), 409, "That username is already in use.");
            requireCondition(roles.some(role => role.name === input.role), 400, "Choose an existing role.");
            const id = randomUUID();
            state.members.push({ ...input, id, active: true });
            return saved({ id, username: input.username, role: input.role, active: true }, 201);
        }
    }
}
