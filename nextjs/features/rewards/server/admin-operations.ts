import { rewardInput } from "@/features/rewards/schemas";
import { randomUUID } from "node:crypto";
import { z } from "zod";
import { matches, page } from "@/shared/utils/query";
import { name, note, points } from "@/domain/model";
import type { AdminContext, Output } from "@/server/api/context";
export function handleRewards(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (path[0] === "rewards") {
        if (method === "GET" && path.length === 1) {
            access("rewards.GetRewards");
            const rows = only(state.rewards).filter(row => matches(search, row.name, row.description)
                && (!query.has("isActive") || String(row.isActive) === query.get("isActive"))
                && (query.get("stockFilter") !== "LowStock" || row.stockQuantity <= 5)
                && (query.get("stockFilter") !== "OutOfStock" || row.stockQuantity === 0));
            return response(page(rows, query));
        }
        if (method === "GET" && path.length === 2) {
            access("rewards.GetRewardById");
            return response(reward());
        }
        if (method === "POST" && path.length === 1) {
            access("rewards.CreateReward");
            const input = rewardInput.parse(body);
            const row = { ...input, id: randomUUID(), systemId: tenant(), description: input.description ?? "",
                stockQuantity: input.stockQuantity ?? 0, isActive: input.isActive ?? true };
            state.rewards.push(row);
            return saved(row, 201);
        }
        if (method === "PUT" && path.length === 2) {
            access("rewards.UpdateReward");
            const row = reward();
            const input = rewardInput.parse(body);
            Object.assign(row, { ...input, description: input.description ?? "",
                stockQuantity: input.stockQuantity ?? row.stockQuantity, isActive: input.isActive ?? row.isActive });
            return saved(row);
        }
        if (method === "DELETE" && path.length === 2) {
            access("rewards.DeleteReward");
            reward().isActive = false;
            return saved(undefined, 204);
        }
    }
}
export function handleStock(context: AdminContext): Output | undefined {
    const { state, token, method, path, query, requestedSystem, raw, actor, id, access, only, visibleSystems, tenant, found, response, saved, search, body, account, reward, currentRule, prefix } = context;
    if (method === "POST" && prefix === "admin/rewards" && path.length === 4 && path[3] === "stock-adjustments") {
        const viewer = access("admin.AdjustRewardStock");
        const row = reward(path[2]);
        const input = z.object({ quantity: points.positive(), reason: note.min(1) }).parse(body);
        const previousStock = row.stockQuantity;
        row.stockQuantity = points.parse(previousStock + input.quantity);
        state.stock.push({ id: randomUUID(), systemId: row.systemId, rewardId: row.id, quantityDelta: input.quantity,
            reason: input.reason, createdAt: new Date().toISOString(), handledBy: viewer.username });
        return saved({ rewardId: row.id, previousStock, newStock: row.stockQuantity });
    }
}
