# Internal service and client contracts

These are proposed ownership boundaries, not new public HTTP APIs. Keep existing DTO fields, method behavior, cancellation and result/error mapping. Preserve namespaces/types initially; internal caller signatures can migrate in verified tasks.

## API services after removing IAdminService

| Owner | Existing responsibilities to move/retain |
| --- | --- |
| `IPointRuleService` (new) | GetRules/GetRulesPaged, CreateRule, UpdateRule, PublishRule, DeleteRule; own RuleProjection/status normalization/publishing helpers |
| `IDashboardQueryService` (new) | Dashboard stats and insights |
| `IReportService` (new) | Daily report |
| `ILedgerQueryService` (new) | SearchLedger and SearchLedgerPaged |
| `IReconciliationService` (new) | Existing RunReconciliation with check/autoRepair semantics; endpoints continue exposing current run/check/repair routes |
| Existing `IAccountService` | Account CRUD/lookup/history plus admin QuickLookup/AdjustPoints and adjustment helpers |
| Existing `IRewardService` | Reward CRUD/active listing plus AdjustRewardStock |
| Existing `ISystemService` | System CRUD/list plus RotateApiKey |
| Existing `IRedemptionService` | Public ClaimReward plus pending/history/UpdateRedemptionStatus management operations under RewardClaims ownership; keep each workflow's transaction distinct |
| Existing `ILoyaltyEventService` | Public ProcessEvent and its validation/calculation/ledger tasks under PointEvents ownership |
| `IRbacService` (new) | Database-heavy role/user/list/assign/set-permissions operations currently in RbacController; protect last active permission manager |
| Existing auth/token services | Login/Me and signing/validation responsibilities; preserve scoped auth and singleton token lifetime |

Query services must not call MVC actions. A service may use narrowly shared query expressions; avoid a cyclic account -> claim service -> account service dependency. Quick lookup assembles the same DTO from shared projections on its existing context.

## Shared helper ownership

- `RuleProjection` and `NormalizeRuleStatus`: point rules. Audit callers of archive helpers; do not use restructuring to change their algorithm or invoke currently unused helpers.
- `RedemptionProjection(bool isMySql)`: one shared EF query expression used by claim lists/history and customer quick lookup. Preserve `utf8mb4_bin` comparison and original negative `REDEEM` amount lookup/fallback.
- `LedgerProjection`: one expression used by ledger search and quick lookup.
- `ResolveSystemId`: share only its current requested/default precedence, trimming and empty-value semantics.
- `EnsureSystemExistsAsync`: inventory actual callers and side effects before relocation. It can create data; do not replace with a pure validator or call it from additional paths.
- Claim refund/loading/validation helpers: stay with the claim workflow on the same scoped context. No independent SaveChanges/transaction in newly introduced helpers.
- Keep MySQL/Turso checks in their current query/lock positions; do not hide provider behavior behind a generalized repository rewrite.

## Blazor transport and feature clients

| Client | Existing LoyaltyApiClient methods |
| --- | --- |
| Authentication client | LoginAdmin, GetAdminMe (including explicit token override), LogoutAdmin |
| Dashboard client | Stats and insights with current range/system query handling |
| Reports client | Daily report/date handling |
| Accounts client | CRUD, pagination, history, quick lookup and manual adjustment |
| PointRules client | List/paged/create/update/publish/delete |
| Rewards client | CRUD/active listing/stock adjustment |
| RewardClaims client | Pending/history/status operations |
| Ledger client | Search and paged search |
| Reconciliation client | Run/check/repair |
| Systems client | CRUD/list/paged/key rotation |
| Integration client | Public ProcessEvent and ClaimReward used by sandbox |

Common transport owns current HTTP request construction, base address, bearer/integration/system headers and error-content reading. Feature clients retain current per-method return behavior: null vs empty list vs exception, error messages and query escaping. Move App DTOs to feature-local Contracts files with unchanged properties/defaults; do not auto-share or rename them because API types look similar.

Authentication endpoints, cookie events and `PermissionAuthorizationHandler` migrate to the authentication client; pages migrate to their feature client(s). `SystemStateService` remains scoped and preserves both change events and their current firing behavior.

## Endpoint migration decision

Keep existing endpoint action identity/attributes initially. Replace aggregate dependencies incrementally with explicit feature services (action-level `[FromServices]` for existing partial AdminController where that avoids a new large constructor). Keep common current-system/actor resolution in its existing shared context. Capture API descriptions before/after to ensure injected services are not request parameters. RbacController becomes a thin HTTP mapper over IRbacService without changing status/conflict/result behavior.

## Lifetime and transaction contract

The request resolves one scoped context across participating services/facades. No singleton can capture context, current system, session or user token. No parallel EF operations are added on that context. Existing operation owns begin/save/commit/dispose/cancellation; helpers only participate. Preserve stock adjustment's current single-save behavior and every operation's current isolation level rather than introducing a global transaction policy.
