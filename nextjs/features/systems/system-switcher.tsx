"use client";

import { Combobox } from "@base-ui/react/combobox";
import { Check, ChevronDown, Search, Store } from "lucide-react";
import { useMemo, useRef, useState, type RefObject } from "react";
import type { SystemView } from "@/features/systems/types";

const pageSize = 8;

export function SystemSwitcher({ systems, system, loading, portalContainer, onChange }: {
  systems: SystemView[];
  system: string;
  loading: boolean;
  portalContainer?: RefObject<HTMLDialogElement | null>;
  onChange: (systemId: string) => void;
}) {
  const [input, setInput] = useState("");
  const [limit, setLimit] = useState(pageSize);
  const list = useRef<HTMLDivElement>(null);
  const query = input.trim().toLowerCase();
  const search = query.length >= 3 ? query : "";
  const names = useMemo(() => {
    const names = new Map<string, number>();
    for (const { displayName } of systems) names.set(displayName, (names.get(displayName) ?? 0) + 1);
    return names;
  }, [systems]);
  const matches = search ? systems.filter(item =>
    item.displayName.toLowerCase().includes(search) || item.systemId.toLowerCase().includes(search)) : systems;
  const visible = matches.slice(0, limit);
  const selected = systems.find(item => item.systemId === system);

  function showMore() {
    if (visible.length < matches.length) setLimit(current => Math.min(current + pageSize, matches.length));
  }

  function updateInput(value: string) {
    const next = value.trim().toLowerCase();
    if ((next.length >= 3 ? next : "") !== search) {
      setLimit(pageSize);
      if (list.current) list.current.scrollTop = 0;
    }
    setInput(value);
  }

  if (!systems.length) {
    return <div className="system-label">
      Loyalty system
      <span className="system-value">{loading ? "Loading systems…" : "No system selected"}</span>
    </div>;
  }

  return <Combobox.Root modal={false} value={selected ?? null} items={systems} filteredItems={visible}
    itemToStringLabel={item => item.displayName}
    itemToStringValue={item => item.systemId}
    isItemEqualToValue={(item, value) => item.systemId === value.systemId}
    inputValue={input} onInputValueChange={updateInput}
    onOpenChange={open => { if (!open) { setInput(""); setLimit(pageSize); } }}
    onValueChange={value => { if (value && value.systemId !== system) onChange(value.systemId); }}
    onItemHighlighted={(value, details) => {
      if (details.reason === "keyboard" && value && value.systemId === visible.at(-1)?.systemId) showMore();
    }}>
    <Combobox.Label className="system-label">Loyalty system</Combobox.Label>
    <Combobox.Trigger className="system-trigger">
      <Store size={17} aria-hidden="true" />
      <span className="system-trigger-name">{selected?.displayName ?? "Choose a system"}</span>
      <Combobox.Icon className="system-chevron"><ChevronDown size={15} aria-hidden="true" /></Combobox.Icon>
    </Combobox.Trigger>
    <Combobox.Portal container={portalContainer}>
      <Combobox.Positioner className="system-menu-positioner" align="start" sideOffset={6} positionMethod="fixed">
        <Combobox.Popup className="system-menu">
          <div className="system-search">
            <Search size={15} aria-hidden="true" />
            <Combobox.Input aria-label="Search loyalty systems" placeholder="Search name or ID" />
          </div>
          {query && !search && <Combobox.Status className="system-menu-message">Type at least 3 characters to search.</Combobox.Status>}
          <Combobox.Empty className="system-menu-message">No matching systems.</Combobox.Empty>
          <Combobox.List className="system-menu-list" ref={list} onScroll={event => {
            const { scrollTop, scrollHeight, clientHeight } = event.currentTarget;
            if (scrollHeight - scrollTop - clientHeight < 28) showMore();
          }}>
            {(item: SystemView) => {
              const { systemId, displayName } = item;
              const duplicate = (names.get(displayName) ?? 0) > 1;
              return <Combobox.Item key={systemId} value={item} className="system-option"
                aria-label={duplicate ? displayName + " · " + systemId : undefined}>
                <span className="system-option-description">
                  <span className="system-option-name">{displayName}</span>
                  {duplicate && <small className="system-option-id">{systemId}</small>}
                </span>
                <Combobox.ItemIndicator className="system-selected"><Check size={16} aria-hidden="true" /></Combobox.ItemIndicator>
              </Combobox.Item>;
            }}
          </Combobox.List>
        </Combobox.Popup>
      </Combobox.Positioner>
    </Combobox.Portal>
  </Combobox.Root>;
}
