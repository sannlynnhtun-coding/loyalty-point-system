# Research and decisions

## Feature ownership

- Decision: group code by the existing screen/business capability; retain a small workspace coordinator.
- Rationale: `workspace.tsx` combines auth, URL hash navigation, requests, modal lifecycle and screen rendering; `sections.tsx` combines unrelated editors/rows.
- Alternatives: file-type-only folders retain the current search overhead; one directory per workflow step duplicates customers/rewards shared across flows.

## Routing

- Decision: preserve `app/` entry points, all root hash keys, query behavior and API catch-all.
- Rationale: the current console uses `window.location.hash` and `hashchange`; this is not a route migration.
- Alternatives: real screen routes and route groups are deferred because they would change navigation/auth lifecycle.

## Client/server separation

- Decision: shared browser API/types, pure domain calculation/model, privileged server infrastructure, and explicit feature server modules.
- Rationale: installed Next.js server/client guidance assigns state/browser APIs to client modules and credentials to the server. Existing auth/storage/queue modules import Node crypto, Google and Upstash packages.
- Alternatives: moving the whole `lib/` into client-visible feature entry points risks leaking runtime dependencies; universal barrel exports obscure the boundary.

## Domain and use cases

- Decision: keep the persisted model canonical and unchanged; extract shared ledger invariants once. Separate use-case ownership from its UI.
- Rationale: awards, adjustments, claims/refunds and reconciliation share account/ledger state. Formula preview and award processing must use the same decimal calculation.
- Alternatives: duplicating calculation per screen or ledger mutation per feature risks different rounding/replay behavior.

## Server dispatch

- Decision: keep route files stable and extract handlers incrementally; centralize auth/tenant context while delegating authorized feature operations.
- Rationale: route precedence, body normalization, response mapping and transaction boundaries are behavioral contracts, not folder details.
- Alternatives: replacing the catch-all with many routes in this phase adds route/authorization risk with no user-requested benefit.

## Storage and queue

- Decision: move code/imports only; do not redesign adapters, environment variables, snapshot layout, queue identities or callbacks.
- Rationale: README and `store.ts` identify Sheets as the active backend; Redis/QStash status/retry behavior is already implemented. Legacy databases are outside scope.
- Alternatives: a database or repository abstraction rewrite is separate work and not needed for screen organization.

## Validation and tooling

- Decision: retain the three current test files and their business assertions; add only targeted compatibility checks for extraction risks, then browser smoke checks with synthetic/in-memory data.
- Rationale: existing tests cover concurrent award retries, Decimal rounding, claim stock/refunds, merchant tenancy and async job lifecycle. Tests that merely assert folder names would add little confidence.
- Alternatives: production writes and full test rewrites are unnecessary; passing TypeScript alone cannot prove behavior parity.

## Spec Kit availability

- Decision: deliver standalone planning artifacts under `docs/plans/nextjs-workflow-restructure/` without inventing a constitution or bootstrapping `.specify/`.
- Rationale: requested skill exists but its project setup prerequisites are absent. Before/after extension files are absent, so no hooks are registered to dispatch.
- Alternatives: installing/initializing Spec Kit changes project tooling and is outside this restructuring plan.

Research unknowns are resolved from the checked-out source and installed documentation. No user clarification is needed to define this plan. The tooling limitation is explicit and separate from implementation readiness.
