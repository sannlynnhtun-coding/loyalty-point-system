"use client";

import { Plus, Search } from "lucide-react";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
import type { Account } from "@/features/customers/types";
import type { Dialog, Field } from "./elements";
export type SectionActions = {
  has: (permission: string) => boolean;
  edit: (dialog: Dialog) => void;
  mutate: (path: string, method: string, body?: unknown) => Promise<void>;
  selectAccount: (value: Account | null) => void;
  notify: (value: string) => void;
};

export const take = (form: FormData, field: string) => String(form.get(field) ?? "").trim();

export const amount = (form: FormData, field: string) => Number(take(form, field));

export const text = (key: string, label: string, value = "", required = true): Field => ({ key, label, value, required });

export const numeric = (key: string, label: string, value?: number, min = 1): Field => ({ key, label, value, type: "number", required: true, min, max: 2147483647 });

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

export function NewButton({ children, onClick }: { children: string; onClick: () => void }) {
  return <Button type="button" className="button primary" onClick={onClick}><Plus size={16} aria-hidden="true" /> {children}</Button>;
}
