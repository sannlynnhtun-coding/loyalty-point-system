"use client";
import { type RuleView } from "@/features/point-rules/types";
import { formatNumber } from "@/shared/api/client";
import { DataTable, Status } from "@/shared/components/elements";
import { type SectionActions, take, amount, text, numeric } from "@/shared/components/section-actions";

import { RulePreview } from "./rule-preview";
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
