# Universal Loyalty Engine

## Project Overview

The **Universal Loyalty Engine** is a multi-tenant, centralized platform designed to handle loyalty programs (points, tiers, rules, and rewards) for various external systems or businesses. Instead of each business building their own loyalty logic, they integrate with this engine.

The system is split into two main applications:

1. **`LoyaltySystem.Api` (The Engine)**: A .NET 10 robust backend API built using a **Vertical Slice Architecture** (`Features/`). It handles all the heavy lifting, database transactions, validation, and business rules. It exposes endpoints that external systems use to award points or claim rewards, and endpoints for administrators to configure the programs.
2. **`LoyaltySystem.App` (The Dashboard)**: A Blazor Web Application serving as the Admin Portal. It uses a sleek **DaisyUI/Tailwind CSS** interface to allow system administrators to view dashboards, create rules, monitor redemptions, and inspect point ledgers across all tenants. It relies entirely on the API via `LoyaltyApiClient.cs`.

---

## Core Business Logic & Flow

The system operates around several key entities: **Systems (Tenants)**, **Rules**, **Accounts**, **Events**, and **Redemptions**.

### 1. Multi-Tenancy (Systems)
* **Concept**: Every business using the engine is considered a `System` (e.g., "GenesisGym", "CafeRewardz").
* **Logic**: Every API call from an external client must include an `x-system-id` header. This ensures isolation; one tenant cannot accidentally interact with another tenant's users or rules.

### 2. The Rule Engine
* **Concept**: How does the system know how many points to award? Through Rules.
* **Logic**: Administrators create rules in the dashboard linking an **Event Key** (e.g., `USER_SIGNUP`, `PURCHASE_OVER_50`) to a **Calculation Type** (Fixed Point or Multiplier) and a **Value**. 
* *Example*: If `USER_SIGNUP` = Fixed (500), the system awards 500 points. If `MONEY_SPENT` = Multiplier (10), a $5 purchase awards 50 points.

### 3. Event Processing (The Core Action)
This is the heart of the engine, typically called by external applications.
* **Trigger**: An external system calls `/api/v1/events/process` stating: "User 'user-123' just triggered `USER_SIGNUP` with a value of 1".
* **Execution Flow**:
    1. The API matches the `x-system-id` and the `EventKey` against active **Rules**.
    2. If a rule is found, it calculates the points earned based on the rule's logic.
    3. It finds the `LoyaltyAccount` for that user (auto-creating one if it's their first time interacting with the system).
    4. It strictly wraps the next steps in an **Entity Framework Database Transaction** to ensure data integrity.
    5. It inserts an immutable record into the `PointLedger` detailing the exact transaction (e.g., Earned 500 points for Signup).
    6. It updates the `CurrentBalance` and `LifetimePoints` on the user's `LoyaltyAccount`.
    7. It commits the transaction and returns the new balance.

### 4. Rewards and Redemptions
* **Concept**: Users spend their earned points on rewards defined by the tenant.
* **Logic**: 
    1. A user attempts to claim a reward via `/api/v1/redemption/claim`.
    2. The engine checks if the reward exists, has `StockQuantity > 0`, and if the user has a sufficient `CurrentBalance`.
    3. If valid, it initiates a transaction:
        * Deducts the points from the user's `LoyaltyAccount`.
        * Creates a negative `PointLedger` entry as an audit trail (e.g., "-500 points for Free Coffee").
        * Creates an `AdminRedemption` record with the status `Pending`.
    4. Administrators can then log into the Blazor Dashboard, view the `Pending Redemptions` queue, and fulfill the order (changing status to `Completed` or `Rejected`).

### 5. Audit and Ledger (Traceability)
* **Concept**: Every point movement must be strictly traceable.
* **Logic**: We never simply update a user's total balance in a vacuum. Every single point gained or lost generates a permanent `PointLedger` record. This guarantees that an administrator can always calculate *why* a user has their current balance by summing up their ledger history, preventing fraud or data loss.
