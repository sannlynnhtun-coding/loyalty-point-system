"use client";

import { Clipboard, Eye, EyeOff, ExternalLink, Plus, Search } from "lucide-react";
import { useState } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { type Account, type Actor, type ClaimView, type LedgerView, type Reward, type RuleView, type SystemView, formatDate, formatNumber } from "./client";
import { DataTable, type Dialog, type Field, Status } from "./elements";
import { Ledger } from "./overview";
import { RulePreview } from "./rule-preview";

export type SectionActions = {
  has: (permission: string) => boolean;
  edit: (dialog: Dialog) => void;
  mutate: (path: string, method: string, body?: unknown) => Promise<void>;
  selectAccount: (value: Account | null) => void;
  notify: (value: string) => void;
};
const take = (form: FormData, field: string) => String(form.get(field) ?? "").trim();
const amount = (form: FormData, field: string) => Number(take(form, field));
const text = (key: string, label: string, value = "", required = true): Field => ({ key, label, value, required });
const numeric = (key: string, label: string, value?: number, min = 1): Field => ({ key, label, value, type: "number", required: true, min, max: 2147483647 });

export function SearchBox({ onSearch, placeholder }: { onSearch: (value: string) => void; placeholder: string }) {
  return <form className="search" onSubmit={event => {
    event.preventDefault();
    onSearch(take(new FormData(event.currentTarget), "search"));
  }}>
    <span className="search-field"><Search size={16} aria-hidden="true" />
      <Input name="search" aria-label={placeholder} placeholder={placeholder} type="search"
        onChange={event => { if (!event.currentTarget.value) onSearch(""); }} />
    </span>
    <Button type="submit" variant="outline" className="button">Search</Button>
  </form>;
}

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

export function ruleEditor(actions: SectionActions, row?: RuleView) {
  actions.edit({
    title: row ? "Edit point rule" : "Add point rule",
    fields: [text("eventKey", "Event key", row?.eventKey), { key: "calculationType", label: "Calculation", options: ["Ratio", "Flat", "Percentage"], value: row?.calculationType },
      { ...numeric("value", "Rule value", row?.value, 0.01), step: "any", hint: "Flat: enter points per event. Percentage: enter 10 for 10%. Ratio: enter the purchase amount needed for 1 point." },
      { key: "previewAmount", label: "Test purchase amount", type: "number", value: 750, min: 0, step: "any", hint: "Preview only; this amount is not saved with the rule." }],
    preview: values => <RulePreview values={values} />,
    action: form => actions.mutate(row ? "admin/rules/" + row.id : "admin/rules", row ? "PUT" : "POST", {
      eventKey: take(form, "eventKey"), calculationType: take(form, "calculationType"), value: amount(form, "value"),
    }),
  });
}

export function RuleRows({ rows, actions }: { rows: RuleView[]; actions: SectionActions }) {
  return <DataTable headings={["Event", "Calculation", "Value", "Status", "Actions"]}>
    {rows.map(row => <tr key={row.id}><td><strong>{row.eventKey}</strong></td><td>{row.calculationType}</td>
      <td>{formatNumber(row.value)}{row.calculationType === "Percentage" && "%"}</td><td><Status value={row.status} /></td><td><div className="row-actions">
        {row.status === "Draft" && actions.has("admin.UpdateRule") && <button className="button small" onClick={() => ruleEditor(actions, row)}>Edit</button>}
        {row.status === "Draft" && actions.has("admin.PublishRule") && <button className="button small" onClick={() => actions.edit({
          title: "Publish rule?", description: "Publishing replaces the current published rule for " + row.eventKey + ".", label: "Publish",
          action: () => actions.mutate("admin/rules/" + row.id + "/publish", "POST"),
        })}>Publish</button>}
        {row.status !== "Archived" && actions.has("admin.DeleteRule") && <button className="button small" onClick={() => actions.edit({
          title: "Archive rule?", description: row.eventKey, label: "Archive",
          action: () => actions.mutate("admin/rules/" + row.id, "DELETE"),
        })}>Archive</button>}
      </div></td></tr>)}
  </DataTable>;
}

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

export function systemEditor(actions: SectionActions, row?: SystemView) {
  actions.edit({
    title: row ? "Rename system" : "Add system",
    fields: [...(row ? [] : [text("systemId", "System ID")]), text("displayName", "Display name", row?.displayName)],
    action: form => actions.mutate(row ? "systems/" + row.systemId : "systems", row ? "PUT" : "POST",
      { displayName: take(form, "displayName"), systemId: take(form, "systemId") }),
  });
}

export function SystemRows({ rows, actions }: { rows: SystemView[]; actions: SectionActions }) {
  const [visible, setVisible] = useState<string[]>([]);
  return <DataTable headings={["System", "Integration key", "Actions"]}>
    {rows.map(row => <tr key={row.systemId}>
      <td><strong>{row.displayName}</strong><small>{row.systemId}</small></td>
      <td>{row.apiKey ? <div className="row-actions">
        <code>{visible.includes(row.systemId) ? row.apiKey : "•••• •••• ••••"}</code>
        <button className="button small icon-button" aria-label={visible.includes(row.systemId) ? "Hide API key" : "Show API key"} onClick={() => setVisible(keys =>
          keys.includes(row.systemId) ? keys.filter(key => key !== row.systemId) : [...keys, row.systemId])}>
          {visible.includes(row.systemId) ? <EyeOff size={15} /> : <Eye size={15} />}
        </button>
        <button className="button small icon-button" aria-label="Copy API key" onClick={async () => {
          try { await navigator.clipboard.writeText(row.apiKey!); actions.notify("API key copied."); }
          catch { actions.notify("Clipboard unavailable. Use Show API key to copy manually."); }
        }}><Clipboard size={15} /></button>
      </div> : <span className="muted">Restricted</span>}</td>
      <td><div className="row-actions">
        {actions.has("systems.UpdateSystem") && <button className="button small" onClick={() => systemEditor(actions, row)}>Rename</button>}
        {actions.has("admin.RotateApiKey") && <button className="button small" onClick={() => actions.edit({
          title: "Rotate API key?", description: "Update the connected integration immediately after rotation.", label: "Rotate key",
          danger: true, action: () => actions.mutate("admin/systems/" + row.systemId + "/rotate-api-key", "POST"),
        })}>Rotate key</button>}
        {actions.has("systems.DeleteSystem") && <button className="button small" onClick={() => actions.edit({
          title: "Delete system?", description: "Systems with loyalty records cannot be deleted.", label: "Delete system",
          danger: true, action: () => actions.mutate("systems/" + row.systemId, "DELETE"),
        })}>Delete</button>}
      </div></td>
    </tr>)}
  </DataTable>;
}

export function NewButton({ children, onClick }: { children: string; onClick: () => void }) {
  return <Button type="button" className="button primary" onClick={onClick}><Plus size={16} aria-hidden="true" /> {children}</Button>;
}

export function ApiGuide() {
  return <div className="api-guide">
    <div>
      <a className="button primary" href="/api-reference" target="_blank" rel="noopener noreferrer">
        Open API reference <ExternalLink size={16} aria-hidden="true" />
      </a>{" "}
      <a className="button" href="/api-workflow" target="_blank" rel="noopener noreferrer">
        Workflow simulator <ExternalLink size={16} aria-hidden="true" />
      </a>
    </div>
    <p>Send <code>x-system-id</code> and <code>x-api-key</code> on each integration request. Find the credentials in Systems.</p>
    <DataTable headings={["Method", "Endpoint", "Use"]}>{[
      ["POST", "/api/v1/events/process", "Award points using a published rule."],
      ["GET", "/api/v1/accounts/lookup/{externalUserId}", "Read a customer balance."],
      ["GET", "/api/v1/rewards/active", "List active rewards."],
      ["POST", "/api/v1/redemption/claim", "Reserve a reward and deduct points."],
    ].map(([method, path, use]) => <tr key={path}><td><code>{method}</code></td><td><code>{path}</code></td><td>{use}</td></tr>)}</DataTable>
    <p>Reuse the same <code>referenceId</code> when retrying an award or claim. Use a new reference for each intentional transaction.</p>
  </div>;
}

export function AccountHistory({ rows }: { rows: LedgerView[] }) { return <Ledger rows={rows} />; }

export type AccessData = { roles: { name: string; permissions: string[] }[]; permissions: string[]; users: { id: string; username: string; role: string; active: boolean; systemId?: string }[] };
export function Access({ data, actor, actions }: { data: AccessData; actor: Actor; actions: SectionActions }) {
  const roles = data.roles.map(role => role.name);
  return <>
    <div className="panel-heading"><div><h2>Team members</h2><p>Signed in as {actor.username}</p></div>
      <NewButton onClick={() => actions.edit({
        title: "Add team member", fields: [text("username", "Username"),
          { key: "password", label: "Temporary password", type: "password", required: true, hint: "Use at least 14 characters." },
          { key: "role", label: "Role", options: roles }],
        action: form => actions.mutate("admin/rbac/users", "POST", {
          username: take(form, "username"), password: String(form.get("password") ?? ""), role: take(form, "role"),
        }),
      })}>Add member</NewButton></div>
    <DataTable headings={["Username", "Role", "Actions"]}>{data.users.map(user => <tr key={user.id}>
      <td>{user.username}</td><td>{user.role}</td><td>{!user.systemId && <button className="button small" onClick={() => actions.edit({
        title: "Change role", description: user.username, fields: [{ key: "role", label: "Role", options: roles, value: user.role }],
        action: form => actions.mutate("admin/rbac/users/" + user.id + "/role", "PUT", { name: take(form, "role") }),
      })}>Change role</button>}</td>
    </tr>)}</DataTable>
    <div className="panel-heading subheading"><h2>Roles</h2><NewButton onClick={() => actions.edit({
      title: "Add role", fields: [text("name", "Role name")],
      action: form => actions.mutate("admin/rbac/roles", "POST", { name: take(form, "name") }),
    })}>Add role</NewButton></div>
    <div className="role-list">{data.roles.map(role => <details key={role.name}>
      <summary>{role.name} <small>{role.permissions.length} permissions</small></summary>
      <form onSubmit={event => {
        event.preventDefault();
        const permissions = new FormData(event.currentTarget).getAll("permission");
        actions.edit({ title: "Save role permissions?", description: role.name,
          action: () => actions.mutate("admin/rbac/roles/" + encodeURIComponent(role.name) + "/permissions", "PUT", { permissions }) });
      }}>
        <div className="permission-grid">{data.permissions.map(permission => <label key={permission}>
          <input type="checkbox" name="permission" defaultChecked={role.permissions.includes(permission)} value={permission} /> {permission}
        </label>)}</div>
        <button className="button small">Review changes</button>
      </form>
    </details>)}</div>
  </>;
}
