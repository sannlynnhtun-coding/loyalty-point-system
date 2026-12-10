"use client";
import { type Actor } from "@/shared/types/actor";
import { DataTable } from "@/shared/components/elements";
import { type SectionActions, take, text, NewButton } from "@/shared/components/section-actions";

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
