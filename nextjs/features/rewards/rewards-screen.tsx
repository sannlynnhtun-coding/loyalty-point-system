"use client";
import { type Reward } from "@/features/rewards/types";
import { formatNumber } from "@/shared/api/client";
import { DataTable, Status } from "@/shared/components/elements";
import { type SectionActions, take, amount, text, numeric } from "@/shared/components/section-actions";

export function rewardEditor(actions: SectionActions, row?: Reward) {
  actions.edit({
    title: row ? "Edit reward" : "Add reward",
    fields: [text("name", "Name", row?.name), { key: "description", label: "Description", type: "textarea", value: row?.description },
      numeric("pointCost", "Point cost", row?.pointCost),
      ...(row ? [{ key: "status", label: "Status", options: ["Active", "Inactive"], value: row.isActive ? "Active" : "Inactive" }] :
        [numeric("stockQuantity", "Starting stock", 0, 0)])],
    action: form => actions.mutate(row ? "rewards/" + row.id : "rewards", row ? "PUT" : "POST", {
      name: take(form, "name"), description: take(form, "description"), pointCost: amount(form, "pointCost"),
      ...(row ? { isActive: take(form, "status") === "Active" } : { stockQuantity: amount(form, "stockQuantity") }),
    }),
  });
}

export function RewardRows({ rows, actions }: { rows: Reward[]; actions: SectionActions }) {
  return <DataTable headings={["Reward", "Point cost", "In stock", "Status", "Actions"]}>
    {rows.map(row => <tr key={row.id}><td><strong>{row.name}</strong>{row.description && <small>{row.description}</small>}</td>
      <td>{formatNumber(row.pointCost)} pts</td><td>{formatNumber(row.stockQuantity)}</td>
      <td><Status value={!row.isActive ? "Inactive" : !row.stockQuantity ? "Out of stock" : row.stockQuantity <= 5 ? "Low stock" : "Active"} /></td>
      <td><div className="row-actions">
        {actions.has("rewards.UpdateReward") && <button className="button small" onClick={() => rewardEditor(actions, row)}>Edit</button>}
        {actions.has("admin.AdjustRewardStock") && <button className="button small" onClick={() => actions.edit({
          title: "Restock reward", description: row.name,
          fields: [numeric("quantity", "Quantity to add"), { key: "reason", label: "Reason", type: "textarea", required: true }],
          action: form => actions.mutate("admin/rewards/" + row.id + "/stock-adjustments", "POST",
            { quantity: amount(form, "quantity"), reason: take(form, "reason") }),
        })}>Restock</button>}
        {row.isActive && actions.has("rewards.DeleteReward") && <button className="button small" onClick={() => actions.edit({
          title: "Deactivate reward?", description: row.name, label: "Deactivate",
          danger: true, action: () => actions.mutate("rewards/" + row.id, "DELETE"),
        })}>Deactivate</button>}
      </div></td></tr>)}
  </DataTable>;
}
