# .NET workflow structure and service split plan

Status: implemented; N01–N11 completed. See execution.md for evidence and validation limits.
Branch: `master` (retain current branch unless the user requests another name).
Baseline: `f675138`.

## Technical context

- SDK policy: `global.json` requests .NET 10.0.100 with `latestFeature` roll-forward. App/API/tests target `net10.0`; inspect actual installed SDK at implementation baseline.
- UI: Blazor server interactivity, Razor routing, cookie authentication, permission policies, shared system-selection state and Tailwind build integration.
- Backend: ASP.NET Core MVC, same-namespace partial controllers/services, scoped EF `AppDbContext`, existing auth/token services.
- Persistence: current EF 9-era package references with MySQL/Turso-specific behavior. Preserve exact package versions, model metadata, providers and connection/config selection.
- Tests: executable `LoyaltySystem.SecurityChecks` and `LoyaltySystem.MySqlIntegrationChecks`; these are not ordinary discovered xUnit projects.
- App can host the API in its existing demo mode or call a separate API. Both composition paths must stay valid.
- Existing startup can create local directories, call `EnsureCreatedAsync` and seed demo data. Never start configured App/API against user storage during validation.

## Gates

| Gate | Design result | Required implementation evidence |
| --- | --- | --- |
| Scope | Folder organization and service/client split in one plan | No Next.js/business/DB changes |
| Routes/permissions | Frozen by compatibility contract | Reflection/endpoint inventory and request comparisons |
| Persistence | Models/mappings/provider/SQL untouched | Source/model snapshots plus isolated provider tests |
| Transactions | One owner per current workflow | Isolation/save/commit/lock order comparisons and behavioral tests |
| UI/session | Request-local validation and state preserved | Blazor session and fake-handler HTTP checks; isolated UI smoke |
| DI | Cohesive scoped services, token singleton retained | Container scope validation without app/database startup |
| Formal Spec Kit | Unavailable: project setup/constitution absent | Do not claim formal compliance |
| Hooks | `.specify/extensions.yml` absent | No registered hooks to dispatch; recheck before a later Spec Kit run |

There are no unresolved product choices. Runtime availability (SDK, Docker/provider test support) is checked in N01; missing tools are reported as validation limitations, never treated as a passing provider gate.

## Target structure

```text
LoyaltySystem.App/
  Components/
    Features/
      Authentication/ Dashboard/ Accounts/ PointRules/
      Rewards/ RewardClaims/ Audit/ Reconciliation/
      Systems/ Documentation/ Sandbox/ Examples/
    Layout/ UI/ Shared/
    App.razor Routes.razor _Imports.razor
  Features/
    Authentication/ Accounts/ PointRules/ Rewards/ RewardClaims/
    Dashboard/ Reports/ Ledger/ Reconciliation/ Systems/ Integrations/
      Contracts/                  # Existing App DTOs, feature-local clients
  Infrastructure/
    Http/ Authentication/ SystemSelection/
  Hosting/
  Program.cs                      # Composition only; behavior unchanged

LoyaltySystem.Api/
  Features/
    Authentication/ Accounts/ PointRules/ Rewards/ RewardClaims/
    PointEvents/ Dashboard/ Reports/ Ledger/ Reconciliation/
    Systems/ TeamAccess/
      Contracts/ Endpoints/ Services/ Operations/  # Only where needed
    Shared/
      Queries/                    # Reusable EF expressions
      Results/                    # Existing Result/PagedResult
      SystemScope/                # Only genuinely shared pure resolution
  Infrastructure/
    Authentication/ Authorization/ SystemContext/
  Hosting/
  FeatureManager.cs
  Program.cs

LoyaltySystem.Database/            # Frozen implementation/model/provider/SQL
LoyaltySystem.Configuration/       # Existing loading semantics retained
tests/
  LoyaltySystem.SecurityChecks/
  LoyaltySystem.MySqlIntegrationChecks/
```

Folder names describe ownership. Keep CLR namespaces/type names during initial physical moves, especially partial types. Move Razor-associated code/CSS/resources together and update `_Imports`, references and content scanning where necessary. Do not create empty pattern folders or delete existing example/error routes as cleanup.

## Responsibility boundaries

- Blazor screens consume feature HTTP clients, system state and UI contracts; no EF/business mutation logic enters components.
- Feature clients use one request-time transport for base address, bearer/integration headers and error reading. Keep feature-specific URI/query/payload and null/list/error semantics explicit.
- MVC endpoints retain route, action, permission, model-binding and error mapping; they call their own service. The existing partial `AdminController` may retain identity while action-level `[FromServices]` dependencies replace the aggregate. Verify these parameters are not exposed as request fields in API descriptions.
- Services own complete workflows on the existing scoped `AppDbContext`. Read/query services share expression projections rather than calling controllers or opening contexts.
- Helpers never start or commit new transactions underneath a workflow. `AppDbContext` is not captured by singleton services.
- Authentication/authorization and system context stay infrastructure; feature code must not bypass either after extraction.

Detailed method/helper ownership is in [contracts/services.md](contracts/services.md).

## Migration sequence

1. N01 captures every route/DTO/permission/DI and transaction baseline without starting a configured application.
2. N02-N03 reorganize App/API files while keeping namespace/partial identity and route metadata intact.
3. N04 establishes common transport/session/hosting seams, retaining startup order and data-source paths.
4. N05 extracts query services and shared projections; N06-N08 extract rules, customer/reward/system commands and claim/event workflows.
5. N09 extracts RBAC last because its provider locking/last-manager invariant is especially sensitive.
6. N10 migrates all Blazor/auth/host callers to feature clients; N11 removes forwarding facades and finishes compatibility validation.

Temporary `IAdminService`/`LoyaltyApiClient` forwarding facades can keep intermediate commits buildable. Move their real logic to canonical services/clients; do not duplicate implementations. Track remaining consumers and remove both facades by N11. Existing account/reward/system/redemption/auth services are reorganized or extended, not wrapped in another permanent aggregate.

## Service DI strategy

Keep feature business/query services scoped, `AppDbContext` scoped, and the existing token service singleton. Register at `FeatureManager` or feature registration extensions called from it. One forwarding facade must resolve the same scoped feature services/context, never instantiate replacements. Build a validation-only provider with scope/build checks and inert/test DB options; resolving dependencies must not execute initialization, queries or seeding.

App HTTP configuration remains centralized. Preserve request-time reads of `IHttpContextAccessor`; never cache a user's bearer token in a handler/singleton/default header. Feature clients may share the configured transport but do not add cross-request session caches. Preserve the same-request/same-token reuse rule in `PermissionAuthorizationHandler`.

## Risks and controls

- Partial-type coupling: inventory private helpers and constructors before moving methods. A folder move alone cannot separate service ownership.
- Provider query changes: preserve `Expression<Func<...>>`, the MySQL GUID collation and original debit projection. Do not insert `Compile`, early `ToList`, or change filters/order while extracting.
- Workflow commits: rule update/publish use their current isolation independently; stock adjustment stays its current single-save operation. Avoid standardizing transactions.
- Razor moves: route identity can survive but inferred namespaces, fully qualified references, isolated CSS and Tailwind scanning need verification.
- App/API DTOs: currently the App client contains its own models. Move their definitions intact; do not silently unify same-named API/App types or alter JSON defaults.
- Hosting: preserve integrated/separate API selection, relative paths, middleware order, cookie schemes, local return URL validation and existing antiforgery behavior.
- Existing tests directly construct old services/controllers. Update construction to canonical dependencies while retaining every assertion; a facade-only passing test is not final proof.

## Post-design gate review and delivery

The design includes both organization and service separation and requires no schema/data change. Behavioral/provider/DI gates remain to be demonstrated during implementation. Formal Spec Kit checks remain unavailable rather than marked passed. Follow [tasks.md](tasks.md), test each completed task and use its own Conventional Commit followed by normal push. No force push, unrelated staging, production mutations or implicit .NET/Next.js parity changes.
