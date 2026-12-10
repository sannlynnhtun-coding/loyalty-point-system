# Ordered tasks: folder organization and service splitting

All tasks N01–N11 are implemented and verified; see execution.md for evidence and validation limits. Follow N01-N11 sequentially; each completed task gets its own Conventional Commit and normal push after its checks pass. Keep current branch unless the user specifies another. Split an oversized task into smaller independently verified commits rather than combining unrelated behavior changes.

| Task | Work and acceptance checkpoint | Conventional Commit |
| --- | --- | --- |
| N01 | Capture routes/actions/permissions/DTO JSON/DI/model and private-helper/transaction baselines; audit test isolation/tool availability. Build production + both test projects; run security and isolated provider baselines. Add characterization only for real coverage gaps. | `test(dotnet): capture workflow and service compatibility baselines` |
| N02 | Move Blazor pages/components into workflow folders with associated code/CSS/resources; preserve @page/policies/layouts and existing example/error routes. Update namespaces/imports/references/content scanning only as needed. | `refactor(blazor): organize screens by workflow` |
| N03 | Organize API contracts/endpoints/operations under feature ownership while retaining CLR partial identity and HTTP metadata. Record shared helper dependencies; no business logic split/change yet. | `refactor(api): organize endpoint and contract files by feature` |
| N04 | Extract hosting/auth/system-selection organization and common App HTTP transport; preserve composition/startup/data paths, request-time header/error handling and session-cache rules. Keep facade working temporarily. | `refactor(dotnet): isolate hosting and shared request infrastructure` |
| N05 | Extract dashboard/report/ledger/reconciliation query services and shared EF projections; move QuickLookup read composition into account ownership. Preserve expression translation, ordering/scoping/report semantics and check/repair transaction ownership. Reconciliation service retains its repair operation intact, not a new wrapper transaction. | `refactor(api): separate reporting and query services` |
| N06 | Extract IPointRuleService and migrate rule endpoint dependencies. Own projection/status/publishing helpers; preserve create/update/publish isolation/save order and current Ratio/Flat validation. | `refactor(rules): isolate point rule service responsibilities` |
| N07 | Move manual adjustment/quick-lookup ownership into account service, stock adjustment into reward service and key rotation into system service. Preserve shared helper side effects and original command transaction/save behavior. | `refactor(api): align account reward and system operations` |
| N08 | Extend canonical redemption service with claim management and organize point-event service/tasks; preserve original debit/refund/replay/provider behavior on one scoped context per workflow. Update workflow tests to canonical service construction. | `refactor(claims): consolidate claim and event workflow services` |
| N09 | Extract IRbacService from controller persistence logic; keep endpoints as HTTP mappers. Retain provider lock-before-check order, last-manager invariant, isolation, cancellation/status behavior and concurrency assertions. | `refactor(access): isolate role and permission services` |
| N10 | Split App DTOs and HTTP methods into feature clients over common transport. Migrate pages, auth endpoints/cookie validation, policy handler and layout callers. Preserve fake-handler/session checks and feature-specific failure behavior. | `refactor(blazor): replace aggregate API client with feature clients` |
| N11 | Remove IAdminService/AdminService and LoyaltyApiClient forwarding facades/obsolete files once all consumers migrate. Validate final DI/no cycles, routes/DTO/model parity, security/provider/UI flows, normal UI asset build and all existing .NET assertions. Document final ownership and task evidence. | `refactor(dotnet): finalize workflow services and compatibility checks` |

## Completion rules

- Both folder structure and service/client separation are required; moving partial files into new folders alone is insufficient.
- No permanent forwarding facade, duplicate business algorithm or new generic repository. Only narrow helpers/projections are shared.
- Keep every intermediate task buildable with correct DI/lifetimes. No service owns an independent context/commit inside another operation.
- No new production behavior, HTTP/DTO/permission changes, Next.js edits, database/entity/provider/SQL/config changes or dependency upgrades.
- Security/transaction/provider checks are required where impacted. Missing tooling or a failing check is recorded as pending, not silently waived.
- Normal push only; inspect status/staged diff and leave pre-existing untracked API collections/export scripts untouched.
- Roll back a faulty pushed task with a new revert commit; never rewrite published history.

Definition of done: all N01-N11 acceptance checkpoints demonstrated and pushed, old aggregates removed, current URLs/.NET behavior preserved, no real DB changes, final report lists commits/checks and any validation limitations.
