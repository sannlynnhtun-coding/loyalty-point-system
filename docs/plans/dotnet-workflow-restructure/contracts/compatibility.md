# Public compatibility contract

Baseline: checked-out .NET implementation at `f675138`. N01 records concrete action/DTO/model/DI snapshots; this inventory does not replace the source.

## Screen and hosting routes

Retain `/`, `/login`, `/accounts`, `/accounts/{AccountId:guid}/history`, `/rules`, `/rewards`, `/redemptions`, `/audit`, `/reconciliation`, `/systems`, `/guide`, `/api-guide`, `/sandbox`, `/weather`, `/Error`, including existing query handling, authorization policies, layouts and redirect behavior. Do not add new routes merely because target folders have new names. Preserve navigation active states, system-selection events, pagination/search/filter state and event unsubscription.

Retain App `/auth/login`, `/auth/logout`, `/auth/me`, cookie/token claims, expiration, safe local return URL validation, policy/session validation and current antiforgery configuration. Preserve both integrated demo API hosting and separately hosted API configuration.

## API and metadata

- Preserve every HTTP verb/route/action and model-binding attribute in Accounts, Rewards, Systems, Events, Redemptions, Admin and RBAC endpoints.
- Public examples include `/api/v1/events/process`, `/api/v1/accounts/lookup/{...}`, `/api/v1/rewards/active`, `/api/v1/redemption/claim`; exact route parameter names/templates come from the N01 source inventory.
- Freeze admin auth, rules/publishing, claims/history/status, point/stock adjustments, key rotation, dashboard/reports, ledger, reconciliation and RBAC contracts.
- Preserve status codes, error body/text, response projections, nullable/default values, query escaping/casing, permission identifiers and security/header requirements.
- Preserve Swagger/Scalar endpoint locations and API descriptions. Folder/namespace/service moves must not silently change required query/body parameters or expose injected service types.
- Keep current controller/action identity while partial endpoints migrate. Security reflection must still inspect the whole API assembly, not just moved feature namespaces.

## Existing behavior, not Next.js parity

The .NET event request currently uses `EventValue` and its own DTO/validation rules. The admin rule controller currently accepts Ratio/Flat. Existing .NET account/contact, report, claim and authentication behavior is authoritative; do not add Percentage support, async queue, merchant onboarding, new response fields or Next.js URL conventions in this plan.

## Data and transaction invariants

- Tenant scoping, requested/default system precedence and permissions remain enforced server-side.
- Keep original rounding/overflow/reference/claim ID behavior, account balances/lifetime/credit consumption, reward stock and ledger/history projections.
- Refund the original redeemed cost after reward price changes; preserve replay behavior for closed claims and one transaction for refund/status/stock/ledger changes.
- Preserve all original transaction isolation and save/commit positions: awards, claims, adjustments, rule update/publish, repair and RBAC have different requirements.
- Preserve MySQL ReadCommitted vs Turso Serializable RBAC transactions, lock-before-check ordering, MySQL `FOR UPDATE`, Turso no-op UPDATE and last active `rbac.Manage` invariant.
- Keep EF expressions translatable; no early materialization or comparer/collation changes.
- Database entities/mappings/SQL/provider adapters, seed/bootstrap behavior, configuration paths and data/key directories are frozen. Validation must not run ordinary configured startup against them.

## Verification ownership

Fake HTTP handlers validate the App client request/response contract. Reflection/container checks validate route/permission/DI metadata. Existing security checks validate auth/session behavior. Disposable MySQL and isolated Turso checks validate provider/transaction behavior. A fake or EF InMemory provider cannot substitute for SQL translation/locking tests.
