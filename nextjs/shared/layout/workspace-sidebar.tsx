"use client";
import { sections, type View, navigation } from "@/shared/layout/navigation";

import { LogOut, Store, X } from "lucide-react";

import { type Actor } from "@/shared/types/actor";
import { type SystemView } from "@/features/systems/types";

import { Brand } from "@/shared/components/elements";

import { SystemSwitcher } from "@/features/systems/system-switcher";

import type { RefObject } from "react";
export function WorkspaceSidebar({ inDrawer, actor, label, systemsLoading, systems, system, drawer, setMobile, reset, setSystem, allowed, view, navigate, signOut }: { inDrawer: boolean; actor: Actor; label: string | undefined; systemsLoading: boolean; systems: SystemView[]; system: string; drawer: RefObject<HTMLDialogElement | null>; setMobile: (value: boolean) => void; reset: () => void; setSystem: (value: string) => void; allowed: (view: View) => boolean; view: View; navigate: (next: View, filter?: string) => void; signOut: () => Promise<void>; }) {
const nav = (viewKey: View) => {
    const item = sections[viewKey];
    return allowed(viewKey) ? <button key={viewKey} className={"nav-item " + (view === viewKey ? "selected" : "")}
      aria-current={view === viewKey ? "page" : undefined} onClick={() => navigate(viewKey)}><item.icon size={18} />{actor.systemId && viewKey === "systems" ? "Shop settings" : item.label}</button> : null;
  };
return <>
      <div className="sidebar-top"><Brand />
        {inDrawer && <button type="button" className="sidebar-icon" aria-label="Close menu" onClick={() => setMobile(false)}><X size={20} /></button>}
      </div>
      <div className="system-control">
        {actor.systemId ? <div className="system-label">Your shop
          <strong className="system-value"><Store size={16} aria-hidden="true" />
            {label ?? (systemsLoading ? "Loading shop…" : "Shop unavailable")}
          </strong>
        </div> : <SystemSwitcher systems={systems} system={system} loading={systemsLoading}
          portalContainer={inDrawer ? drawer : undefined}
          onChange={value => { reset(); setSystem(value); }} />}
      </div>
      <nav aria-label="Loyalty workspace">
        {navigation.map(group => group.views.some(allowed) && <div className="nav-group" key={group.label}>
          <p>{group.label}</p>{group.views.map(nav)}
        </div>)}
      </nav>
      <div className="profile"><span className="avatar" aria-hidden="true">{actor.username.slice(0, 2).toUpperCase()}</span>
        <span><strong>{actor.username}</strong><small>{actor.role}</small></span>
        <button type="button" className="sidebar-icon" aria-label="Sign out" title="Sign out" onClick={() => void signOut()}><LogOut size={17} /></button>
      </div>
    </>;

}
