"use client";
import { type Account } from "@/features/customers/types";
import { type LedgerView } from "@/features/points-ledger/types";
import { formatNumber } from "@/shared/api/client";
import { DataTable } from "@/shared/components/elements";
import { type SectionActions, take, amount, text, numeric } from "@/shared/components/section-actions";

import { Ledger } from "@/features/points-ledger/ledger";
export function CustomerRows({ rows, actions }: { rows: Account[]; actions: SectionActions }) {
  return <DataTable headings={["Customer", "Contact", "Tier", "Balance", "Actions"]}>
    {rows.map(row => <tr key={row.id}>
      <td><strong>{row.fullName ?? row.externalUserId}</strong><small>{row.externalUserId}</small></td>
      <td>{row.email ?? row.mobile ?? "—"}{row.email && row.mobile && <small>{row.mobile}</small>}</td>
      <td>{row.tier}</td><td>{formatNumber(row.currentBalance)} pts</td>
      <td><div className="row-actions">
        {actions.has("accounts.GetAccountHistory") && <button className="button small" onClick={() => actions.selectAccount(row)}>History</button>}
        {actions.has("accounts.UpdateAccount") && <button className="button small" onClick={() => customerEditor(actions, row)}>Edit</button>}
        {actions.has("admin.AdjustPoints") && <button className="button small" onClick={() => actions.edit({
          title: "Adjust points", description: row.fullName ?? row.externalUserId,
          fields: [{ key: "direction", label: "Direction", options: ["Add", "Deduct"] }, numeric("points", "Points"),
            { key: "reason", label: "Reason", type: "textarea", required: true }],
          action: form => actions.mutate("admin/points/adjust", "POST", { accountId: row.id,
            direction: take(form, "direction"), points: amount(form, "points"), reason: take(form, "reason") }),
        })}>Adjust</button>}
        {actions.has("accounts.DeleteAccount") && <button className="button small" onClick={() => actions.edit({
          title: "Delete customer?", description: "Customers with point history or claims cannot be deleted.",
          danger: true, label: "Delete customer", action: () => actions.mutate("accounts/" + row.id, "DELETE"),
        })}>Delete</button>}
      </div></td>
    </tr>)}
  </DataTable>;
}

export function customerEditor(actions: SectionActions, row?: Account) {
  actions.edit({
    title: row ? "Edit customer" : "Add customer",
    fields: [...(row ? [] : [text("externalUserId", "Customer ID")]), text("fullName", "Full name", row?.fullName ?? "", false),
      { ...text("email", "Email", row?.email ?? "", false), type: "email" },
      { ...text("mobile", "Mobile", row?.mobile ?? "", false), type: "tel" }, text("tier", "Tier", row?.tier ?? "Bronze")],
    action: form => actions.mutate(row ? "accounts/" + row.id : "accounts", row ? "PUT" : "POST", {
      ...(!row && { externalUserId: take(form, "externalUserId") }), fullName: take(form, "fullName") || null,
      email: take(form, "email") || null, mobile: take(form, "mobile") || null, tier: take(form, "tier"),
    }),
  });
}

export function AccountHistory({ rows }: { rows: LedgerView[] }) { return <Ledger rows={rows} />; }
