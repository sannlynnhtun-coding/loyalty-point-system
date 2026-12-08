"use client";

import {
  Activity, ArrowDownUp, ArrowLeft, ArrowRight, Boxes, ChevronDown, ChevronRight, CircleHelp, Code2, Gift, LayoutDashboard,
  LogOut, Menu, RefreshCw, Settings2, ShieldCheck, Store, UsersRound, X,
} from "lucide-react";
import Link from "next/link";
import { type FormEvent, useEffect, useRef, useState } from "react";
import {
  type Account, type Actor, type ClaimView, type LedgerView, type Page, type Reward, type RuleView, type SystemView,
  RequestError, api, formatNumber, message,
} from "./client";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { AccountFrame, PasswordField } from "./account-frame";
import { Brand, Busy, ChoiceButtons, DataTable, type Dialog, LoadingRows, Notice, OperationForm, Pages } from "./elements";
import { MerchantApplications, type MerchantApplicationView } from "./merchant-applications";
import { Ledger, Overview, OverviewLoading, type OverviewData } from "./overview";
import {
  Access, type AccessData, ApiGuide, ClaimRows, CustomerRows, NewButton, RewardRows, RuleRows,
  type SectionActions, SearchBox, SystemRows, customerEditor, rewardEditor, ruleEditor, systemEditor,
} from "./sections";

const sections = {
  overview: { label: "Overview", description: "Track points, customers, and rewards for the selected loyalty system.", icon: LayoutDashboard,
    permissions: ["admin.GetDashboardStats", "admin.GetDashboardInsights", "admin.GetPendingRedemptions", "admin.SearchLedgerPaged"] },
  customers: { label: "Customers", description: "Find loyalty accounts and review customer balances.", icon: UsersRound, permissions: ["accounts.GetAccounts"] },
  claims: { label: "Reward claims", description: "Fulfill pending requests and review claim history.", icon: Gift, permissions: ["admin.GetPendingRedemptions", "admin.GetRedemptionHistory"] },
  rewards: { label: "Rewards", description: "Manage your reward catalog and available stock.", icon: Boxes, permissions: ["rewards.GetRewards"] },
  rules: { label: "Point rules", description: "Manage the rules that award points for integration events.", icon: Settings2, permissions: ["admin.GetRulesPaged"] },
  ledger: { label: "Points ledger", description: "Review and search the transaction audit trail.", icon: Activity, permissions: ["admin.SearchLedgerPaged"] },
  reports: { label: "Daily report", description: "Review point movements for a selected date in UTC.", icon: ArrowDownUp, permissions: ["admin.GetDailyReport"] },
  reconciliation: { label: "Balance check", description: "Compare customer balances with their point history.", icon: ShieldCheck, permissions: ["admin.CheckBalances"] },
  systems: { label: "Systems", description: "Manage connected businesses and integration credentials.", icon: Store, permissions: ["systems.GetSystems"] },
  merchants: { label: "Merchant applications", description: "Review requests to open a new merchant shop.", icon: ShieldCheck, permissions: ["systems.CreateSystem"] },
  access: { label: "Team access", description: "Manage team roles and the actions each role can take.", icon: ShieldCheck, permissions: ["rbac.Manage"] },
  integrations: { label: "API guide", description: "Connect third-party systems to the loyalty API.", icon: Code2, permissions: [] },
} as const;
type View = keyof typeof sections;
const navigation: { label: string; views: View[] }[] = [
  { label: "Operations", views: ["overview", "customers", "claims", "rewards", "rules"] },
  { label: "Insights", views: ["ledger", "reports", "reconciliation"] },
  { label: "Administration", views: ["systems", "merchants", "access", "integrations"] },
];
const keys = navigation.flatMap(group => group.views);
const merchantFilters = [["Pending", "Pending"], ["Approved", "Approved"], ["Rejected", "Rejected"], ["all", "All"]] as const;
const claimFilters = [["pending", "Pending claims"], ["history", "Claim history"]] as const;
type Daily = { issuedPoints: number; redeemedPoints: number; pendingClaims: number; lowStockRewards: number };
type Reconcile = { mismatchCount: number; mismatches: { accountId: string; externalUserId: string; currentBalance: number; expectedBalance: number }[] };
const validView = (value: string): value is View => Object.hasOwn(sections, value);

function SignIn({ onLogin, initial }: { onLogin: (actor: Actor) => void; initial: string }) {
  const [pending, setPending] = useState(false);
  const [error, setError] = useState(initial);
  async function signIn(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const values = new FormData(event.currentTarget);
    setPending(true);
    setError("");
    try {
      onLogin(await api<Actor>("admin/auth/login", { method: "POST", body: {
        username: values.get("username"), password: values.get("password"),
      } }));
    } catch (error) { setError(message(error)); }
    finally { setPending(false); }
  }
  return <AccountFrame>
    <div className="account-heading"><h1>Sign in</h1></div>
    {error && <Notice>{error}</Notice>}
    <form className="form-stack account-form" onSubmit={signIn}>
      <div className="form-field">
        <label htmlFor="sign-in-user">Email or username</label>
        <Input id="sign-in-user" name="username" autoComplete="username" required maxLength={120} />
      </div>
      <PasswordField />
      <Button type="submit" className="button primary account-submit" disabled={pending}>
        {pending ? "Signing in…" : "Sign in"} <ArrowRight size={17} />
      </Button>
    </form>
    <div className="account-footer"><span>New merchant?</span> <Link href="/register" className="link-button">Register your shop <ArrowRight size={15} /></Link></div>
  </AccountFrame>;
}

export function Workspace() {
  const [actor, setActor] = useState<Actor | null | undefined>(undefined);
  const [sessionError, setSessionError] = useState("");
  useEffect(() => {
    const controller = new AbortController();
    api<Actor>("admin/auth/me", { signal: controller.signal }).then(setActor).catch(error => {
      if (controller.signal.aborted) return;
      if (!(error instanceof RequestError && error.status === 401)) setSessionError(message(error));
      setActor(null);
    });
    return () => controller.abort();
  }, []);

  if (actor === undefined) return <AccountFrame><Busy /></AccountFrame>;
  if (!actor) return <SignIn initial={sessionError} onLogin={setActor} />;
  return <Console actor={actor} endSession={(reason = "") => { setSessionError(reason); setActor(null); }} />;
}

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

  function renderContent() {
    if (view === "integrations") return <ApiGuide />;
    if (view === "systems") return systemsLoading && !systems.length ? <LoadingRows /> : <SystemRows rows={systems} actions={actions} />;
    if (view === "reconciliation") return <>
      <div className="actions start"><button className="button primary" onClick={() => void runCheck()} disabled={scanPending}>
        {scanPending ? "Checking…" : "Check balances"}</button>
        {!!scan?.mismatchCount && has("admin.RepairBalances") && <button className="button" onClick={() => actions.edit({
          title: "Repair balances?", description: "Set mismatched balances to the current ledger totals.",
          label: "Repair balances", action: () => runCheck(true),
        })}>Repair balances</button>}</div>
      {scan && <DataTable headings={["Customer", "Stored balance", "Ledger balance"]} empty="All checked balances match their ledger.">
        {scan.mismatches.map(row => <tr key={row.accountId}><td>{row.externalUserId}</td><td>{row.currentBalance}</td><td>{row.expectedBalance}</td></tr>)}
      </DataTable>}
    </>;
    if (loading) return view === "overview" ? <OverviewLoading /> : <LoadingRows />;
    if (!data) return null;
    if (view === "overview") return <Overview data={data as OverviewData} go={navigate} canOpen={allowed} />;
    if (view === "customers") return account ? <Ledger rows={data as LedgerView[]} /> : <CustomerRows rows={(data as Page<Account>).items} actions={actions} />;
    if (view === "rewards") return <RewardRows rows={(data as Page<Reward>).items} actions={actions} />;
    if (view === "rules") return <RuleRows rows={(data as Page<RuleView>).items} actions={actions} />;
    if (view === "claims") return <ClaimRows rows={(data as Page<ClaimView>).items} actions={actions} />;
    if (view === "ledger") return <Ledger rows={(data as Page<LedgerView>).items} />;
    if (view === "merchants") return <MerchantApplications rows={(data as Page<MerchantApplicationView>).items} actions={actions} />;
    if (view === "access") return <Access data={data as AccessData} actor={actor} actions={actions} />;
    const report = data as Daily;
    return <DataTable headings={["Metric", "Total"]}>{([
      ["Points issued", report.issuedPoints], ["Points redeemed", report.redeemedPoints],
      ["Current pending claims", report.pendingClaims], ["Current low-stock rewards", report.lowStockRewards],
    ] as const).map(([name, value]) => <tr key={name}><td><strong>{name}</strong></td><td>{formatNumber(value)}</td></tr>)}</DataTable>;
  }

  const nav = (viewKey: View) => {
    const item = sections[viewKey];
    return allowed(viewKey) ? <button key={viewKey} className={"nav-item " + (view === viewKey ? "selected" : "")}
      aria-current={view === viewKey ? "page" : undefined} onClick={() => navigate(viewKey)}><item.icon size={18} />{actor.systemId && viewKey === "systems" ? "Shop settings" : item.label}</button> : null;
  };

  function sidebarContent(inDrawer: boolean) {
    return <>
      <div className="sidebar-top"><Brand />
        {inDrawer && <button type="button" className="sidebar-icon" aria-label="Close menu" onClick={() => setMobile(false)}><X size={20} /></button>}
      </div>
      <div className="system-control">
        {actor.systemId ? <div className="system-label">Your shop
          <strong className="system-value"><Store size={16} aria-hidden="true" />
            {label ?? (systemsLoading ? "Loading shop…" : "Shop unavailable")}
          </strong>
        </div> : <label className="system-label">Loyalty system
          {systems.length ? <span className="system-picker"><Store size={16} aria-hidden="true" />
            <select value={system} onChange={event => { reset(); setSystem(event.target.value); }} aria-label="Loyalty system">
              {systems.map(row => <option value={row.systemId} key={row.systemId}>{row.displayName}</option>)}
            </select><ChevronDown size={15} aria-hidden="true" />
          </span> : <span className="system-value">{systemsLoading ? "Loading systems…" : "No system selected"}</span>}
        </label>}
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

  return <div className="workspace">
    <a href="#main-content" className="skip-link">Skip to content</a>
    <aside className="sidebar desktop-sidebar">{sidebarContent(false)}</aside>
    <dialog ref={drawer} id="mobile-sidebar" className="sidebar mobile-drawer" aria-label="Workspace menu"
      onCancel={event => { event.preventDefault(); setMobile(false); }}
      onClick={event => { if (event.target === event.currentTarget) setMobile(false); }}>
      {mobile && sidebarContent(true)}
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
        {view === "overview" ? renderContent() : <section className="panel section-panel" aria-label={sectionLabel}>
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
          {renderContent()}
          {paged && <div className="table-footer">
            <span>{formatNumber(paged.totalCount)} {paged.totalCount === 1 ? "record" : "records"}</span>
            <Pages page={page} total={paged.totalPages} onChange={setPage} />
          </div>}
        </section>}
      </main>
    </div>
    <dialog ref={modal} className="dialog" aria-labelledby="dialog-heading" onCancel={event => { event.preventDefault(); if (!saving) setDialog(null); }}>
      {dialog && <>{dialogError && <Notice>{dialogError}</Notice>}
        <OperationForm dialog={dialog} submit={save} close={() => setDialog(null)} busy={saving} />
      </>}
    </dialog>
  </div>;
}
