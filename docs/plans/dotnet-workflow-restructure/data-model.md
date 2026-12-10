# Frozen .NET persistence and workflow model

This is a preservation inventory, not a migration. `LoyaltySystem.Database/AppDbContextModels` and provider/SQL files remain canonical and unchanged. N01 captures entity/mapping metadata; preserve every property, nullable/default behavior, relationship, index, conversion and table/column name, not merely the fields summarized here.

| Entity | Relationship / workflow to preserve |
| --- | --- |
| LoyaltySystem | Tenant/system identifier, display/configuration and integration credentials |
| LoyaltyAccount | System + external customer identity, contact/tier, current/lifetime balance, timestamps |
| LoyaltyRule | System/event calculation configuration, active/status/publishing behavior |
| LoyaltyReward | System reward catalog, cost, stock and activation |
| LoyaltyLedger | Account delta/event/reference, remaining credits, expiry/history |
| LoyaltyRedemption | Account/reward, current claim status, handler/time/reason/notes; original debit remains the refund authority |
| RewardStockAdjustment | Reward quantity change, reason, actor and timestamps |
| AdminUser | Identity, password hash, role and active state |
| AdminRbac types | Roles/permissions/grants and last active permission-manager invariant |

## Transitions and atomicity

- Rules: preserve existing create/update/publish/archive semantics, including status normalization and sibling publishing behavior; do not add new restrictions during extraction.
- Award: same input validation/reference lookup, rule matching/calculation and account/ledger changes within the existing transaction.
- Claim: same deterministic reference identity, replay/conflict outcome, stock/point deduction and remaining-credit handling.
- Management: current pending -> fulfilled/cancelled validation; cancellation restores original debit and stock and writes refund/status together even if current reward price differs.
- Manual adjustment/stock/reconciliation: preserve current calculations, thresholds, system precedence, persistence timing and check-vs-repair behavior.
- RBAC: lock first, then ensure an active manager remains, then save/commit using current provider-specific isolation.

## Protected storage and configuration

Do not modify EF mappings, SQL/migration/setup files, Turso provider implementation, configured MySQL/Turso data, local demo `data/loyalty.db`, data-protection keys, connection strings, seed defaults or configuration loading. Moving source does not authorize moving/deleting data or key directories.

Disposable test stores may be initialized with existing schema solely to validate behavior, with explicit test-only paths/names/connections and cleanup. No schema initialization or data access was performed for this planning delivery.
