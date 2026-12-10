"use client";

import { WorkspaceSidebar } from "@/shared/layout/workspace-sidebar";

import { WorkspaceContent } from "@/shared/layout/workspace-content";

import { sections, type View, keys, merchantFilters, claimFilters, validView } from "@/shared/layout/navigation";

import type { Reconcile } from "@/features/balance-check/types";

import { SessionBoundary } from "@/features/authentication/session-boundary";

import { ArrowLeft, ArrowRight, ChevronRight, CircleHelp, Menu, RefreshCw } from "lucide-react";

import { type FormEvent, useEffect, useRef, useState } from "react";
import { type Account } from "@/features/customers/types";
import { type Actor } from "@/shared/types/actor";
import { type Page } from "@/shared/api/types";
import { type SystemView } from "@/features/systems/types";
import { RequestError, api, formatNumber, message } from "@/shared/api/client";
import { Button } from "@/shared/ui/button";

import { ChoiceButtons, type Dialog, Notice, OperationForm, Pages } from "@/shared/components/elements";

import { customerEditor } from "@/features/customers/customers-screen";
import { NewButton, type SectionActions, SearchBox } from "@/shared/components/section-actions";
import { rewardEditor } from "@/features/rewards/rewards-screen";
import { ruleEditor } from "@/features/point-rules/point-rules-screen";
import { systemEditor } from "@/features/systems/systems-screen";

function Console({ actor, endSession }: { actor: Actor; endSession: (reason?: string) => void }) {
  const has = (permission: string) => actor.permissions.includes(permission);
  const allowed = (view: View) => !sections[view].permissions.length || sections[view].permissions.some(has);
  const defaultView = keys.find(allowed) ?? "integrations";
  const [view, setView] = useState<View>(defaultView);
  const currentView = useRef<View>(defaultView);
  const [mobile, setMobile] = useState(false);
  const drawer = useRef<HTMLDialogElement>(null);
  const [systems, setSystems] = useState<SystemView[]>([]);
  const [system, setSystem] = useState(actor.systemId ?? "");
  const [systemError, setSystemError] = useState("");
  const [data, setData] = useState<unknown>(null);
  const [loading, setLoading] = useState(true);
  const [systemsLoading, setSystemsLoading] = useState(has("systems.GetSystems") || has("systems.GetSystemsPaged"));
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [dialog, setDialog] = useState<Dialog | null>(null);
  const [dialogError, setDialogError] = useState("");
  const [saving, setSaving] = useState(false);
  const modal = useRef<HTMLDialogElement>(null);
  const [account, setAccount] = useState<Account | null>(null);
  const [claimHistory, setClaimHistory] = useState(!has("admin.GetPendingRedemptions"));
  const [search, setSearch] = useState("");
  const [filter, setFilter] = useState("");
  const [page, setPage] = useState(1);
  const [date, setDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [revision, reload] = useState(0);
  const [scan, setScan] = useState<Reconcile | null>(null);
  const [scanPending, setScanPending] = useState(false);
  const canListSystems = has("systems.GetSystems") || has("systems.GetSystemsPaged");
  const section = sections[view];
  const sectionLabel = actor.systemId && view === "systems" ? "Shop settings" : section.label;
  const sectionDescription = actor.systemId && view === "systems" ? "Manage your shop name and integration credentials." :
    actor.systemId && view === "overview" ? "Track points, customers, and rewards for your shop." : section.description;
  const applicationFilter = view === "merchants" ? filter || "Pending" : "";

  function reset() {
    setError(""); setData(null); setNotice(""); setSearch(""); setFilter(""); setPage(1); setAccount(null); setScan(null);
  }

  function navigate(next: View, nextFilter?: string) {
    if (!allowed(next)) return;
    if (currentView.current !== next) {
      currentView.current = next;
      reset();
      setView(next);
    }
    if (nextFilter) {
      setFilter(nextFilter);
      setPage(1);
    }
    if (next === "claims" && has("admin.GetPendingRedemptions")) {
      setClaimHistory(false);
      setPage(1);
    }
    if (window.location.hash !== "#" + next) window.location.hash = next;
    setMobile(false);
  }

  useEffect(() => {
    const update = () => {
      const target = window.location.hash.slice(1);
      if (validView(target) && currentView.current !== target && (!sections[target].permissions.length ||
          sections[target].permissions.some(permission => actor.permissions.includes(permission)))) {
        currentView.current = target;
        reset();
        setView(target);
      }
    };
    update();
    window.addEventListener("hashchange", update);
    return () => window.removeEventListener("hashchange", update);
  }, [actor.permissions]);

  useEffect(() => {
    if (!canListSystems) return;
    const controller = new AbortController();
    setSystemsLoading(true);
    (actor.permissions.includes("systems.GetSystems")
      ? api<SystemView[]>("systems", { signal: controller.signal })
      : api<Page<SystemView>>("systems/paged?pageSize=100", { signal: controller.signal }).then(result => result.items)
    ).then(rows => {
      setSystems(rows);
      setSystem(current => rows.some(row => row.systemId === current) ? current : rows[0]?.systemId ?? "");
      setSystemError("");
    }).catch(error => {
      if (controller.signal.aborted) return;
      setSystemError(message(error));
      if (error instanceof RequestError && error.status === 401) endSession(message(error));
    }).finally(() => { if (!controller.signal.aborted) setSystemsLoading(false); });
    return () => controller.abort();
  // Refresh system names and credentials after a mutation or a manual refresh.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canListSystems, revision]);

  useEffect(() => {
    if (systemsLoading && !system && !["systems", "merchants", "access", "integrations"].includes(view)) return;
    const controller = new AbortController();
    const query = new URLSearchParams({ page: String(page), pageSize: "12", searchTerm: search });
    if (filter && view === "rewards") {
      if (filter === "true" || filter === "false") query.set("isActive", filter);
      else query.set("stockFilter", filter);
    }
    if (filter && view === "rules") query.set("status", filter);
    if (applicationFilter && applicationFilter !== "all") query.set("status", applicationFilter);
    if (view === "reports") query.set("date", date);
    const paths: Partial<Record<View, string>> = {
      overview: "admin/workspace/overview", customers: account ? "accounts/" + account.id + "/history" : "accounts",
      claims: "admin/redemptions/" + (claimHistory ? "history" : "pending"),
      rewards: "rewards", rules: "admin/rules/paged", ledger: "admin/ledger/search-paged",
      reports: "admin/reports/daily", access: "admin/rbac", merchants: "admin/merchant-applications",
    };
    const path = paths[view];
    setError("");
    if (!path) { setLoading(false); return; }
    setData(null);
    setLoading(true);
    api(path + "?" + query, { system, signal: controller.signal }).then(setData).catch(error => {
      if (controller.signal.aborted) return;
      setError(message(error));
      if (error instanceof RequestError && error.status === 401) endSession(message(error));
    }).finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  // The state below is the request identity.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [view, system, page, search, filter, applicationFilter, date, claimHistory, account, revision, systemsLoading]);

  useEffect(() => {
    if (mobile && drawer.current && !drawer.current.open) drawer.current.showModal();
    if (!mobile && drawer.current?.open) drawer.current.close();
  }, [mobile]);

  useEffect(() => {
    const desktop = window.matchMedia("(min-width: 901px)");
    const closeDrawer = () => { if (desktop.matches) setMobile(false); };
    desktop.addEventListener("change", closeDrawer);
    return () => desktop.removeEventListener("change", closeDrawer);
  }, []);

  useEffect(() => {
    if (dialog && modal.current && !modal.current.open) modal.current.showModal();
    if (!dialog && modal.current?.open) modal.current.close();
  }, [dialog]);

  async function mutate(path: string, method: string, body?: unknown) {
    await api(path, { method, body, system });
    reload(value => value + 1);
    setNotice("Changes saved.");
  }

  const actions: SectionActions = {
    has, mutate, selectAccount: value => { setData(null); setAccount(value); },
    notify: setNotice, edit: value => { setDialogError(""); setDialog(value); },
  };

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!dialog) return;
    setSaving(true);
    setDialogError("");
    try { await dialog.action(new FormData(event.currentTarget)); setDialog(null); }
    catch (error) {
      setDialogError(message(error));
      if (error instanceof RequestError && error.status === 401) endSession(message(error));
    } finally { setSaving(false); }
  }

  async function signOut() {
    try { await api("admin/auth/logout", { method: "POST" }); endSession(); }
    catch (error) {
      if (error instanceof RequestError && error.status === 401) endSession();
      else setError(message(error));
    }
  }

  async function runCheck(repair = false) {
    setScanPending(true);
    setError("");
    try {
      const next = await api<Reconcile>("admin/reconcile/" + (repair ? "repair" : "check"), { method: "POST", system });
      setScan(repair ? { mismatchCount: 0, mismatches: [] } : next);
      if (repair) setNotice(formatNumber(next.mismatchCount) + " balances repaired.");
    } catch (error) {
      if (repair) throw error;
      setError(message(error));
    } finally { setScanPending(false); }
  }

  const filters = view === "rewards" ? [["true", "Active"], ["false", "Inactive"], ["LowStock", "Low stock"], ["OutOfStock", "Out of stock"]] :
    view === "rules" ? [["Draft", "Draft"], ["Published", "Published"], ["Archived", "Archived"]] : [];
  const paged = ["customers", "claims", "rewards", "rules", "ledger", "merchants"].includes(view) && !account ? data as Page<unknown> | null : null;
  const add = system && !account && (view === "customers" && has("accounts.CreateAccount") ? ["Add customer", () => customerEditor(actions)] as const :
    view === "rewards" && has("rewards.CreateReward") ? ["Add reward", () => rewardEditor(actions)] as const :
    view === "rules" && has("admin.CreateRule") ? ["Add rule", () => ruleEditor(actions)] as const : null);
  const label = systems.find(row => row.systemId === system)?.displayName;

  return <div className="workspace">
    <a href="#main-content" className="skip-link">Skip to content</a>
    <aside className="sidebar desktop-sidebar">{<WorkspaceSidebar inDrawer={false} actor={actor} label={label} systemsLoading={systemsLoading} systems={systems} system={system} drawer={drawer} setMobile={setMobile} reset={reset} setSystem={setSystem} allowed={allowed} view={view} navigate={navigate} signOut={signOut} />}</aside>
    <dialog ref={drawer} id="mobile-sidebar" className="sidebar mobile-drawer" aria-label="Workspace menu"
      onCancel={event => { event.preventDefault(); setMobile(false); }}
      onClick={event => { if (event.target === event.currentTarget) setMobile(false); }}>
      {mobile && <WorkspaceSidebar inDrawer={true} actor={actor} label={label} systemsLoading={systemsLoading} systems={systems} system={system} drawer={drawer} setMobile={setMobile} reset={reset} setSystem={setSystem} allowed={allowed} view={view} navigate={navigate} signOut={signOut} />}
    </dialog>
    <div className="content">
      <header className="topbar">
        <div><button type="button" className="button icon-button mobile-menu" aria-label="Open menu" aria-controls="mobile-sidebar" aria-expanded={mobile} onClick={() => setMobile(true)}><Menu size={20} /></button>
          <span className="breadcrumb">{label ?? "Workspace"} <ChevronRight size={14} aria-hidden="true" /> <strong>{sectionLabel}</strong></span></div>
        <Button type="button" variant="outline" className="button topbar-guide" aria-label="Open API guide" onClick={() => navigate("integrations")}>
          <CircleHelp size={18} aria-hidden="true" /><span>API guide</span>
        </Button>
      </header>
      <main id="main-content" tabIndex={-1}>
        <div className="page-heading"><div>
          {account && <button className="link-button" onClick={() => actions.selectAccount(null)}><ArrowLeft size={16} /> Customers</button>}
          <h1>{account ? account.fullName ?? account.externalUserId : view === "overview" ? "Loyalty overview" : sectionLabel}</h1>
          <p>{account ? account.externalUserId + " · " + formatNumber(account.currentBalance) + " pts available" : sectionDescription}</p>
        </div><div className="actions">
          {view === "systems" && has("systems.CreateSystem") && <NewButton onClick={() => systemEditor(actions)}>Add system</NewButton>}
          {add && <NewButton onClick={add[1]}>{add[0]}</NewButton>}
          {view === "overview" && <button className="button" onClick={() => reload(value => value + 1)} disabled={loading}><RefreshCw size={16} /> Refresh</button>}
        </div></div>
        {systemError && <Notice>{systemError}</Notice>}
        {error && <Notice><span>{error}</span> <button className="link-button" onClick={() => reload(value => value + 1)}>Try again</button></Notice>}
        {notice && <Notice success>{notice}</Notice>}
        {view === "overview" && !systemsLoading && canListSystems && !systems.length && !systemError && <p className="panel quiet">
          Add a loyalty system to start tracking points and rewards. {allowed("systems") && <button className="link-button" onClick={() => navigate("systems")}>Open Systems <ArrowRight size={16} /></button>}
        </p>}
        {view === "overview" ? <WorkspaceContent view={view} systemsLoading={systemsLoading} systems={systems} actions={actions} scan={scan} scanPending={scanPending} has={has} runCheck={runCheck} loading={loading} data={data} navigate={navigate} allowed={allowed} account={account} actor={actor} /> : <section className="panel section-panel" aria-label={sectionLabel}>
          {["customers", "claims", "rewards", "rules", "ledger", "merchants"].includes(view) && !account && <div className="table-tools" key={view + system}>
            {view === "claims" && has("admin.GetPendingRedemptions") && has("admin.GetRedemptionHistory") &&
              <ChoiceButtons label="Claim queue" options={claimFilters} value={claimHistory ? "history" : "pending"}
                onChange={value => { setClaimHistory(value === "history"); setPage(1); }} />}
            {view === "merchants" && <ChoiceButtons label="Application status" options={merchantFilters} value={applicationFilter}
              onChange={value => { setFilter(value); setPage(1); }} />}
            <div className="toolbar">
              <SearchBox onSearch={value => { setSearch(value); setPage(1); }} placeholder={view === "customers" ? "Search name, ID, email or mobile" : "Search " + sectionLabel.toLowerCase()} />
              {filters.length > 0 && <select aria-label="Filter status" value={filter} onChange={event => { setFilter(event.target.value); setPage(1); }}>
                <option value="">All statuses</option>{filters.map(([value, label]) => <option key={value} value={value}>{label}</option>)}
              </select>}
            </div>
          </div>}
          {view === "reports" && <div className="toolbar"><label>Report date <input type="date" value={date} onChange={event => { if (event.target.value) setDate(event.target.value); }} /></label></div>}
          {<WorkspaceContent view={view} systemsLoading={systemsLoading} systems={systems} actions={actions} scan={scan} scanPending={scanPending} has={has} runCheck={runCheck} loading={loading} data={data} navigate={navigate} allowed={allowed} account={account} actor={actor} />}
          {paged && <div className="table-footer">
            <span>{formatNumber(paged.totalCount)} {paged.totalCount === 1 ? "record" : "records"}</span>
            <Pages page={page} total={paged.totalPages} onChange={setPage} />
          </div>}
        </section>}
      </main>
    </div>
    <dialog ref={modal} className={dialog?.preview ? "dialog dialog-preview" : "dialog"} aria-labelledby="dialog-heading" onCancel={event => { event.preventDefault(); if (!saving) setDialog(null); }}>
      {dialog && <>{dialogError && <Notice>{dialogError}</Notice>}
        <OperationForm dialog={dialog} submit={save} close={() => setDialog(null)} busy={saving} />
      </>}
    </dialog>
  </div>;
}

export function Workspace() {
  return <SessionBoundary>{(actor, endSession) => <Console actor={actor} endSession={endSession} />}</SessionBoundary>;
}
