# Universal Loyalty Engine - Technical & Domain Context

**Purpose of this document**: Provide a comprehensive, high-level and detailed architectural overview of the `LoyaltySystem` project to rapidly onboard an AI assistant (like Gemini) for future feature development and discussions.

---

## 1. Project Objective
A centralized, multi-tenant Loyalty Engine that handles points, tiers, rules, ledgers, and rewards for multiple external businesses (Tenants). Instead of individual client applications building their own point calculation systems, they ping this engine via REST API to process events and claim rewards.

## 2. Tech Stack & Architecture
- **Backend (`LoyaltySystem.Api`)**:
  - C# .NET 10 Web API.
  - **Entity Framework Core** for ORM (Pomelo MySQL provider).
  - **Vertical Slice Architecture**: Organized entirely by domains under the `Features/` directory (e.g., `Features/EventProcessing`, `Features/Redemptions`, `Features/Admin`). There are no monolithic `Controllers` or `Services` folders. Controllers and Services are bundled tightly with their DTOs in their respective feature folders.
  - **Scalar**: Used for interactive API documentation (`/scalar/v1`).
  
- **Frontend (`LoyaltySystem.App`)**:
  - Blazor Server / Web App frontend.
  - **Tailwind CSS & DaisyUI**: Core styling framework. Responsive drawer layouts, SVG heroicons (no Bootstrap or standard emojis).
  - Acts primarily as an **Admin Dashboard** to configure tenant systems, manage rules, process pending redemptions, and view ledgers. It does *not* connect to the database directly; it relies exclusively on injected `HttpClient` wrappers (`LoyaltyApiClient.cs`) to hit the `.Api` project.

---

## 3. Domain Entities & Database
The MySQL schema revolves around these core tables (managed via EF Core):

*   **`LoyaltySystems` (Tenants)**: 
    *   Defines a tenant/business (e.g., "Genesis Gym"). Every API request must include the header `x-system-id` mapping to this entity to enforce multi-tenancy isolation.
*   **`LoyaltyAccounts`**: 
    *   Maps an `ExternalUserId` (managed by the tenant) to a current point balance and lifetime points.
*   **`LoyaltyRules`**: 
    *   Configurations set by admins defining how events generate points. 
    *   *Calculation Types*: `Fixed` (always grants X points) or `Multiplier` (Event Value * X points).
*   **`PointLedgers` (Audit Trail)**: 
    *   An immutable log of every point transaction (both positive and negative). A user's `LoyaltyAccount.CurrentBalance` is effectively the sum of their ledger. 
*   **`Rewards` & `AdminRedemptions`**: 
    *   `Rewards` represent claimable items (costs X points). 
    *   `AdminRedemptions` track user claims (Pending, Completed, Rejected).

---

## 4. Core Business Workflows

### A. Event Processing (The Point Engine)
When a tenant's system detects a user action (e.g., a $50 purchase), it calls `POST /api/v1/events/process`.
1.  **Validation**: Evaluates the `x-system-id` and incoming `EventKey` against active `LoyaltyRules`.
2.  **Calculation**: Calculates the point yield based on the rule configuration.
3.  **Transaction**: Opens an EF Core Transaction.
    *   Finds or auto-creates a `LoyaltyAccount` for the `ExternalUserId`.
    *   Inserts a new `PointLedger` row outlining the transaction.
    *   Updates the `LoyaltyAccount.CurrentBalance` and `LifetimePoints`.
4.  **Commit**: Safely commits to the database, ensuring no race conditions break point balances.

### B. Reward Redemptions
When a user attempts to spend points:
1.  Checks `Reward` existence and stock.
2.  Checks if `CurrentBalance >= Reward.PointCost`.
3.  Opens Transaction: Deducts points, generates a *negative* `PointLedger` entry, and inserts a `Pending` record into `AdminRedemptions`.
4.  Administrators use the `LoyaltySystem.App` dashboard to view these pending redemptions and manually map them to `Completed`.

---

## 5. Directory Mapping

*   `~/LoyaltySystem.Api/Features/` groups endpoints, service methods, and contracts by feature and action. Shared controller and service declarations sit at the feature level.
    *   `/Accounts` - APIs for checking user balances.
    *   `/Admin` - APIs for the Blazor Dashboard (Stats, Ledgers, Rules management).
    *   `/Events/LoyaltyEvent/ProcessEvent` - The transactional endpoint for calculating points.
    *   `/Redemptions` - Claiming rewards and updating fulfillment statuses.
    *   `/Rewards` - Fetching active catalogs.
    *   `/Systems` - Tenant CRUD.
*   `~/LoyaltySystem.App/`
    *   `/Components/Pages/` - Blazor pages grouped by workflow.
    *   `/Services/LoyaltyApiClient.cs` - All Frontend-to-Backend HTTP mappings.
