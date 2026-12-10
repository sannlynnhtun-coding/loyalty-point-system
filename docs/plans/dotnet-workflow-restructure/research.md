# Research decisions

Research used current repository source; no application/database startup or dependency installation was performed. A read-only research agent examined service/helper/transaction boundaries as requested by the planning skill.

## Preserve the four projects

- Decision: retain App, Api, Database and Configuration; reorganize ownership internally.
- Rationale: App already references Api and Configuration; the change does not require a new domain/contracts assembly. Database/provider changes are expressly outside scope.
- Alternatives: new layered projects or a generic repository add migration work without helping the immediate screen/service separation.

## Folder moves before service splitting

- Decision: move files while keeping namespace/partial identity first, then migrate responsibilities to canonical services.
- Rationale: many per-action files are still parts of the same AdminController/AdminService/AccountService. Directory splitting alone does not reduce the IAdminService aggregate.
- Alternatives: simultaneous namespace/controller/behavior rewrites make endpoint and DI regressions harder to isolate.

## Existing feature services versus new aggregates

- Decision: extend account/reward/system/redemption ownership for their matching admin methods; introduce cohesive rule/dashboard/report/ledger/reconciliation/RBAC services.
- Rationale: avoids two permanent business services for the same workflow and keeps shared context/transaction participation explicit.
- Alternatives: one new service per action creates excessive wiring; retaining a renamed IAdminService preserves the current coupling.

## Shared EF query expressions

- Decision: extract reusable ledger/claim projections as EF expressions with provider-aware parameters; keep command helpers with their workflow.
- Rationale: QuickLookup shares both projections. RedemptionProjection uses explicit MySQL GUID collation to recover the original redeemed cost.
- Alternatives: compiled/memory-only mappers or early ToList alter SQL translation and can change cost/history results.

## Transaction preservation

- Decision: retain each operation's isolation/save/commit/cancellation sequence on one scoped context.
- Rationale: awards/claims/refunds/adjustments/publish/repair and RBAC protect different invariants. Rule update has its current default isolation; stock adjustment uses one save. RBAC locks the permission row before checking the last manager.
- Alternatives: global unit-of-work or standardized Serializable wrappers risk nesting transactions, changing lock behavior or adding commits inside helpers.

## Thin existing endpoints

- Decision: preserve route/action/permission identity; migrate dependencies explicitly, using action service injection for partial admin endpoints where appropriate. Extract RBAC persistence behind a service last.
- Rationale: current permission checks reflect the API assembly and seeded permission catalog. Route names and HTTP result mapping are external contracts.
- Alternatives: freely renaming controller/action types can change generated metadata; a permanent forwarding facade leaves the structure unfinished.

## Feature clients with one transport

- Decision: separate feature HTTP methods and App DTOs while sharing request construction/base address/auth/error handling.
- Rationale: LoyaltyApiClient contains auth, read/write features and public sandbox calls. PermissionAuthorizationHandler only reuses a session for the same request/token and refreshes other authorization contexts.
- Alternatives: per-client token caching or singleton/default Authorization headers risk crossing request/user boundaries; unifying App/API DTOs can change defaults/JSON shape.

## Validation and startup

- Decision: build/reflection/DI/fake-handler checks first; provider tests only against disposable test stores. Do not execute configured App/API startup for a quick smoke test.
- Rationale: ApiHosting selects providers, creates local data directories and may EnsureCreated/seed; App can host that API too. Existing MySQL launcher uses a randomly named disposable container/database and existing schema SQL, not user storage.
- Alternatives: pointing existing checks at configured data violates the no-DB-change constraint. InMemory cannot prove provider locks/SQL translation.

## Spec Kit availability

- Decision: standalone artifacts under docs/plans/dotnet-workflow-restructure; do not initialize missing .specify scaffolding.
- Rationale: skill project prerequisites/constitution are absent. No before/after hooks are registered because the extension file is absent.
- Alternatives: tool installation/project bootstrap is separate work, not implicit in this planning request.

All architecture decisions are resolved. SDK/Docker/native provider test availability remains an implementation environment check, not an unresolved product decision or a passed validation gate.
