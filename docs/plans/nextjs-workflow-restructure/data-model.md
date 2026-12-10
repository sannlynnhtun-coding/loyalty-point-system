# Frozen data model and state transitions

This is a preservation inventory, not a proposed migration. `nextjs/lib/model.ts` remains the authoritative schema until moved intact to `domain/model.ts`. Retain every field, type, validation limit, default, nullable value, collection order and serialized name. This summary is not a replacement schema.

| Entity/collection | Identity and relationships | Preserved behavior |
| --- | --- | --- |
| systems | systemId; integration key; parent of tenant records | Existing key visibility/rotation and tenant scope |
| accounts | id; systemId + externalUserId lookup | Name/contact/tier, integer balances and timestamps unchanged |
| rules | id; systemId + eventKey | Draft -> Published -> Archived under existing operations; publish replaces active rule |
| rewards | id; systemId | Cost, stock, active status unchanged |
| ledger | id; accountId/systemId | Delta, reference/event key, remaining credits, expiry and metadata unchanged |
| claims | id; accountId/rewardId/systemId | Pending -> Fulfilled or Cancelled under current validation; preserve cost/refund and reference identity |
| stock | id; rewardId/systemId | Quantity delta, reason, handler and timestamp unchanged |
| members | id; optional systemId, role name | Password hash, active flag, merchant scoping unchanged |
| roles | name; permission names | Existing catalog and grants unchanged |
| merchantApplications | id; optional resulting systemId | Pending -> Approved/Rejected; approval creates system/member together; preserve resubmission behavior |

## Cross-entity invariants

- Account ownership/lookup remains tenant-scoped. Keep duplicate-customer behavior.
- Awards preserve integer rounding down, current/lifetime updates, ledger expiry/remaining credits, and duplicate-reference behavior.
- Zero-point events retain the existing no-change/no-new-account behavior.
- Full name/contact persistence retains current creation/fill/update distinctions; optional mobile/email remain optional.
- Claims preserve stock reservation, point deduction, replay identity (including legacy Guid byte order), terminal status validation and cancellation restoration.
- Reconciliation keeps current check/repair behavior; no repair runs against real data during restructuring.
- Async jobs retain current Redis records, tokens, TTLs, payload identity and status transitions. They are not new model collections.

## Storage invariants

Keep `Loyalty Store` tab ownership, row encoding, collection ordering, revision compare-and-set and adapter limits unchanged. Do not run Sheets initialization/import, export private data, or touch legacy SQL/Turso schemas. Validate with synthetic fixtures/in-memory adapters and schema/serialization comparison rather than live data writes.
