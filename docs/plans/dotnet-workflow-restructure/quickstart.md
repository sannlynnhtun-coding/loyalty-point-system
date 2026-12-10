# Implementation validation guide

This guide documents repeatable checks. Implementation results and validation limits are recorded in execution.md.

## Baseline and safe setup

From the repo root, record branch/HEAD/status, actual SDK via `dotnet --info`, and existing route/permission/DTO/DI/model metadata. Keep unrelated untracked files outside commits. Do not run ordinary App/API startup or EF database commands against configured data: ApiHosting can create a DB/seed, and the App may invoke that same path.

## Build checks

```powershell
Set-Location D:\slh\proj\loyalty-point-system
dotnet build LoyaltySystem.slnx -p:BuildTailwindCss=false
dotnet build tests/LoyaltySystem.SecurityChecks/LoyaltySystem.SecurityChecks.csproj -p:BuildTailwindCss=false
dotnet build tests/LoyaltySystem.MySqlIntegrationChecks/LoyaltySystem.MySqlIntegrationChecks.csproj -p:BuildTailwindCss=false
```

Expected: no compile/Razor/DI contract errors. Explicitly building test projects matters because the current solution file lists the four production projects, not these test executables. The Tailwind override avoids unrelated generated CSS churn for intermediate C# checks. In the final UI validation also run the normal App build and inspect generated asset diffs and existing content scanning; retain no accidental unrelated output changes.

## Security, HTTP and dependency checks

```powershell
dotnet run --project tests/LoyaltySystem.SecurityChecks/LoyaltySystem.SecurityChecks.csproj -p:BuildTailwindCss=false
```

Audit the check executable at N01 before running and retain its assertion set. Expected: JWT signature/issuer/expiry/custom-role behavior, permission catalog/reflection and Blazor same-request/same-token authorization cache behavior remain correct.

Add focused tests for extracted feature clients with fake HttpMessageHandlers: method/path/query escaping, selected-system/integration/bearer headers, explicit session token override, error/null/list behavior and JSON property/default shape. These must not send network traffic to an actual API.

Validate feature DI via an inert/test configuration and provider build/scope validation without WebApplication startup, initialization or service queries. Compare HTTP action descriptions/permission metadata before and after; service-injection parameters must not become API request fields. Update old service/controller construction in tests without dropping original assertions.

## Provider checks in disposable storage only

Existing MySQL launcher, after inspecting its isolated connection/container guards:

```powershell
& .\tests\LoyaltySystem.MySqlIntegrationChecks\Run-MySqlIntegrationChecks.ps1
```

It uses Docker MySQL 8.0.44, a random container name, temporary password, loopback random port, `rbac_test` database and existing schema SQL. Do not substitute a configured/user database connection. Expected: original-cost refund after reward price change, claim replay/stock/ledger consistency and concurrent RBAC last-manager protection retain their existing assertions. Restore environment values and remove only the test container through the existing cleanup.

Run the isolated Turso checks with `dotnet run --project tests/LoyaltySystem.MySqlIntegrationChecks/LoyaltySystem.MySqlIntegrationChecks.csproj -- --turso`. For Turso-specific locking/translation, use a dedicated disposable test file/store under a test scratch directory and the existing provider. Never point it at App/API `data/`. Capture the provider baseline before extraction. Add targeted checks where missing; do not replace SQL-provider checks with EF InMemory. If Docker/native provider support is unavailable, report the exact missing check and leave the relevant provider gate pending; do not claim full validation or task completion solely from builds.

## UI/workflow checks

Use mocked feature clients or an explicitly isolated test-host configuration that cannot select real storage. Keep startup initialization disabled/isolated in the test host without changing production startup behavior. Verify all routes in [the compatibility contract](contracts/compatibility.md), refresh/back/forward/return URL, system switching, permissions, search/page/filter, dialogs, mobile navigation and event unsubscription.

Check accounts/history/adjustments, rules/create/edit/publish, rewards/stock, pending/history/fulfill/cancel, dashboard, audit, reconciliation, systems/key rotation, documentation and sandbox request flows. Preserve existing .NET display/calculation behavior; do not assert Next.js-only features. Inspect desktop/tablet/phone and keyboard/focus behavior.

## Per-task delivery

Run relevant baseline/regression tests after each extraction and build both production/test projects before each checkpoint. Stage only the task's files, inspect `git diff --cached` and `git diff --check`, use [tasks.md](tasks.md)'s Conventional Commit, normal-push the current branch, and verify remote HEAD. Never force push or suppress failing provider/security checks. Finish with no old facade consumers and unchanged DB/config/provider/Next.js source.
