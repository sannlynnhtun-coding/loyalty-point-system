# .NET workflow organization

The existing four projects remain. Public URLs, controller/action identities, DTO namespaces/properties, permissions and EF/provider/configuration behavior are retained.

- `LoyaltySystem.App/Components/Features`: Razor screens grouped by workflow; explicit namespaces retain original route component identities. Layout/UI remain shared.
- `LoyaltySystem.App/Features`: feature HTTP clients and App DTO contracts. Existing DTO namespaces are retained intentionally; folders describe ownership. Eleven clients replace the old aggregate client.
- `LoyaltySystem.App/Infrastructure`: request-time HTTP transport, request-local authentication/session behavior and scoped system selection. The transport never stores a user's token in a singleton/default header.
- `LoyaltySystem.App/Hosting`: browser auth endpoint composition, called at the same pipeline position as before.
- `LoyaltySystem.Api/Features`: contracts, endpoints, scoped services and per-action partial implementations. Partial service files carry the canonical service's name rather than `AdminService`.
- `Features/Shared/Queries` owns reusable EF expressions; `Shared/SystemScope` owns existing system-resolution semantics. Expressions remain translatable, including MySQL GUID collation/original debit lookup.
- `LoyaltySystem.Api/Hosting` and `Infrastructure` retain API composition/auth/authorization/system-context behavior.
- `LoyaltySystem.Database` and `LoyaltySystem.Configuration` remain unchanged.

## Service ownership

Point rules, dashboard, reports, ledger, reconciliation and RBAC have cohesive services. AccountService includes quick lookup/manual adjustments; RewardService includes stock adjustment; SystemService includes key rotation; RedemptionService includes public claim and claim management. Event processing and auth/token services retain their existing responsibilities.

The partial AdminController retains public action identity while explicit `[FromServices]` dependencies select the feature service. There is no IAdminService forwarding facade. RbacController maps RbacService outcomes to the same HTTP results. Services share the current scoped AppDbContext and preserve each operation's transaction/isolation/save/commit order; helpers do not open nested transactions or independent contexts.

## Validation

```powershell
dotnet build LoyaltySystem.slnx -p:BuildTailwindCss=false
dotnet run --project tests/LoyaltySystem.SecurityChecks/LoyaltySystem.SecurityChecks.csproj -p:BuildTailwindCss=false
dotnet run --project tests/LoyaltySystem.MySqlIntegrationChecks/LoyaltySystem.MySqlIntegrationChecks.csproj -- --turso
& .\tests\LoyaltySystem.MySqlIntegrationChecks\Run-MySqlIntegrationChecks.ps1
```

Security checks include HTTP/Razor/DTO reflection snapshots, fake-handler client behavior and DI lifetime/dependency validation without app/database startup. Turso checks create only a uniquely named disposable temporary store; the MySQL launcher creates only its isolated disposable Docker test database. Both retain replay/refund/last-manager assertions and exercise canonical setup/award/adjustment/stock/query/key-rotation services.

Never substitute configured user DB connections or start the configured App/API to run a quick check: existing startup may initialize or seed data. See [implementation log](plans/dotnet-workflow-restructure/execution.md) and [validation guide](plans/dotnet-workflow-restructure/quickstart.md).
