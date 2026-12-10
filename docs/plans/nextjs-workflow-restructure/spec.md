# Next.js workflow restructure specification

Status: implemented through T09; see execution.md. Date: 2026-12-11 (Asia/Rangoon).

## Objective

Organize the current Next.js application by its existing screens and workflows. Keep all current URLs, observable behavior, API contracts, permissions, storage formats, and data unchanged. Implement incrementally with a Conventional Commit and normal push for each completed task.

## Scope

- Only the active `nextjs/` application and its supporting documentation/tests.
- Screens: authentication, merchant registration/review, overview, customers/history/adjustments, point rules, rewards/stock, reward claims, ledger, daily report, balance check, systems, team access, integrations.
- Extract shared layout/UI, browser API utilities, business calculations, and server infrastructure.
- Keep current route files as entry points, including the API catch-all and queue callbacks.

## Workflows to preserve

1. Register merchant -> platform review -> approve/reject -> approved merchant signs in.
2. Platform admin selects a system; merchant remains scoped to their own system.
3. Configure draft rule -> live formula preview -> publish; configure rewards/stock -> integration setup.
4. Purchase -> synchronous award or asynchronous job -> balance lookup -> rewards -> claim -> staff fulfillment/cancellation.
5. Overview -> customer/history/adjustment, claims, or rewards; ledger/report/reconciliation support inspection.

## Acceptance criteria

- Existing root hash links, refresh, back/forward behavior, filters, pagination, dialogs, mobile navigation, and customer-history selection remain equivalent.
- Optional fields, point rounding, replay identity, stock changes, claim refunds, auth/tenant rules, error/status responses, and queue semantics remain equivalent.
- Every production import and test/script import resolves after extraction; client bundles contain no server credentials or Node-only runtime imports.
- No database/Sheets initialization, import, migration, production write, collection change, model-field change, dependency upgrade, or legacy .NET move.
- Existing unrelated untracked `docs/api/` and export scripts remain outside the commits.
- Each task is verified before its own commit/push. No force push or unrelated staging.

## Non-goals

New screen URLs, a UI redesign, new customer/profile behavior, new API routes, business-rule changes, database migration, and a .NET restructure.

## Planning workflow limitation

The requested `speckit-plan` skill is installed, but this repository has no `.specify/`, setup script, feature-spec template, or constitution. These documents adapt its research/design/contract/quickstart phases. Formal Spec Kit initialization and constitution checks have not run and are not represented as passing. No Spec Kit project scaffolding is added implicitly.
