## **1. Core Architectural Workflow**

The system is divided into two primary applications that interact through a standardized API layer.

### **A. Configuration Phase (Admin)**

1. **System Onboarding**: The Admin creates a new tenant (e.g., "GenesisGym") in the `LoyaltySystems` table, generating a unique `ApiKey`.
2. **Rule Definition**: Rules are mapped to `EventKeys` (e.g., `PURCHASE`, `SIGNUP`).
* **Ratio Rules**: Define multipliers (e.g., 1000 MMK = 1 Point).
* **Flat Rules**: Define fixed awards (e.g., Signup = 100 Points).


3. **Reward Cataloging**: Admins populate the `LoyaltyRewards` table with items, their `PointCost`, and `StockQuantity`.

### **B. Transactional Phase (External Integration)**

1. **Event Trigger**: An external system (Gym/FTN) sends a `POST` request to `/api/v1/events/process`.
2. **Idempotency Verification**: The API checks the `ReferenceId` (Invoice #) against the `LoyaltyLedger` to prevent duplicate point awards.
3. **Account Creation**: If the `ExternalUserId` is new, the system auto-registers them, storing optional `Mobile` and `Email` fields.
4. **Point Issuance**: Points are calculated via the **Rule Engine** and inserted into the Ledger with a 1-year `ExpiryDate`.
5. **Atomic Update**: Using an **EF Core Transaction**, the `CurrentBalance` in `LoyaltyAccounts` is updated simultaneously with the Ledger entry.

---

## **2. Point Expiry & Redemption (FIFO Logic)**

Because points expire after one year, the system must manage point "spending" intelligently.

* **Redemption Request**: A user claims a reward via `/api/v1/redemption/claim`.
* **FIFO Deduction**: The system identifies the oldest active Ledger records (`ExpiryDate` nearest to today) and reduces their `RemainingPoints` first.
* **Balance Update**: The `CurrentBalance` is deducted, and a negative `PointDelta` entry is added to the Ledger as an audit trail.
* **Fulfillment**: The redemption is marked as `Pending` in the `LoyaltyRedemptions` table until an Admin manually fulfills it.

---

## **3. System Health & Reconciliation Workflow**

To ensure the "Source of Truth" (the Ledger) matches the user's wallet, the following processes occur:

### **A. Background Maintenance**

* **Expiry Job**: A recurring task (e.g., Hangfire) identifies records where `ExpiryDate < NOW()` and sets `IsExpired = 1`, adjusting the account balance accordingly.
* **Tier Recalculation**: The system checks `LifetimePoints` to promote users to Silver or Gold tiers.

### **B. Integrity Auditing**

Using the `sp_ReconcileLoyaltyBalances` Stored Procedure, the Admin can perform a full system audit.

* **Recalculation**: $\sum(PointDelta)$ from the Ledger must equal the `CurrentBalance` in the Account table.
* **Discrepancy Reporting**: Any mismatches are flagged in the Blazor Dashboard for manual or auto-repair.

---

## **4. Technical Summary Table**

| Feature | Implementation Detail | Senior Benefit |
| --- | --- | --- |
| **Multi-Tenancy** | `SystemId` isolation in every table. | One engine serves multiple business units. |
| **Idempotency** | Unique Constraint on `ReferenceId` + `EventKey`. | Prevents financial loss from network retries. |
| **Audit Trail** | Immutable `LoyaltyLedger` for all movements. | Guaranteed traceability for customer support. |
| **Flexibility** | `Mobile`/`Email` are nullable/optional. | Easy onboarding for different types of clients. |
