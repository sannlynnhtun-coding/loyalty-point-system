"use client";

import type { MerchantApplication } from "@/domain/model";
import { formatDate } from "@/shared/api/client";
import { DataTable, Status } from "@/shared/components/elements";
import type { SectionActions } from "@/shared/components/section-actions";

export type MerchantApplicationView = Omit<MerchantApplication, "passwordHash">;

export function MerchantApplications({ rows, actions }: { rows: MerchantApplicationView[]; actions: SectionActions }) {
  return <DataTable headings={["Shop", "Applicant", "Submitted", "Status", "Actions"]} empty="No merchant applications found.">
    {rows.map(row => <tr key={row.id}>
      <td><strong>{row.shopName}</strong>{row.systemId && <small>{row.systemId}</small>}</td>
      <td>{row.email}</td>
      <td>{formatDate(row.createdAt)}</td>
      <td><Status value={row.status} />{row.reviewedAt && <small>{formatDate(row.reviewedAt)} · {row.reviewedBy}</small>}</td>
      <td>{row.status === "Pending" && <div className="row-actions">
        <button className="button small primary" onClick={() => actions.edit({
          title: "Approve merchant application?", description: "Create a shop for " + row.shopName + " and allow its owner to sign in.",
          label: "Approve application", action: () => actions.mutate("admin/merchant-applications/" + row.id + "/approve", "POST"),
        })}>Approve</button>
        <button className="button small" onClick={() => actions.edit({
          title: "Reject merchant application?", description: row.shopName + " will need to submit another application to be considered.",
          label: "Reject application", danger: true, action: () => actions.mutate("admin/merchant-applications/" + row.id + "/reject", "POST"),
        })}>Reject</button>
      </div>}</td>
    </tr>)}
  </DataTable>;
}
