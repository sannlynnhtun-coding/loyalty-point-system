# **Project Requirement Document: Universal Loyalty Engine (ULE)**

## **1. Executive Summary**

The **Universal Loyalty Engine (ULE)** is a multi-tenant, centralized platform designed to handle loyalty programs (points, tiers, rules, and rewards) for various external systems. It allows external businesses like **Genesis Gym** or **Find The Nurse (FTN)** to integrate loyalty logic into their apps via a standardized API without building the infrastructure from scratch.

### **Core Stack**

* **Backend:** .NET 8 Web API (Vertical Slice Architecture).
* **Admin Dashboard:** Blazor Web App (DaisyUI/Tailwind CSS).
* **Database:** SQL Server (Database First).

---

## **2. System Entities & Database Schema**

### **2.1 Core Entities**

* **Systems (Tenants):** Distinct businesses using the engine.
* **LoyaltyAccounts:** User wallets tied to a specific system.
* **LoyaltyRules:** Logic determining how points are calculated (Ratio or Flat).
* **LoyaltyLedger:** The immutable source of truth for all point movements.
* **LoyaltyRewards:** Catalog of items users can claim.
* **LoyaltyRedemptions:** Records of users spending points for rewards.

### **2.2 Database Schema**

```sql
-- 1. Tenants
CREATE TABLE LoyaltySystems (
    SystemId NVARCHAR(50) PRIMARY KEY,
    DisplayName NVARCHAR(100) NOT NULL,
    ApiKey UNIQUEIDENTIFIER DEFAULT NEWID(),
    CreatedAt DATETIME2 DEFAULT GETDATE()
);

-- 2. User Wallets
CREATE TABLE LoyaltyAccounts (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    SystemId NVARCHAR(50) REFERENCES LoyaltySystems(SystemId),
    ExternalUserId NVARCHAR(100) NOT NULL,
    Mobile NVARCHAR(20) NULL,
    Email NVARCHAR(150) NULL,
    CurrentBalance INT DEFAULT 0,
    LifetimePoints INT DEFAULT 0,
    Tier NVARCHAR(20) DEFAULT 'Bronze',
    UpdatedAt DATETIME2 DEFAULT GETDATE(),
    CONSTRAINT UQ_UserPerSystem UNIQUE (SystemId, ExternalUserId)
);

-- 3. Audit Trail & FIFO Tracking
CREATE TABLE LoyaltyLedger (
    Id BIGINT IDENTITY PRIMARY KEY,
    AccountId UNIQUEIDENTIFIER REFERENCES LoyaltyAccounts(Id),
    PointDelta INT NOT NULL, -- Positive for earning, Negative for spending
    EventKey NVARCHAR(50) NOT NULL,
    ReferenceId NVARCHAR(100), -- For Idempotency
    Description NVARCHAR(255),
    ExpiryDate DATETIME2 NULL, -- 1-year expiry logic
    RemainingPoints INT DEFAULT 0, -- Used for FIFO deduction
    IsExpired BIT DEFAULT 0,
    CreatedAt DATETIME2 DEFAULT GETDATE(),
    CONSTRAINT UQ_Ledger_Reference UNIQUE (AccountId, EventKey, ReferenceId)
);

-- 4. Rules and Rewards
CREATE TABLE LoyaltyRules (
    Id INT IDENTITY PRIMARY KEY,
    SystemId NVARCHAR(50) REFERENCES LoyaltySystems(SystemId),
    EventKey NVARCHAR(50) NOT NULL,
    CalculationType NVARCHAR(20) NOT NULL, -- 'Ratio' or 'Flat'
    Value DECIMAL(18, 2) NOT NULL,
    IsActive BIT DEFAULT 1,
    Description NVARCHAR(500),
    CONSTRAINT UQ_SystemEvent UNIQUE (SystemId, EventKey)
);

CREATE TABLE LoyaltyRewards (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    SystemId NVARCHAR(50) REFERENCES LoyaltySystems(SystemId),
    Name NVARCHAR(100) NOT NULL,
    Description NVARCHAR(MAX),
    PointCost INT NOT NULL,
    StockQuantity INT DEFAULT 0,
    IsActive BIT DEFAULT 1
);

CREATE TABLE LoyaltyRedemptions (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    AccountId UNIQUEIDENTIFIER REFERENCES LoyaltyAccounts(Id),
    RewardId UNIQUEIDENTIFIER REFERENCES LoyaltyRewards(Id),
    Status NVARCHAR(20) DEFAULT 'Pending', -- 'Pending', 'Completed', 'Rejected'
    RedeemedAt DATETIME2 DEFAULT GETDATE()
);

```

---

## **3. Business Logic Requirements**

### **3.1 Point Earning (The "Earn" Flow)**

* **Rule Engine:** Points must be calculated based on the `CalculationType`.
* **Ratio:** Award points per unit of value (e.g., 1000 MMK = 1 Point).
* **Flat:** Award a fixed amount (e.g., Signup = 100 Points).


* **Idempotency:** Every request must provide a `referenceId` (e.g., Invoice #). The system must block duplicate processing for the same reference to prevent double-awarding.
* **Auto-Registration:** If an `externalUserId` does not exist, the system must automatically create an account using provided mobile/email data.
* **Expiry:** Points earned must have an `ExpiryDate` exactly 1 year from the creation date.

### **3.2 Point Redemption (The "Burn" Flow)**

* **FIFO Deduction:** Points must be deducted in chronological order of their `ExpiryDate` (First-In, First-Out).
* **Integrity:** The system must verify that `CurrentBalance >= PointCost` and `StockQuantity > 0` before allowing a claim.
* **Atomic Transactions:** Point deduction in the Ledger and Account balance updates must happen within a single database transaction.

---

## **4. API Specifications**

### **4.1 Event Processing (Award Points)**

* **Method:** `POST`
* **Endpoint:** `/api/v1/events/process`
* **Headers:** `x-api-key`, `x-system-id`
* **Payload Example:**

```json
{
  "externalUserId": "GYM-USER-101",
  "eventKey": "MEMBERSHIP_PAYMENT",
  "referenceId": "INV-2026-001", 
  "mobile": "09123456789", 
  "email": "user@example.com",
  "metadata": { "amount": 50000 }
}

```

### **4.2 Claim Reward (Spend Points)**

* **Method:** `POST`
* **Endpoint:** `/api/v1/redemption/claim`
* **Payload Example:**

```json
{
  "externalUserId": "GYM-USER-101",
  "rewardId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "notes": "Redeeming energy drink"
}

```

---

## **5. Admin Workflow (Blazor Dashboard)**

* **Configuration:** Admin sets up `SystemId`, defines `LoyaltyRules`, and populates `LoyaltyRewards`.
* **Reconciliation:** Admin can run a reconciliation process (`sp_ReconcileLoyaltyBalances`) to ensure `LoyaltyAccounts.CurrentBalance` matches the sum of `LoyaltyLedger.PointDelta`.
* **Fulfillment:** Admin reviews `Pending Redemptions`, fulfills the physical reward, and marks the status as `Completed`.

---

## **6. Technical Summary for AI Agent**

| Component | Logic Implementation |
| --- | --- |
| **Validator** | Validates `x-system-id` and `eventKey` exist in DB. |
| **Rule Engine** | Implements Ratio/Flat logic using `LoyaltyRules`. |
| **FIFO Manager** | Selects `LoyaltyLedger` entries where `RemainingPoints > 0` ordered by `ExpiryDate`. |
| **Audit Trail** | Guarantees every balance change has a corresponding Ledger entry. |

### Agent Implementation Note

- All AI agents must treat `x-system-id` as the primary and default tenant input.
- Do not replace header-based tenant context with `systemId` query/body fields unless a specific endpoint contract explicitly requires query/body usage.
- When both are present, header-based tenant resolution is the intended convention.
