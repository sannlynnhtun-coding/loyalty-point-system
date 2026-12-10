# .NET implementation checkpoints

No configured user DB/application startup, migration, seeding or production mutation is part of this execution. Provider checks use isolated disposable test storage only.

## N01 — Baseline

SDK 10.0.404 satisfies the repository roll-forward policy. Production projects and both test executable projects build. Original 52 security checks pass. Added a reflection snapshot for HTTP verbs/routes/action binding/permission metadata, Razor route identities and API/App DTO property contracts without application or DB startup.

Provider, task and final validation results are recorded at their checkpoints below.

N01 provider baseline: 13 disposable MySQL assertions and 10 disposable Turso assertions passed, including replay, original-price refund and provider-specific last-manager protection.

N01 checkpoint: production build, security/compatibility checks, disposable Turso workflow, protected-source comparison and staged diff check passed.


## N02 — Blazor workflow folders

Moved existing pages/resources under Components/Features, using PointRules and RewardClaims ownership. Explicit Razor namespaces retain original CLR page identities, @page routes, layouts and policy metadata; Tailwind already scans the entire App tree. No screen behavior or client dependency changed.

N02 checkpoint: production build, security/compatibility checks, disposable Turso workflow, protected-source comparison and staged diff check passed.


## N03 — API feature folders

Reorganized API contracts, endpoints, services and per-action operations by workflow. Existing CLR namespaces/partial types, explicit HTTP routes and authorization metadata remain unchanged. Shared AdminController/AdminService are temporary coordination points for subsequent service extraction.

N03 checkpoint: production build, security/compatibility checks, disposable Turso workflow, protected-source comparison and staged diff check passed.


## N04 — Hosting/request infrastructure

Extracted App auth endpoint mapping at the same pipeline location; centralized transport request-time header/error logic without caching tokens. Organized system state/permission handler/API hosting and infrastructure physically, retaining namespaces, registration lifetimes, startup order and data/key paths. Client facade remains temporary.

N04 checkpoint: production build, security/compatibility checks, disposable Turso workflow, protected-source comparison and staged diff check passed.


## N05 — Query services and shared expressions

Extracted dashboard/report/ledger/reconciliation services and quick lookup account ownership. Canonical shared EF expressions retain original debit GUID collation and query translation. Existing partial AdminController actions use FromServices dependencies without changing request parameters. Temporary compatibility methods delegate using the same scoped context; no additional contexts/transactions are opened.

N05 isolated MySQL workflow/concurrency checks also passed after projection/service extraction.

N05 checkpoint: production build, security/compatibility checks, disposable Turso workflow, protected-source comparison and staged diff check passed.


## N06 — Point rule service

PointRuleService owns rule list/CRUD/publish, status normalization and rule projection/helpers. Endpoints use canonical scoped service via FromServices. Ratio/Flat validation, query/update/publish algorithms and original transaction isolation/save order are unchanged.

N06 checkpoint: production build, security/compatibility checks, disposable Turso workflow, protected-source comparison and staged diff check passed.


## N07 — Account/reward/system commands

Moved manual adjustment and its private account-loading helpers into existing AccountService; stock into RewardService; key rotation into SystemService. Shared system resolution retains requested/default precedence and trimming. Same scoped context and original SaveChanges/transaction behavior retained.

N07 provider verification: all 20 MySQL checks and 17 Turso checks passed, including canonical setup/award/adjustment/stock/query/key-rotation services.

N07 checkpoint: production build, security/compatibility checks, disposable Turso workflow, protected-source comparison and staged diff check passed.


## N08 — Claim/event workflows

Canonical RedemptionService now owns public claim plus pending/history/status/refund operations and private helpers. One original context/transaction per operation and provider expressions are preserved. Reward integration checks now construct RedemptionService directly rather than testing through the temporary AdminService facade. PointEvents service has explicit service ownership; its algorithm is unchanged.

N08: isolated MySQL 20 checks and Turso 17 checks passed against canonical RedemptionService, including original-cost refund and cancelled replay.

N08 checkpoint: production build, security/compatibility checks, disposable Turso workflow, protected-source comparison and staged diff check passed.


## N09 — RBAC service

RbacController now maps HTTP results from IRbacService; database work/helpers live in RbacService. Original provider-specific transaction isolation, no-op UPDATE/FOR UPDATE lock order, rollback/status bodies and last-manager invariant are retained. MySQL/Turso tests exercise canonical service via thin controller, retaining assertions.

N09: all 20 MySQL and 17 Turso checks passed after RBAC extraction; concurrent grant replacement, assignment and mixed requests retain exactly one active manager.

N09 checkpoint: production build, security/compatibility checks, disposable Turso workflow, protected-source comparison and staged diff check passed.


## N10 — Feature API clients

Created 11 feature clients over one request-time HTTP transport; moved all 45 existing App DTO classes to feature Contracts without namespace/property changes. Migrated pages/layout/auth endpoints/cookie validation/permission handler to feature clients. Base address remains configured once; session/headers/errors remain shared and no user token is cached. Aggregate client is now unused and will be removed in N11.

N10 checkpoint: production build, security/compatibility checks, disposable Turso workflow, protected-source comparison and staged diff check passed.


## N11 — Final canonical ownership

Removed the aggregate IAdminService/AdminService and LoyaltyApiClient after all callers migrated; renamed per-action partial files to their canonical service. Existing controller identities, namespaces, route attributes and DTO contracts remain stable. Final provider/DI/source/UI validation follows; no user data, schema, provider/config or Next.js source changed.


### Final verification

- Production build with the normal Tailwind asset build: succeeded, zero warnings/errors. Test executables also compile.
- Security/contract/DI/fake-HTTP checks: 78 passed against the original route/action/permission/Razor/DTO snapshot.
- Disposable MySQL: 20 passed, including concurrent RBAC locks, replay and original-cost refund. Disposable Turso: 17 passed. Both use test-only storage; no configured App/API database was opened.
- Token-body source comparison: 50 API operation/helper bodies and 43 App HTTP method bodies match the pre-refactor implementation after ownership/transport aliases are normalized.
- Protected Database/Configuration/Config/Next.js source hashes remain unchanged. Generated CSS has no content diff.
- Isolated Blazor host (fake authentication/HTTP and no DB registration): navigation clicks across 11 screens produced the expected routes/titles without load failures. At phone width, Customers/Add customer dialog remained within the viewport.
- UI coverage limit: synthetic-host smoke checks do not constitute a full manual end-to-end exercise of every mutation, keyboard/focus interaction, system-switch combination or production deployment. Business operations are covered by the provider checks above. No live deployment was requested or verified.
- Removed all aggregate service/client consumers and facades. Canonical ownership and repeatable validation commands are documented in docs/dotnet-architecture.md.

N11 checkpoint: production build, security/compatibility checks, disposable Turso workflow, protected-source comparison and staged diff check passed.
