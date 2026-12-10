import { randomUUID } from "node:crypto";
import { z } from "zod";
import { authorize, catalog, defaultRoles, type verifyToken } from "./auth";
import { byRecent, claimView, history, matches, page, reconciliation, report, ruleView, systemView } from "./admin-views";
import { ApiError, requireCondition } from "./errors";
import { adjustPoints, adjustmentInput, claimStatusInput, createAccount, createAccountInput, findAccount, updateAccountInput, updateClaim } from "./loyalty";
import { merchantApplicationView, reviewMerchantApplication, usernameTaken } from "@/features/merchant-applications/server/operations";
import { merchantStatus, name, note, points, rewardSchema, ruleSchema, systemId as systemIdSchema, type State } from "@/domain/model";

const rewardInput = rewardSchema.pick({ name: true, pointCost: true, stockQuantity: true, isActive: true, description: true })
  .extend({ stockQuantity: points.nullish(), isActive: z.boolean().optional(), description: note.nullish() });
const ruleInput = ruleSchema.pick({ eventKey: true, calculationType: true, value: true });
const systemInput = z.object({ systemId: systemIdSchema, displayName: name });
export type Output = { body?: unknown; status?: number; changed?: boolean };

export function adminOperation(state: State, token: ReturnType<typeof verifyToken>, method: string, path: string[], query: URLSearchParams, requestedSystem: string | undefined, raw: unknown): Output {
  const actor = authorize(state, token);
  requireCondition(!actor.systemId || !requestedSystem || requestedSystem === actor.systemId, 403, "This shop is outside your account.");
  const id = actor.systemId ?? requestedSystem;
  const access = (permission: string) => {
    requireCondition(actor.permissions.includes(permission), 403, "Your role does not grant access to this action.");
    return actor;
  };
  const only = <T extends { systemId: string }>(rows: T[]) => rows.filter(row => !id || row.systemId === id);
  const visibleSystems = actor.systemId ? only(state.systems) : state.systems;
  const tenant = () => {
    requireCondition(id, 400, "x-system-id header is required.");
    requireCondition(state.systems.some(row => row.systemId === id), 404, "System not found.");
    return id;
  };
  const found = <T>(row: T | undefined, message: string): T => {
    requireCondition(row, 404, message);
    return row;
  };
  const response = (body: unknown, status = 200): Output => ({ body, status });
  const saved = (body?: unknown, status = 200): Output => ({ body, status, changed: true });
  const search = query.get("searchTerm") ?? "";
  const body = raw as Record<string, unknown>;
  const account = () => found(only(state.accounts).find(row => row.id === path[1]?.toLowerCase()), "Customer not found.");
  const reward = (key = path[1]) => found(only(state.rewards).find(row => row.id === key?.toLowerCase()), "Reward not found.");
  const currentRule = () => found(only(state.rules).find(row => String(row.id) === path[2]), "Rule not found.");
  const prefix = path.slice(0, 2).join("/");
  if (path[0] === "systems") {
    if (method === "GET" && (path.length === 1 || (path.length === 2 && path[1] === "paged"))) {
      const viewer = access(path[1] ? "systems.GetSystemsPaged" : "systems.GetSystems");
      const rows = visibleSystems.filter(row => matches(search, row.displayName, row.systemId)).map(row => systemView(row, viewer));
      return response(path[1] ? page(rows, query, 12) : rows);
    }
    if (method === "POST" && path.length === 1) {
      const viewer = access("systems.CreateSystem");
      const input = systemInput.parse(body);
      requireCondition(!state.systems.some(row => row.systemId === input.systemId), 409, "System already exists.");
      const system = { ...input, apiKey: randomUUID(), createdAt: new Date().toISOString(), lastApiKeyRotatedAt: null };
      state.systems.push(system);
      return saved(systemView(system, viewer));
    }
    if (method === "PUT" && path.length === 2) {
      const viewer = access("systems.UpdateSystem");
      const system = found(visibleSystems.find(row => row.systemId === path[1]), "System not found.");
      system.displayName = name.parse(body.displayName);
      return saved(systemView(system, viewer));
    }
    if (method === "DELETE" && path.length === 2) {
      access("systems.DeleteSystem");
      const system = found(visibleSystems.find(row => row.systemId === path[1]), "System not found.");
      requireCondition(!state.members.some(row => row.systemId === system.systemId), 409, "This system has a merchant account.");
      requireCondition(![state.accounts, state.rewards, state.rules, state.ledger, state.claims, state.stock]
        .some(rows => rows.some(row => row.systemId === system.systemId)), 409, "This system contains loyalty records.");
      state.systems = state.systems.filter(row => row !== system);
      return saved(undefined, 204);
    }
  }
  if (path[0] === "accounts") {
    if (method === "GET" && path.length === 1) {
      access("accounts.GetAccounts");
      const rows = only(state.accounts).filter(row => matches(search, row.externalUserId, row.fullName, row.email, row.mobile) &&
        (!query.get("tier") || row.tier === query.get("tier")));
      return response(page(rows, query));
    }
    if (method === "GET" && path.length === 3 && path[2] === "history") {
      access("accounts.GetAccountHistory");
      return response(history(state, account().id));
    }
    if (method === "GET" && path.length === 2) {
      access("accounts.GetAccountById");
      return response(account());
    }
    if (method === "POST" && path.length === 1) {
      access("accounts.CreateAccount");
      return saved(createAccount(state, tenant(), createAccountInput.parse(body)), 201);
    }
    if (method === "PUT" && path.length === 2) {
      access("accounts.UpdateAccount");
      const row = account();
      const { fullName, email, mobile, tier } = updateAccountInput.parse(body);
      if (fullName !== undefined) row.fullName = fullName;
      if (email !== undefined) row.email = email;
      if (mobile !== undefined) row.mobile = mobile;
      if (tier !== undefined) row.tier = tier;
      row.updatedAt = new Date().toISOString();
      return saved(row);
    }
    if (method === "DELETE" && path.length === 2) {
      access("accounts.DeleteAccount");
      const row = account();
      requireCondition(!state.ledger.some(entry => entry.accountId === row.id) &&
        !state.claims.some(claim => claim.accountId === row.id), 409, "This customer has point history or reward claims.");
      state.accounts = state.accounts.filter(account => account !== row);
      return saved(undefined, 204);
    }
  }
  if (path[0] === "rewards") {
    if (method === "GET" && path.length === 1) {
      access("rewards.GetRewards");
      const rows = only(state.rewards).filter(row => matches(search, row.name, row.description)
        && (!query.has("isActive") || String(row.isActive) === query.get("isActive"))
        && (query.get("stockFilter") !== "LowStock" || row.stockQuantity <= 5)
        && (query.get("stockFilter") !== "OutOfStock" || row.stockQuantity === 0));
      return response(page(rows, query));
    }
    if (method === "GET" && path.length === 2) {
      access("rewards.GetRewardById");
      return response(reward());
    }
    if (method === "POST" && path.length === 1) {
      access("rewards.CreateReward");
      const input = rewardInput.parse(body);
      const row = { ...input, id: randomUUID(), systemId: tenant(), description: input.description ?? "",
        stockQuantity: input.stockQuantity ?? 0, isActive: input.isActive ?? true };
      state.rewards.push(row);
      return saved(row, 201);
    }
    if (method === "PUT" && path.length === 2) {
      access("rewards.UpdateReward");
      const row = reward();
      const input = rewardInput.parse(body);
      Object.assign(row, { ...input, description: input.description ?? "",
        stockQuantity: input.stockQuantity ?? row.stockQuantity, isActive: input.isActive ?? row.isActive });
      return saved(row);
    }
    if (method === "DELETE" && path.length === 2) {
      access("rewards.DeleteReward");
      reward().isActive = false;
      return saved(undefined, 204);
    }
  }
  if (method === "GET" && path.join("/") === "admin/workspace/overview") {
    const has = (permission: string) => actor.permissions.includes(permission);
    return response({
      ...(has("admin.GetDashboardStats") && { stats: report(state, id, query, "stats") }),
      ...(has("admin.GetDashboardInsights") && { insights: report(state, id, query, "insights") }),
      ...(has("admin.GetPendingRedemptions") && { claims: only(state.claims).filter(row => row.status === "Pending")
        .sort(byRecent).slice(0, 5).map(row => claimView(state, row)) }),
      ...(has("admin.SearchLedgerPaged") && { ledger: only(state.ledger).sort(byRecent).slice(0, 5)
        .map(({ metadata, ...row }) => ({ ...row, externalUserId: state.accounts.find(account => account.id === row.accountId)?.externalUserId ?? "" })) }),
    });
  }
  if (method === "GET" && path.length === 2 && prefix === "admin/stats") {
    access("admin.GetDashboardStats");
    return response(report(state, id, query, "stats"));
  }
  if (method === "GET" && ["admin/dashboard/insights", "admin/reports/daily"].includes(path.join("/"))) {
    access(path[1] === "dashboard" ? "admin.GetDashboardInsights" : "admin.GetDailyReport");
    return response(report(state, id, query, path[2]));
  }
  if (method === "GET" && path.join("/") === "admin/customers/quick-lookup") {
    access("admin.QuickLookup");
    const keys = ["externalUserId", "mobile", "email"] as const;
    requireCondition(keys.some(key => query.get(key)), 400, "Enter a customer ID, mobile number, or email.");
    const row = found(only(state.accounts).find(row => keys.every(key => !query.get(key) || row[key] === query.get(key))), "Customer not found.");
    return response({ ...row, accountId: row.id, recentPointHistory: history(state, row.id).slice(0, 10),
      availableRewards: state.rewards.filter(reward => reward.systemId === row.systemId && reward.isActive &&
        reward.stockQuantity > 0 && reward.pointCost <= row.currentBalance).map(row => ({ ...row, rewardId: row.id })),
      recentClaims: state.claims.filter(claim => claim.accountId === row.id).sort(byRecent).slice(0, 10).map(claim => claimView(state, claim)) });
  }
  if (method === "POST" && path.join("/") === "admin/points/adjust") {
    access("admin.AdjustPoints");
    const system = tenant();
    const row = found(typeof body.accountId === "string" ? only(state.accounts).find(row => row.id === body.accountId) :
      findAccount(state, system, name.parse(body.externalUserId)), "Customer not found.");
    const input = adjustmentInput.parse({ ...body, accountId: row.id, direction: body.direction ?? body.adjustmentType });
    const previousBalance = row.currentBalance;
    adjustPoints(state, row, input);
    return saved({ accountId: row.id, externalUserId: row.externalUserId, previousBalance, newBalance: row.currentBalance });
  }
  if (method === "POST" && prefix === "admin/rewards" && path.length === 4 && path[3] === "stock-adjustments") {
    const viewer = access("admin.AdjustRewardStock");
    const row = reward(path[2]);
    const input = z.object({ quantity: points.positive(), reason: note.min(1) }).parse(body);
    const previousStock = row.stockQuantity;
    row.stockQuantity = points.parse(previousStock + input.quantity);
    state.stock.push({ id: randomUUID(), systemId: row.systemId, rewardId: row.id, quantityDelta: input.quantity,
      reason: input.reason, createdAt: new Date().toISOString(), handledBy: viewer.username });
    return saved({ rewardId: row.id, previousStock, newStock: row.stockQuantity });
  }
  if (method === "POST" && prefix === "admin/systems" && path.length === 4 && path[3] === "rotate-api-key") {
    access("admin.RotateApiKey");
    const row = found(visibleSystems.find(row => row.systemId === path[2]), "System not found.");
    row.apiKey = randomUUID();
    row.lastApiKeyRotatedAt = new Date().toISOString();
    return saved({ systemId: row.systemId, apiKey: row.apiKey, lastRotated: row.lastApiKeyRotatedAt });
  }
  if (prefix === "admin/rules") {
    if (method === "GET" && (path.length === 2 || (path.length === 3 && path[2] === "paged"))) {
      access(path[2] ? "admin.GetRulesPaged" : "admin.GetRules");
      const rows = only(state.rules).filter(row => matches(query.get("eventKey") ?? search, row.eventKey) &&
        (!query.get("status") || row.status === query.get("status"))).map(ruleView);
      return response(path[2] ? page(rows, query) : rows);
    }
    if (method === "POST" && path.length === 2) {
      access("admin.CreateRule");
      const input = ruleInput.parse(body);
      const id = Math.max(0, ...state.rules.map(row => row.id)) + 1;
      const row = { ...input, id, systemId: tenant(), status: "Draft" as const, publishedAt: null };
      state.rules.push(row);
      return saved(ruleView(row), 201);
    }
    if (method === "POST" && path.length === 4 && path[3] === "publish") {
      access("admin.PublishRule");
      const row = currentRule();
      requireCondition(row.status === "Draft", 409, "Only draft rules can be published.");
      for (const rule of state.rules) {
        if (rule.systemId === row.systemId && rule.eventKey === row.eventKey && rule.status === "Published") rule.status = "Archived";
      }
      row.status = "Published";
      row.publishedAt = new Date().toISOString();
      return saved(ruleView(row));
    }
    if (method === "PUT" && path.length === 3) {
      access("admin.UpdateRule");
      const row = currentRule();
      requireCondition(row.status === "Draft", 409, "Only draft rules can be edited.");
      Object.assign(row, ruleInput.parse(body));
      return saved(ruleView(row));
    }
    if (method === "DELETE" && path.length === 3) {
      access("admin.DeleteRule");
      currentRule().status = "Archived";
      return saved();
    }
  }
  if (prefix === "admin/redemptions") {
    if (method === "GET" && path.length === 3 && ["pending", "history"].includes(path[2])) {
      access(path[2] === "pending" ? "admin.GetPendingRedemptions" : "admin.GetRedemptionHistory");
      const desired = path[2] === "pending" ? "Pending" : query.get("status");
      const rows = only(state.claims).filter(row => desired ? row.status === desired : row.status !== "Pending")
        .sort(byRecent).map(row => claimView(state, row))
        .filter(row => matches(search, row.externalUserId, row.rewardName, row.id));
      return response(page(rows, query));
    }
    if (method === "PUT" && path.length === 4 && path[3] === "status") {
      const viewer = access("admin.UpdateRedemptionStatus");
      const claim = found(only(state.claims).find(row => row.id === path[2]), "Reward claim not found.");
      const input = claimStatusInput.parse({ ...body, cancelReason: body.cancelReason ?? body.reason });
      return saved(claimView(state, updateClaim(state, claim, input, viewer.username)));
    }
  }
  if (method === "GET" && prefix === "admin/ledger" && path.length === 3 && ["search", "search-paged"].includes(path[2])) {
    access(path[2] === "search" ? "admin.SearchLedger" : "admin.SearchLedgerPaged");
    const userId = query.get("userId");
    const accountIds = new Set(only(state.accounts).filter(row => !userId || row.externalUserId === userId || row.id === userId).map(row => row.id));
    const rows = only(state.ledger).filter(row => accountIds.has(row.accountId) && matches(search, row.eventKey, row.description, row.referenceId))
      .sort(byRecent).map(({ metadata, ...row }) => ({ ...row, externalUserId: state.accounts.find(account => account.id === row.accountId)?.externalUserId ?? "" }));
    return response(path[2] === "search" ? rows : page(rows, query));
  }
  if (method === "POST" && prefix === "admin/reconcile" && (path.length === 2 || (path.length === 3 && ["check", "repair"].includes(path[2])))) {
    const repair = path[2] === "repair";
    access(repair ? "admin.RepairBalances" : path[2] === "check" ? "admin.CheckBalances" : "admin.RunReconciliation");
    const result = reconciliation(state, id, repair);
    return repair && result.mismatchCount ? saved(result) : response(result);
  }
  if (prefix === "admin/merchant-applications") {
    access("systems.CreateSystem");
    if (method === "GET" && path.length === 2) {
      const status = merchantStatus.optional().parse(query.get("status") || undefined);
      const rows = state.merchantApplications.filter(row => (!status || row.status === status) &&
        matches(search, row.shopName, row.email)).sort(byRecent).map(merchantApplicationView);
      return response(page(rows, query));
    }
    if (method === "POST" && path.length === 4 && (path[3] === "approve" || path[3] === "reject")) {
      return saved(reviewMerchantApplication(state, path[2], path[3], actor.username));
    }
  }
  if (prefix === "admin/rbac") {
    access("rbac.Manage");
    const roles = [...state.roles, ...defaultRoles.filter(row => !state.roles.some(role => row.name === role.name))];
    if (method === "GET" && path.length === 2) return response({
      roles, permissions: catalog, users: state.members.map(({ passwordHash, ...member }) => member),
    });
    if (method === "POST" && path.length === 3 && path[2] === "roles") {
      const value = name.parse(body.name);
      requireCondition(!roles.some(role => role.name.toLowerCase() === value.toLowerCase()), 409, "That role already exists.");
      state.roles.push({ name: value, permissions: [] });
      return saved({ name: value }, 201);
    }
    if (method === "PUT" && path.length === 5 && path[2] === "roles" && path[4] === "permissions") {
      const role = found(roles.find(role => role.name === path[3]), "Role not found.");
      const permissions = [...new Set(z.array(z.string().refine(value => catalog.includes(value))).parse(body.permissions))];
      state.roles = state.roles.filter(row => row.name !== role.name);
      state.roles.push({ name: role.name, permissions });
      return saved();
    }
    if (method === "PUT" && path.length === 5 && path[2] === "users" && path[4] === "role") {
      const member = found(state.members.find(row => row.id === path[3]), "Member not found.");
      requireCondition(!member.systemId, 409, "Merchant permissions are managed by the shop account.");
      member.role = found(roles.find(role => role.name === body.name), "Role not found.").name;
      return saved();
    }
    if (method === "POST" && path.length === 3 && path[2] === "users") {
      const input = z.object({ username: name, passwordHash: z.string().regex(/^[a-f0-9]{32}:[a-f0-9]{128}$/i), role: name }).parse(body);
      requireCondition(!usernameTaken(state, input.username) &&
        !state.merchantApplications.some(row => row.email === input.username.toLowerCase() && row.status === "Pending"),
      409, "That username is already in use.");
      requireCondition(roles.some(role => role.name === input.role), 400, "Choose an existing role.");
      const id = randomUUID();
      state.members.push({ ...input, id, active: true });
      return saved({ id, username: input.username, role: input.role, active: true }, 201);
    }
  }
  throw new ApiError(prefix === "admin/rbac" || prefix === "admin/merchant-applications" ? 405 : 404, "API route not found.");
}
