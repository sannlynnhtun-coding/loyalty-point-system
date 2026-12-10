# Next.js workflow restructure implementation plan

Status: implementation completed through T09. See [execution.md](execution.md) for checks and preserved behavior. The original planning commit contained documents only; later task commits implement this design.
Branch at planning: `master`. Do not rename it or create a branch implicitly.

## Technical context

- Runtime: Node.js 24.x; installed Next.js 16.5.1, React 19, strict TypeScript, App Router.
- UI: existing ReUI/Base UI components, Tailwind/global CSS and workflow CSS modules.
- Validation/calculation: Zod 4 and Decimal.js. Preserve their current schemas and calculation semantics.
- Persistence: private Google Sheets snapshot/revision adapter; existing local demo adapter. Keep serialization, ordering, limits, transactions, and environment names unchanged.
- Async purchases: Upstash Redis/QStash; retain existing callback URLs, status token handling and queue behavior.
- Verification: `npm run typecheck`, `npm test`, `npm run build`, plus targeted HTTP and browser compatibility checks.
- Research sources: repository files and installed Next.js documentation. No dependency change is needed.

## Gates

| Gate | Planning result | Implementation requirement |
| --- | --- | --- |
| Authorized scope | Defined in spec.md | Only Next.js extraction and supporting docs/tests |
| URL/API compatibility | Contract captured | Compare each extraction to the baseline |
| Database/data preservation | Design requires no storage change | No initializer, import, migration or production mutation |
| Auth/tenant isolation | Existing checks must remain | Preserve permission names, credential handling and validation order |
| Client/server boundary | Separate runtime ownership | No server runtime imported by browser entry points |
| Spec Kit constitution | Not evaluable: absent | Do not claim formal compliance; initialization is separate work |
| Extension hooks | No `.specify/extensions.yml` found | Recheck before later Spec Kit runs |

User constraints are the acceptance gates for this adapted plan. There are no unresolved product decisions; absence of Spec Kit scaffolding is a documented tooling limitation.

## Design

```text
nextjs/
  app/                         # Existing route files/URLs retained
  features/
    authentication/
    merchant-registration/
    merchant-applications/
    overview/
    customers/
    point-rules/
    rewards/
    reward-claims/
    points-ledger/
    daily-report/
    balance-check/
    systems/
    team-access/
    integrations/
  domain/
    model.ts                   # Unchanged canonical persisted schema/types
    points/
      calculation.ts
      ledger.ts                # Common point posting/invariants
  server/
    auth/
    storage/
    queue/
    api/                       # HTTP parsing, dispatch, responses/context
    demo/                      # Existing demo behavior only
  shared/
    layout/                    # Shell, navigation and workspace orchestration
    components/                # Generic form/table/dialog/search/pagination
    ui/                        # Existing UI primitives; preserve ReUI names
    api/                       # Browser HTTP client/errors, no secrets
    types/                     # Small browser-safe cross-feature types
    utils/                     # Formatting, matching, pagination when shared
  tests/                       # Existing tests retained; targeted checks as needed
```

Each feature owns its screen, editor/rows, feature types/schemas and operations. Add `server/` inside a feature only for its privileged operations; add hooks only when an actual reusable state responsibility emerges. Do not create empty boilerplate directories. Shared ledger mechanics remain in the domain; customer, award, claim and reconciliation use cases call them without creating circular feature imports.

Dependency direction: route entry points -> workspace/screens or server dispatch -> feature operations -> domain. Shared browser modules and domain never import infrastructure or screens. Infrastructure may depend on domain types, but must not import UI. Type-only imports from server-owned files should migrate to browser-safe ownership. Avoid barrels that mix server and client exports.

## Current-to-target mapping

| Current file | Planned destination/responsibility |
| --- | --- |
| `components/workspace.tsx` | Thin shared workspace controller + layout/navigation; authentication and each screen extracted |
| `components/sections.tsx` | Feature rows/editors/screens; generic SearchBox/NewButton/actions contract in shared |
| `components/elements.tsx`, `ui/`, `reui/` | Shared components/UI, preserving styling and focus behavior |
| `components/account-frame.tsx` | Shared account layout; authentication field components where appropriate |
| `components/system-switcher.tsx` | Systems feature control consumed by shared workspace |
| `components/client.ts` | Shared browser HTTP/formatting + feature view types |
| `components/overview.tsx` | Overview screen; reusable ledger presentation owned by points-ledger |
| Merchant components | Merchant-registration and merchant-applications features |
| `components/rule-preview.tsx` | Point-rules feature |
| `lib/point-calculation.ts`, `model.ts` | Domain calculation and unchanged canonical model |
| `lib/loyalty.ts` | Customer/award/claim/reconciliation use cases and schemas + shared domain ledger |
| `lib/admin.ts`, `admin-views.ts` | Feature operations/views + thin shared authorized dispatcher |
| `lib/auth.ts`, `store.ts`, `purchase-jobs.ts`, `demo.ts` | Server auth/storage/queue/demo infrastructure, pure types split out |
| `lib/merchants.ts` | Merchant feature operations/schemas; preserve approval transaction |
| `lib/openapi.ts` | Integration documentation definition, consuming unchanged canonical request schemas |
| `app/api-workflow/*` | Keep page as entry; workflow UI/copy/styles may move together into integrations |
| `app/api/v1/[...segments]/route.ts` | Retain route exports/options; delegate to server HTTP handler |
| `app/api/queue/*` | Retain callback files; update imports only |

## Extraction strategy

1. Capture URL/HTTP/security/state baselines and establish the compatibility checklist.
2. Extract shared browser primitives and the pure domain calculation/model without changing exported semantics.
3. Extract authentication and merchant workflows, then customers, rules, rewards/claims, and inspection/admin screens in reviewable tasks.
4. Extract domain/use-case operations and server infrastructure after screen boundaries are clear.
5. Reduce catch-all route and workspace to coordination; update tests/scripts/docs and remove obsolete shims.

Use temporary compatibility re-exports only to keep intermediate commits working; list and remove them before completion. Use `git mv` for intact files. Do not combine extraction with renaming persisted fields, changing validation, optimizing queries, or correcting existing business behavior.

## Risks and controls

- Workspace state resets: preserve current search/filter/page/account/dialog reset triggers, request cancellation and refresh behavior before considering hook cleanup.
- Server leak/cycles: keep schemas/types separate from crypto/Google/queue clients; inspect imports and run production build after boundary moves.
- API dispatch drift: preserve route precedence, optional bodies, credential selection, error conversion, response shape and transaction boundaries.
- Replay/refund drift: preserve claim ID byte order, reference scopes, point-credit consumption and original claim cost.
- Hidden storage changes: treat field names, collection order and snapshot revision format as frozen; no live data access for validation.
- Existing tests import `lib/` directly: update them to canonical destinations; a passing shim alone is not final evidence.

## Delivery

Follow [tasks.md](tasks.md) sequentially. Each task has its own Conventional Commit and normal push to the current branch. Verify the remote is not ahead; if it is, inspect and integrate safely before pushing. A task is complete only when its checks pass and the pushed commit is confirmed. Roll back a faulty pushed extraction with a new revert commit, never a force push.

This planning delivery is committed as `docs(plan): define Next.js workflow restructuring tasks`. Implementation task commits are future work; this document does not claim they have been executed.

## Post-design gate review

The proposed design preserves routes, storage schemas and behavior by construction and supplies compatibility checks. Actual behavior gates remain to be demonstrated during implementation. Formal Spec Kit setup/constitution evaluation remains unavailable. No application or DB change is part of this planning commit.
