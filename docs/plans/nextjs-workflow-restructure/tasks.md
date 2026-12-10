# Ordered implementation tasks and commit checkpoints

These tasks are planned, not executed. Complete sequentially to avoid conflicting edits to workspace/dispatch. Each row is one reviewable task and one Conventional Commit followed by a normal push after checks. If a row becomes too large, split it into smaller independently verified feature commits of the same type/scope.

| ID | Task and completion evidence | Commit message |
| --- | --- | --- |
| T01 | Record all hash routes, dispatch branches, screen-state and API/security/state baselines. Add focused behavior checks only for gaps in existing coverage; keep existing test assertions. Run baseline typecheck/tests/build. | `test(nextjs): capture workflow compatibility baselines` |
| T02 | Extract shared browser HTTP/formatting/types, generic form/table/dialog/UI and pure model/calculation. Update direct consumers; preserve exported values and schema serialization. Confirm no Node-only client imports and preview parity. | `refactor(nextjs): extract shared UI and domain foundations` |
| T03 | Extract sign-in/session UI, registration and merchant-review screens/operations with server-only ownership explicit. Preserve cookie/token handling, approval transaction and tenant permission semantics. Existing merchant tests and browser mocks pass. | `refactor(auth): organize authentication and merchant workflows` |
| T04 | Extract customers list/editor/history/adjustment screen pieces and customer schemas/use cases. Extract common ledger invariant helpers before separating other point mutations; preserve IDs, contacts, lifetime/current balances and history. | `refactor(customers): group customer workflows by feature` |
| T05 | Extract rule screen/editor/preview/schema/operations. Share unchanged Decimal calculation and preserve right-side desktop preview, mobile stack, published rule replacement and request payload. | `refactor(rules): group point rule configuration and preview` |
| T06 | Extract rewards/catalog/stock and reward-claims screens/schemas/operations. Preserve stock reservations, original claim cost, deterministic replay IDs and cancellation refunds. Existing concurrency/replay tests pass. | `refactor(rewards): organize catalog and claim workflows` |
| T07 | Extract overview, ledger presentation, daily report, balance-check, systems, team access and integration documentation. Move workflow copy/styles with their UI while keeping app entry URLs. Preserve navigation links, permissions, key masking and EN/MM behavior. | `refactor(workspace): group reporting and administration screens` |
| T08 | Move storage/auth/queue/demo infrastructure into server ownership; split admin dispatcher/views into feature operations plus shared authorization/HTTP context. Thin existing API entry points without route/export/validation-order changes. Keep async callbacks, serialization and transaction boundaries. | `refactor(server): isolate infrastructure and API dispatch` |
| T09 | Reduce workspace to shell/navigation/orchestration; finish feature-specific data/state ownership without changing reset/effect behavior. Update all test/script/docs imports, remove obsolete compatibility shims and empty legacy folders, document final dependency rules. Full verification matrix passes. | `refactor(nextjs): finalize workflow structure and compatibility checks` |

## Task rules

- Carry working imports at every checkpoint. If a temporary re-export is needed, record its consumers and remove it by T09.
- `features/*/server` owns privileged feature operations; `server/` owns common infrastructure. Never move server runtime into browser feature exports.
- Database/data, public URLs, .NET projects and unrelated files are outside every task.
- Inspect status/diffs before staging and after pushing. No bulk `git add .`, force push, dependency upgrade or environment edit.
- Per-task checks and runtime effects are recorded in commit descriptions or the task completion report. A task is not done solely because files moved.
- Do not deploy/run production mutations to demonstrate this restructuring. A source push may trigger existing hosting automation; confirm deployment separately if requested.

## Definition of done

All T01-T09 tasks verified and pushed; features can be found by screen/workflow; shared ownership is explicit; URLs/API/model/queue contracts match the baseline; no server dependency leaks or circular runtime ownership; unrelated local files remain untouched; final report lists commit IDs, checks performed and any remaining limitations.
