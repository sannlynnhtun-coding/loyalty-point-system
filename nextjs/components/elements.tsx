"use client";

import { ArrowLeft, ArrowRight, CircleAlert, CircleCheck, Coins, LoaderCircle } from "lucide-react";
import type { FormEvent, ReactNode } from "react";
import { Alert, AlertDescription } from "@/components/reui/alert";
import { Badge } from "@/components/reui/badge";

export function Brand() {
  return <div className="brand"><span className="brand-icon"><Coins size={22} strokeWidth={2.2} /></span>
    <span>Loyalty<span className="brand-light">Desk</span></span></div>;
}

export function Notice({ children, success = false }: { children: ReactNode; success?: boolean }) {
  return <Alert variant={success ? "success" : "destructive"} className="notice" role={success ? "status" : "alert"}>
    {success ? <CircleCheck /> : <CircleAlert />}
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
  return <div role="status" className="quiet"><LoaderCircle size={17} className="spin" /> Loading…</div>;
}

export function DataTable({ headings, children, empty = "No records found." }: { headings: string[]; children: ReactNode[]; empty?: string }) {
  if (!children.length) return <p className="quiet">{empty}</p>;
  return <div className="table-scroll"><table><thead><tr>{headings.map(label => <th key={label} scope="col">{label}</th>)}</tr></thead>
    <tbody>{children}</tbody></table></div>;
}

export function Pages({ page, total, onChange }: { page: number; total: number; onChange: (value: number) => void }) {
  if (total < 2 && page === 1) return null;
  return <div className="pagination">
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
  action: (form: FormData) => Promise<void>;
};

export function OperationForm({ dialog, submit, close, busy }: {
  dialog: Dialog; submit: (event: FormEvent<HTMLFormElement>) => void; close: () => void; busy: boolean;
}) {
  return <form className="form-stack" onSubmit={submit}>
    <div><h2 id="dialog-heading">{dialog.title}</h2>{dialog.description && <p className="muted">{dialog.description}</p>}</div>
    {dialog.fields?.map(field => <label key={field.key}>{field.label}
      {field.options ? <select name={field.key} required={field.required} defaultValue={field.value}>
        {field.options.map(option => <option key={option}>{option}</option>)}
      </select> : field.type === "textarea" ?
        <textarea name={field.key} maxLength={1000} required={field.required} defaultValue={field.value} rows={3} /> :
        <input name={field.key} type={field.type ?? "text"} defaultValue={field.value} required={field.required}
          min={field.min} max={field.max} step={field.step} maxLength={field.type === "password" ? 256 : 1000} />}
      {field.hint && <small>{field.hint}</small>}
    </label>)}
    <div className="actions"><button type="button" className="button" disabled={busy} onClick={close}>Cancel</button>
      <button className={"button " + (dialog.danger ? "danger" : "primary")} disabled={busy}>{busy ? "Saving…" : dialog.label ?? "Save"}</button></div>
  </form>;
}
