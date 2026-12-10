"use client";
import { type ClaimView } from "@/features/reward-claims/types";
import { type Reward } from "@/features/rewards/types";
import { formatDate, formatNumber } from "@/shared/api/client";
import { DataTable, Status } from "@/shared/components/elements";
import { type SectionActions, take } from "@/shared/components/section-actions";

export function ClaimRows({ rows, actions }: { rows: ClaimView[]; actions: SectionActions }) {
  return <DataTable headings={["Reward", "Customer", "Claimed", "Points", "Status", "Actions"]}>
    {rows.map(row => <tr key={row.id}><td><strong>{row.rewardName}</strong>{row.notes && <small>{row.notes}</small>}</td>
      <td>{row.externalUserId}</td><td>{formatDate(row.createdAt)}</td><td>{formatNumber(row.pointCost)}</td>
      <td><Status value={row.status} />{(row.cancelReason || row.staffNote) && <small>{row.cancelReason || row.staffNote}</small>}</td>
      <td>{row.status === "Pending" && actions.has("admin.UpdateRedemptionStatus") &&
        <div className="row-actions">{(["Fulfilled", "Cancelled"] as const).map(status => {
          const cancel = status === "Cancelled";
          return <button className="button small" key={status} onClick={() => actions.edit({
            title: cancel ? "Cancel reward claim?" : "Fulfill reward claim?",
            description: cancel ? "The original points and one unit of stock will be restored." : "Mark this claim as collected by the customer.",
            label: cancel ? "Cancel claim" : "Fulfill claim", danger: cancel,
            fields: [
              ...(cancel ? [{ key: "cancelReason", label: "Cancellation reason", type: "textarea", required: true }] : []),
              { key: "staffNote", label: "Staff note", type: "textarea" },
            ],
            action: form => actions.mutate("admin/redemptions/" + row.id + "/status", "PUT", {
              status, cancelReason: take(form, "cancelReason") || null, staffNote: take(form, "staffNote") || null,
            }),
          })}>{cancel ? "Cancel" : "Fulfill"}</button>;
        })}</div>}
      </td></tr>)}
  </DataTable>;
}
