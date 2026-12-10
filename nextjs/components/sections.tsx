"use client";

export { ClaimRows } from "@/features/reward-claims/claims-screen";

export { rewardEditor, RewardRows } from "@/features/rewards/rewards-screen";

export { ruleEditor, RuleRows } from "@/features/point-rules/point-rules-screen";

export { CustomerRows, customerEditor, AccountHistory } from "@/features/customers/customers-screen";

import { type SectionActions, take, text, SearchBox, NewButton } from "@/shared/components/section-actions";
export { type SectionActions, SearchBox, NewButton } from "@/shared/components/section-actions";

import { Clipboard, Eye, EyeOff, ExternalLink } from "lucide-react";
import { useState } from "react";

import { type Actor, type SystemView } from "@/shared/api/client";
import { DataTable } from "@/shared/components/elements";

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
