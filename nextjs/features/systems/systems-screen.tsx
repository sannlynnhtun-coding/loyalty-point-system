"use client";
import { type SystemView } from "@/features/systems/types";
import { DataTable } from "@/shared/components/elements";
import { type SectionActions, take, text } from "@/shared/components/section-actions";
import { Clipboard, Eye, EyeOff } from "lucide-react";
import { useState } from "react";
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
