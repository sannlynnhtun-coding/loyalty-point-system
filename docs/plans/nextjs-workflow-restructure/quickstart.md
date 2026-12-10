# Validation guide

Use this guide during implementation. Planning did not execute these checks or change application code.

## Prerequisites

- Node 24.x and the project's existing installed dependencies/lockfile.
- Work in `nextjs/` for package scripts. Record current branch, HEAD and pre-existing local changes first.
- Use synthetic fixtures/in-memory stores for business/API checks. Do not use production credentials, production Sheets or real queue delivery for verification.
- Never run `sheets:init`, `sheets:import`, migration/export/apply commands, reconciliation repair against real data, or live merchant/award/claim mutations.

## Baseline and repeated checks

```powershell
Set-Location D:\slh\proj\loyalty-point-system\nextjs
npm run typecheck
npm test
npm run build
git diff --check
```

Run baseline checks before the first extraction. Run typecheck after each move; run tests/build at each task completion where imports, runtime boundaries or behavior can be affected. Existing tests must retain their assertions and pass against canonical destinations. Do not claim a skipped or failed check passed.

The current `npm test` script discovers `tests/*.test.ts` only. Keep tests at that discovery level; do not move them into nested feature directories and silently stop running them. Existing queue tests use a local fake service and temporary demo data; retain their isolation/cleanup behavior. Test fixture writes must never target an existing user demo file or real backend.

## Browser verification

Start the built app using `npm run start` after a successful build. Use browser-intercepted synthetic API responses for screen smoke checks, ensuring writes cannot reach a real backend. Browser mocks verify UI only; domain/HTTP contract tests verify server behavior separately.

1. Sign in/out, expired-session handling, allowed default screen and denied screen for representative roles.
2. Open each hash from [the contract](contracts/compatibility.md); refresh, back/forward and switch system. Check search, pagination, filters and stale-request cancellation.
3. Register/review screens render the same pending/approved/rejected states; mock actions send unchanged payloads.
4. Customer list -> history -> return; edit and point-adjust dialogs retain values, permissions and payloads.
5. Rule add/edit/publish/archive flow; desktop preview right of inputs, phone preview below. Ratio 750/10 -> 75; Percentage 755*10/100 -> 75; Flat 20.9 -> 20; Ratio 0.3/0.1 -> 3. Test blank/invalid values. Preview amount is never sent as persisted rule data.
6. Rewards/stock, claim fulfill/cancel/history, reports, ledger, balance-check, systems and team access retain loading/empty/error/success behavior.
7. API workflow in EN/MM, required/optional field table, copy buttons, sample-step progression/reset and API reference remain intact.
8. Verify desktop (1440px), tablet (768px), phone (390px), modal scrolling, keyboard focus/Escape and mobile drawer.

## Server/data checks

Using synthetic state and stubbed adapters, compare pre/post route status, headers, body and state delta for success/invalid/unauthorized/forbidden/not-found/conflict requests. Exercise tenant isolation, duplicate awards, contact creation behavior, rounding, concurrent claims, cancellation refunds, merchant approval transaction, and async replay/status/failure paths. Assert no state change on rejected requests or zero-point events as in the baseline. Consult [data-model.md](data-model.md) for frozen invariants.

Inspect browser-import graphs and production build for Node/Google/Upstash runtime leakage. Confirm unchanged model schema/serialization and route manifest. Search for old paths after each move and inspect every remaining consumer; remove final compatibility shims only after callers move.

## Commit/push verification

Stage only files from the current task. Inspect `git diff --cached`, run appropriate checks, commit using [tasks.md](tasks.md), then normal push to the existing branch. Verify remote HEAD matches and inspect `git status --short`. Leave unrelated untracked API collections/export scripts untouched. If a pushed task must be undone, use a new revert commit.
