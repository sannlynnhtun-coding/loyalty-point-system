import { Activity, ArrowDownUp, Boxes, Code2, Gift, LayoutDashboard, Settings2, ShieldCheck, Store, UsersRound } from "lucide-react";
export const sections = {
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

export type View = keyof typeof sections;

export const navigation: { label: string; views: View[] }[] = [
  { label: "Operations", views: ["overview", "customers", "claims", "rewards", "rules"] },
  { label: "Insights", views: ["ledger", "reports", "reconciliation"] },
  { label: "Administration", views: ["systems", "merchants", "access", "integrations"] },
];

export const keys = navigation.flatMap(group => group.views);

export const merchantFilters = [["Pending", "Pending"], ["Approved", "Approved"], ["Rejected", "Rejected"], ["all", "All"]] as const;

export const claimFilters = [["pending", "Pending claims"], ["history", "Claim history"]] as const;

export const validView = (value: string): value is View => Object.hasOwn(sections, value);
