# Implementation checkpoints

All checks use synthetic fixtures/local fake services. No database initializer, import, migration or production write is part of this execution.

## T01 — Compatibility baseline

- Existing hash/API/security and state baseline: [contracts/compatibility.md](contracts/compatibility.md).
- Added characterization for storage-free HTTP rejection (text/JSON errors, no-store, request size) and contact/zero-point award behavior.
- Existing concurrency, decimal, claim replay/refund, merchant tenancy and queue tests retained unchanged.
- Validation and subsequent task outcomes are recorded below at their commit checkpoints.

T01 validation: typecheck, all 15 tests, production build and unchanged route manifest passed.

## T02 — Shared/domain foundations

Moved UI primitives/forms, browser transport/types, Actor contract and canonical model/calculation. Existing persisted schema and Decimal algorithm unchanged. Shared section controls extracted; no server runtime is introduced into browser contracts.

T02 validation: typecheck, all 15 tests, production build and git diff --check passed. Route manifest unchanged.

## T03 — Authentication and merchant workflows

Extracted sign-in and session boundary without changing lifecycle; registration/review screens and canonical registration schema now have feature ownership. Merchant review mutation and tenancy behavior retained.

T03 validation: typecheck, all 15 tests, production build and git diff --check passed. Route manifest unchanged.

## T04 — Customer workflows and ledger authority

Customer rows/edit/history, account/adjustment schemas and account use cases extracted. Common ledger posting/limits moved intact to one domain module. Temporary section/loyalty re-exports keep intermediate callers working and will be removed after canonical consumers migrate.

T04 validation: typecheck, all 15 tests, production build and git diff --check passed. Route manifest unchanged.

## T05 — Point rule configuration and award

Rule editor/rows/preview, canonical rule/event schemas and award use case now live under point-rules. Preview and API still use the same domain Decimal calculation. Publishing dispatch will delegate to feature operations in T08.

T05 validation: typecheck, all 15 tests, production build and git diff --check passed. Route manifest unchanged.

## T06 — Rewards and claims

Separated catalog/stock UI and reward claim UI, request schemas and claim mutation use cases. Deterministic legacy-compatible claim IDs, credit consumption and original cost/stock restoration are copied without algorithm changes.

T06 validation: typecheck, all 15 tests, production build and git diff --check passed. Route manifest unchanged.

## T07 — Inspection, administration and integration screens

Overview and reusable ledger, systems/switcher, team access, API guide/workflow/copy/styles, daily report and balance-check views extracted by feature. Existing route files/EN-MM language query and all render/action payloads retained.

T07 validation: typecheck, all 15 tests, production build and git diff --check passed. Route manifest unchanged.

## T08 — Server boundaries and API dispatch

Storage/auth/queue/demo moved intact to server modules, HTTP route reduced to unchanged config/exports delegating to handler. Admin context/tenant enforcement remains centralized; all 16 route branches extracted verbatim in original order into feature handlers. View mappers and canonical schemas no longer require mixed runtime modules. Queue keys/identities, callbacks, adapter singleton and transaction boundaries retained.

T08 validation: typecheck, all 15 tests, production build and git diff --check passed. Route manifest unchanged.

## T09 — Final workspace coordination and canonical imports

Workspace now lives in shared/layout, with separate navigation metadata, sidebar and feature content renderer. Cross-screen state, reset triggers and effect ordering deliberately remain in the controller. Feature view types separated from HTTP transport; obsolete components/sections and lib compatibility modules removed. Existing test discovery remains flat. Final browser and dependency/preservation checks follow.

### Final verification evidence

- Browser: all 12 current hashes navigate to their expected screens using synthetic intercepted API responses. Customer history retains `#customers`; search reset and browser back/forward work. API-key masking/reveal is unchanged.
- Browser: limited-role navigation and denied hashes retain permitted-screen behavior. Mobile drawer opens/closes; formula preview stacks at 390px and sits on the right at 768/1440px with no horizontal dialog overflow.
- Browser: rule input changes show the live formula/result/example; `755 * 10 / 100` rounds down to 75. Rule save sends only event key, type and value, with the selected system header.
- Browser: EN/MM API workflow and optional mobile/email table/example, sample progression and reset work. Browser smoke checks use mocked responses, not live backend writes. Actual credential/cookie behavior is covered by source preservation and server tests rather than a production browser session.
- HTTP/domain regression suite now has 17 passing tests, including an integrated in-memory admin setup/purchase/claim/refund/report/rotation flow and permission/tenant/method rejection without mutation.
- `npm run check:boundaries` passes for 24 client entry points and domain imports. No client graph reaches server runtime, Node crypto, Google auth or Upstash clients.
- Direct comparison to pre-restructure source confirms persisted model bytes, auth/storage/queue runtime declarations and all 16 admin route branches are unchanged. URL route manifest, lockfile, SQL/.NET projects and environment configuration remain unchanged.
- No DB/Sheets initializer, import, migration, production mutation or deployment verification was performed. Existing unrelated untracked API/export files remain outside task commits.

T09 validation: typecheck, all 17 tests, production build and git diff --check passed. Route manifest unchanged.
