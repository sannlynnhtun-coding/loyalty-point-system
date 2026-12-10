"use client";

import { ArrowLeft, ArrowRight, CircleAlert, CircleCheck, Coins, Inbox, LoaderCircle } from "lucide-react";
import { Children, cloneElement, isValidElement, useId, useState, type ComponentProps, type FormEvent, type ReactNode } from "react";
import { Alert, AlertDescription } from "@/components/reui/alert";
import { Badge } from "@/components/reui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { ToggleGroup, ToggleGroupItem } from "@/components/ui/toggle-group";

export function Brand() {
  return <div className="brand">
    <span className="brand-icon"><Coins size={20} strokeWidth={2.1} aria-hidden="true" /></span>
    <span>Loyalty<span className="brand-light">Desk</span></span>
  </div>;
}

export function Notice({ children, success = false }: { children: ReactNode; success?: boolean }) {
  return <Alert variant={success ? "success" : "destructive"} className="notice" role={success ? "status" : "alert"}>
    {success ? <CircleCheck aria-hidden="true" /> : <CircleAlert aria-hidden="true" />}
    <AlertDescription>{children}</AlertDescription>
  </Alert>;
}

export function Status({ value }: { value: string }) {
  const variant = ["Published", "Active", "Fulfilled", "Approved"].includes(value) ? "success" :
    ["Pending", "Low stock", "Draft"].includes(value) ? "warning" :
    ["Cancelled", "Out of stock", "Rejected"].includes(value) ? "destructive" : "secondary";
  return <Badge variant={variant === "secondary" ? variant : `${variant}-light`} radius="full" className="status-badge">{value}</Badge>;
}

export function Busy() {
  return <div role="status" className="quiet"><LoaderCircle size={17} className="spin" aria-hidden="true" /> Loading…</div>;
}

export function LoadingRows() {
  return <div className="loading-rows" role="status" aria-label="Loading records">
    {[1, 2, 3, 4].map(row => <Skeleton className="table-skeleton" key={row} />)}
  </div>;
}

export function EmptyState({ children }: { children: ReactNode }) {
  return <div className="empty-state"><span className="empty-icon"><Inbox size={21} aria-hidden="true" /></span><p>{children}</p></div>;
}

export function ChoiceButtons({ label, options, value, onChange }: {
  label: string; options: readonly (readonly [string, string])[]; value: string; onChange: (value: string) => void;
}) {
  return <ToggleGroup className="choice-buttons" aria-label={label} value={[value]}
    onValueChange={next => { if (next.length) onChange(next[0]); }} spacing={1}>
    {options.map(([key, text]) => <ToggleGroupItem key={key} value={key} className="choice-option">{text}</ToggleGroupItem>)}
  </ToggleGroup>;
}

export function DataTable({ headings, children, empty = "No records found.", className = "" }: {
  headings: string[]; children: ReactNode[]; empty?: string; className?: string;
}) {
  if (!children.length) return <EmptyState>{empty}</EmptyState>;
  const rows = Children.map(children, row => {
    if (!isValidElement<ComponentProps<"tr">>(row) || row.type !== "tr") return row;
    const cells = Children.map(row.props.children, (cell, index) => {
      if (!isValidElement<ComponentProps<"td">>(cell) || cell.type !== "td") return cell;
      return cloneElement(cell, { role: "cell" }, <>
        <span className="mobile-cell-label" aria-hidden="true">{headings[index]}</span>
        <div className="cell-content">{cell.props.children}</div>
      </>);
    });
    return cloneElement(row, { role: "row" }, cells);
  });
  return <div className="table-scroll"><table className={"data-table " + className} role="table">
    <thead role="rowgroup"><tr role="row">{headings.map(label => <th key={label} scope="col" role="columnheader">{label}</th>)}</tr></thead>
    <tbody role="rowgroup">{rows}</tbody>
  </table></div>;
}

export function Pages({ page, total, onChange }: { page: number; total: number; onChange: (value: number) => void }) {
  if (total < 2 && page === 1) return null;
  return <div className="pagination" aria-label="Pagination">
    <button type="button" className="button icon-button" aria-label="Previous page" disabled={page <= 1} onClick={() => onChange(page - 1)}><ArrowLeft size={16} /></button>
    <span>Page {page} of {Math.max(1, total)}</span>
    <button type="button" className="button icon-button" aria-label="Next page" disabled={page >= total} onClick={() => onChange(page + 1)}><ArrowRight size={16} /></button>
  </div>;
}

export type Field = {
  key: string; label: string; type?: string; value?: string | number; required?: boolean; options?: string[];
  hint?: string; min?: number; max?: number; step?: string;
};

export type Dialog = {
  title: string; description?: string; label?: string; fields?: Field[]; danger?: boolean;
  preview?: (values: Record<string, string>) => ReactNode;
  action: (form: FormData) => Promise<void>;
};

export function OperationForm({ dialog, submit, close, busy }: {
  dialog: Dialog; submit: (event: FormEvent<HTMLFormElement>) => void; close: () => void; busy: boolean;
}) {
  const fieldPrefix = useId();
  const [values, setValues] = useState<Record<string, string>>(() => Object.fromEntries(
    (dialog.fields ?? []).map(field => [field.key, String(field.value ?? field.options?.[0] ?? "")]),
  ));
  return <form className="form-stack" onSubmit={submit} onChange={event => {
    if (!dialog.preview) return;
    const field = event.target;
    if (field instanceof HTMLInputElement || field instanceof HTMLSelectElement || field instanceof HTMLTextAreaElement)
      setValues(current => ({ ...current, [field.name]: field.value }));
  }}>
    <div className="dialog-heading"><h2 id="dialog-heading">{dialog.title}</h2>{dialog.description && <p className="muted">{dialog.description}</p>}</div>
    <div className={dialog.preview ? "operation-layout operation-layout-preview" : "operation-layout"}>
    <div className="form-stack operation-fields">
    {dialog.fields?.map(field => {
      const id = `${fieldPrefix}-${field.key}`;
      const common = { id, name: field.key, defaultValue: field.value, required: field.required,
        "aria-describedby": field.hint ? id + "-hint" : undefined };
      return <div className="form-field" key={field.key}>
        <label htmlFor={id}>{field.label}</label>
        {field.options ? <select {...common}>{field.options.map(option => <option key={option}>{option}</option>)}</select> :
          field.type === "textarea" ? <textarea {...common} maxLength={1000} rows={3} /> :
          <Input {...common} type={field.type ?? "text"} min={field.min} max={field.max} step={field.step}
            maxLength={field.type === "password" ? 256 : 1000} />}
        {field.hint && <small id={id + "-hint"}>{field.hint}</small>}
      </div>;
    })}
    </div>
    {dialog.preview?.(values)}
    </div>
    <div className="actions dialog-actions">
      <Button type="button" variant="outline" className="button" disabled={busy} onClick={close}>Cancel</Button>
      <Button type="submit" variant={dialog.danger ? "destructive" : "default"}
        className={"button " + (dialog.danger ? "danger" : "primary")} disabled={busy}>{busy ? "Saving…" : dialog.label ?? "Save"}</Button>
    </div>
  </form>;
}
