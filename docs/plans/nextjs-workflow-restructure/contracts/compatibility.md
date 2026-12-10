# Compatibility contracts

Baseline source is the checked-out implementation before restructuring. Capture concrete request/response fixtures in T01; this inventory does not replace the complete existing dispatcher/schema definitions.

## User-facing URLs

Retain `/`, `/register`, `/api-workflow` (including `?lang=mm`), `/api-reference`, `/openapi.json`, assets/favicon and root hash keys:

`#overview`, `#customers`, `#claims`, `#rewards`, `#rules`, `#ledger`, `#reports`, `#reconciliation`, `#systems`, `#merchants`, `#access`, `#integrations`.

Customer history remains selected through current workspace state; do not invent a new detail URL. Preserve allowed default screen, denied hash behavior, system switching, reset triggers, refresh and browser history. Preserve both language variants, API example fields/requiredness and right-side desktop formula preview/mobile stacking.

## Public integration API

| Method/path | Contract to preserve |
| --- | --- |
| POST `/api/v1/events/process` | Same event schema, credential validation, reference scopes and `{currentBalance}` response |
| POST `/api/v1/events/process/async` | Same required amount/reference rules, enqueue identity, 200/202 behavior, Location/Retry-After and returned job credentials |
| GET `/api/v1/jobs/{jobId}` | Same bearer status token, pending/succeeded/failed/unconfirmed outcomes, expiration and polling behavior |
| GET `/api/v1/accounts/lookup/{externalUserId}` | Same account projection and not-found behavior; no contact fields added |
| GET `/api/v1/rewards/active` | Same tenant filtering and response shape |
| POST `/api/v1/redemption/claim` | Same reward/reference rules, stock/point mutation and success/replay/conflict behavior |

Integration requests retain `x-system-id`/`x-api-key`. Job status uses its existing bearer token. Keep synchronous event optional fields and async-required fields distinct. Preserve `customerAmount`/legacy `eventValue` equality validation.

## Administrative API and security

- Inventory every method/path branch of the current `adminOperation` and catch-all before extraction, including systems/key rotation, accounts/history, rewards/stock, rules/publishing, claims/history/status, reports, reconciliation, ledger, merchant review and RBAC.
- Preserve all permission identifiers, role defaults, actor system scope, optional admin system selection and cross-tenant denial.
- Preserve merchant registration/auth/login/me/logout paths, browser cookie vs non-browser token behavior, bootstrap path and origin validation order.
- Keep JSON key normalization, 40,000-byte request limit, optional-body rules, status codes, empty responses, text-vs-JSON errors, Cache-Control and current Zod error mapping.
- Preserve one transactional snapshot per current mutation and existing compare-and-set/retry behavior. Do not split approval, claim, cancellation or repair into separate writes.

## Queue callbacks

Keep `/api/queue/purchases` and `/api/queue/purchases/failed`, signature verification, secret ownership, callback validation and status reconciliation unchanged. Retain route runtime/config exports and queue origin settings.

Preserve job identity hashing of system/event/reference, amount-alias normalization and stable payload-key ordering, Redis key prefixes, Sheets-ID-derived queue name, seven-day job lifetime and status-token representation. Preserve storage singletons and module serialization queues. The demo file currently resolves from process working directory; relocating its source must not relocate its data.

## Internal module contracts

- Client screens consume browser-safe types/API utilities and pure calculations; no runtime dependency on auth secrets, storage, queue clients or Node crypto.
- Domain calculation/model/ledger never import UI or HTTP infrastructure.
- Feature server operations receive the same validated context and state; dispatch/context extraction must preserve rejection order and status.
- Temporary re-exports may preserve intermediate imports but are removed after all application/tests/scripts consumers migrate.
- Avoid changing DOM order, styles, focus ownership, form payloads or effect lifecycle during file extraction.
