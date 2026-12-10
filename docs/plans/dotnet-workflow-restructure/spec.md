# .NET workflow and service restructuring specification

Status: planning only. Date: 2026-12-11 (Asia/Rangoon).
Planning baseline: `f675138` on `master`.

## Objective

Restructure the .NET application by its existing screens/workflows and split mixed service responsibilities in one implementation plan. Preserve current .NET URLs, observable behavior, HTTP contracts, permissions, persistence and configuration. Folder moves alone are not completion: the mixed `IAdminService` and `LoyaltyApiClient` must be retired after callers migrate to cohesive services/clients.

## Scope

- `LoyaltySystem.App`: Blazor feature folders, account/session/system-selection infrastructure, feature HTTP clients and thin hosting composition.
- `LoyaltySystem.Api`: feature contracts/endpoints/operations, cohesive services, DI registrations and hosting/infrastructure organization.
- Supporting .NET tests and documentation.
- Keep the existing four projects; preserve `LoyaltySystem.Database` models/mappings/provider implementations/SQL and `LoyaltySystem.Configuration` behavior.

## Workflows

1. Login -> validated session -> dashboard/system selection -> authorized screen.
2. Accounts -> list/create/edit -> history/quick lookup/manual point adjustment.
3. Rules -> create/edit -> publish/archive under current validation; rewards -> catalog/stock.
4. External purchase event -> points/account/ledger -> balance lookup -> public reward claim -> staff fulfill/cancel -> history.
5. Dashboard/ledger/reports/reconciliation inspect activity; systems/credentials, RBAC, documentation and sandbox support administration.

## Acceptance criteria

- Preserve Razor `@page` routes, route parameters/query strings, browser auth endpoints, API methods/routes and permission attributes.
- Preserve .NET behavior as it exists; do not copy Next.js behavior or add parity features implicitly.
- Feature UI and server service ownership are explicit; shared query expressions/transport are owned once. No general-purpose replacement repository or new project is required.
- Preserve EF translation, context lifetime, transaction/isolation/save ordering, cancellation, replay IDs and last-manager protection.
- Blazor clients preserve request-time token forwarding, selected-system headers, response/null/error behavior and request-local session validation.
- No changes to real database data/schema, entity mappings, SQL, provider adapters, connection settings, bootstrap credentials, packages or Next.js source.
- Each implementation task has validation evidence and its own Conventional Commit/normal push; unrelated local files stay outside commits.

## Non-goals

New page URLs/screens, a UI redesign, percentage-rule support or other business fixes, .NET/Next.js feature parity, database changes, new assemblies, framework/provider upgrades, or production rollout validation.

## Spec Kit limitation

The requested `speckit-plan` skill exists. This repo has no `.specify/`, `setup-plan.ps1`, plan template, feature specification or constitution, so its formal setup/constitution workflow cannot run. These standalone artifacts adapt its research/design/contracts/quickstart phases. No project scaffolding or constitution is invented. No extension file exists to register pre/post hooks. Implementation is not started by this planning delivery.
