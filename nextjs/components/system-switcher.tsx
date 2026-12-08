"use client";

import { Select } from "@base-ui/react/select";
import { Check, ChevronDown, Store } from "lucide-react";
import type { RefObject } from "react";
import type { SystemView } from "./client";

export function SystemSwitcher({ systems, system, loading, portalContainer, onChange }: {
  systems: SystemView[];
  system: string;
  loading: boolean;
  portalContainer?: RefObject<HTMLDialogElement | null>;
  onChange: (systemId: string) => void;
}) {
  if (!systems.length) {
    return <div className="system-label">
      Loyalty system
      <span className="system-value">{loading ? "Loading systems…" : "No system selected"}</span>
    </div>;
  }

  const names = new Map<string, number>();
  for (const { displayName } of systems) names.set(displayName, (names.get(displayName) ?? 0) + 1);

  return <Select.Root modal={false} value={system || null}
    items={systems.map(({ systemId, displayName }) => ({ value: systemId, label: displayName }))}
    onValueChange={value => { if (value && value !== system) onChange(value); }}>
    <Select.Label className="system-label">Loyalty system</Select.Label>
    <Select.Trigger className="system-trigger">
      <Store size={17} aria-hidden="true" />
      <Select.Value className="system-trigger-name" placeholder="Choose a system" />
      <Select.Icon className="system-chevron"><ChevronDown size={15} aria-hidden="true" /></Select.Icon>
    </Select.Trigger>
    <Select.Portal container={portalContainer}>
      <Select.Positioner className="system-menu-positioner" align="start" sideOffset={6}
        positionMethod="fixed" alignItemWithTrigger={false}>
        <Select.Popup className="system-menu">
          <Select.List className="system-menu-list">
            {systems.map(({ systemId, displayName }) => {
              const duplicate = (names.get(displayName) ?? 0) > 1;
              return <Select.Item key={systemId} value={systemId} label={displayName} className="system-option"
                aria-label={duplicate ? displayName + " · " + systemId : undefined}>
                <span className="system-option-description">
                  <Select.ItemText className="system-option-name">{displayName}</Select.ItemText>
                  {duplicate && <small className="system-option-id">{systemId}</small>}
                </span>
                <Select.ItemIndicator className="system-selected"><Check size={16} aria-hidden="true" /></Select.ItemIndicator>
              </Select.Item>;
            })}
          </Select.List>
        </Select.Popup>
      </Select.Positioner>
    </Select.Portal>
  </Select.Root>;
}
