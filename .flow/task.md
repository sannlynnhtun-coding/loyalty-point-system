## **Project Documentation: Universal Loyalty Engine (ULE)**

This document outlines a standardized, headless loyalty system designed to serve multiple business domains (e.g., **Genesis Gym**, **Find The Nurse**) through a central .NET 8 API and a Blazor Server Admin Dashboard.

---

## **1. Architectural Overview**

The system follows a **Modular Monolith** approach with **Vertical Slice Architecture** principles. It is decoupled from the "Source System" (the Gym or Job Portal) to ensure high reusability.

* **Backend:** ASP.NET Core API (.NET 8).
* **Admin Portal:** Blazor Server + Tailwind CSS + DaisyUI.
* **Database:** SQL Server (Relational & Ledger-based).
* **Communication:** RESTful JSON API.

---

## **2. Database Schema (The General Design)**

The schema is designed to be **Source Agnostic**. It uses an `EventKey` to determine how many points to award.

### **Core Tables**

* **`LoyaltyAccounts`**: Stores user balances per system.
* `Id` (GUID), `ExternalUserId` (String), `SourceSystem` (e.g., 'GYM'), `CurrentBalance` (Int).


* **`LoyaltyRules`**: Defines the "Math" for the system.
* `EventKey` (e.g., 'PURCHASE', 'SIGNUP'), `CalculationType` ('Ratio' or 'Flat'), `Value` (1000 or 50).


* **`LoyaltyLedger`**: The immutable history of all point movements.
* `PointDelta` (+/-), `EventKey`, `ReferenceId` (Invoice/Activity ID).


* **`LoyaltyRewards`**: The catalog of gifts.
* `Name`, `PointCost`, `ImageURL`, `SourceSystem`.


* **`LoyaltyRedemptions`**: Tracks gift claims.
* `Status` ('Pending', 'Fulfilled', 'Cancelled').



---

## **3. Business Flow (The "Event-Action" Pattern)**

Instead of hardcoded logic, the system uses an **Event Processing Flow**.

### **Step 1: Event Trigger**

An external system (e.g., Genesis Gym) sends a JSON event to the API.

> **User Story:** A member pays 5,000 MMK at the gym. The Gym POS sends a `PURCHASE` event.

### **Step 2: Rule Evaluation**

The Engine looks up the rule for `PURCHASE` in the `SourceSystem = 'GYM'`.

* **Rule Found:** `CalculationType: Ratio`, `Value: 1000`.
* **Math:** $5,000 / 1000 = 5$ points.

### **Step 3: Atomic Transaction**

The system performs three actions in a single SQL transaction:

1. Creates a **Ledger Entry** (+5 points).
2. Updates the **Account Balance** (Current + 5).
3. Returns a `200 OK` with the new balance.

---

## **4. API Specification (.NET 8)**

### **A. Core Logic (Transactional)**

| Endpoint | Method | Body Parameters | Description |
| --- | --- | --- | --- |
| `/api/v1/events/process` | `POST` | `ExternalUserId`, `EventKey`, `Metadata` | Processes any event (Purchase, Check-in, etc.) |
| `/api/v1/redemption/claim` | `POST` | `ExternalUserId`, `RewardId` | Deducts points and creates a gift order. |

### **B. Data Retrieval (Query)**

| Endpoint | Method | Description |
| --- | --- | --- |
| `/api/v1/accounts/{system}/{userId}` | `GET` | Returns current balance and tier. |
| `/api/v1/accounts/{id}/history` | `GET` | Returns the full Ledger history for a user. |
| `/api/v1/rewards/{system}` | `GET` | Returns available gifts for that specific system. |

---

## **5. Admin Dashboard (Blazor + DaisyUI)**

The Admin portal is used by staff to manage rules and fulfill gifts.

### **Features**

* **Rule Engine Dashboard:** Change the 1,000 MMK ratio or add new event points without touching code.
* **Redemption Center:** A list of "Pending" gifts. Staff can click "Mark as Fulfilled" once the user receives their item.
* **Audit Viewer:** Search any user by `ExternalUserId` to see their full transaction history.

### **DaisyUI Components Used**

* **Theme:** `Corporate` or `Business`.
* **Table:** For Ledger and Redemption tracking.
* **Modals:** For confirming point deductions or gift claims.
* **Stats:** To show "Total Points in Circulation" vs "Total Gifts Claimed."

---

## **6. Integration Example (Gym Case)**

To integrate this into your **Genesis Gym Management System**:

1. **On Payment Success:** Call `POST /events/process` with `{ "eventKey": "PAYMENT", "metadata": { "amount": 50000 } }`.
2. **On App Open:** Call `GET /accounts/GYM/{userId}` to display points.
3. **On Reward Click:** Call `POST /redemption/claim` with the `RewardId`.

---

To implement this as a **Senior .NET Developer**, we need a schema that is clean, normalized, and optimized for indexing. This database handles the "Source System" (like your Gym) as a tenant, ensuring the loyalty logic remains general.

### **Universal Loyalty Engine (ULE) Database**

```sql
-- =============================================
-- 1. TENANCY & CONFIGURATION
-- =============================================
CREATE TABLE [LoyaltySystems] (
    [SystemId] NVARCHAR(50) PRIMARY KEY, -- e.g., 'GenesisGym', 'FindTheNurse'
    [DisplayName] NVARCHAR(100) NOT NULL,
    [ApiKey] UNIQUEIDENTIFIER DEFAULT NEWID(), -- For external API Auth
    [CreatedAt] DATETIME2 DEFAULT GETDATE()
);

CREATE TABLE [LoyaltyRules] (
    [Id] INT PRIMARY KEY IDENTITY(1,1),
    [SystemId] NVARCHAR(50) FOREIGN KEY REFERENCES [LoyaltySystems]([SystemId]),
    [EventKey] NVARCHAR(50) NOT NULL,    -- e.g., 'PURCHASE', 'CHECKIN', 'SIGNUP'
    [CalculationType] NVARCHAR(20) NOT NULL, -- 'Ratio' (1000:1) or 'Flat' (Fixed points)
    [Value] DECIMAL(18,2) NOT NULL,       -- 1000.00 or 50.00
    [IsActive] BIT DEFAULT 1,
    CONSTRAINT UQ_SystemEvent UNIQUE([SystemId], [EventKey])
);

-- =============================================
-- 2. USER ACCOUNTS (THE WALLET)
-- =============================================
CREATE TABLE [LoyaltyAccounts] (
    [Id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [SystemId] NVARCHAR(50) FOREIGN KEY REFERENCES [LoyaltySystems]([SystemId]),
    [ExternalUserId] NVARCHAR(100) NOT NULL, -- The ID from your Gym/Nurse DB
    [CurrentBalance] INT DEFAULT 0,
    [LifetimePoints] INT DEFAULT 0,
    [Tier] NVARCHAR(20) DEFAULT 'Bronze',
    [UpdatedAt] DATETIME2 DEFAULT GETDATE(),
    CONSTRAINT UQ_UserPerSystem UNIQUE([SystemId], [ExternalUserId])
);

-- =============================================
-- 3. THE LEDGER (AUDIT TRAIL)
-- =============================================
CREATE TABLE [LoyaltyLedger] (
    [Id] BIGINT PRIMARY KEY IDENTITY(1,1),
    [AccountId] UNIQUEIDENTIFIER FOREIGN KEY REFERENCES [LoyaltyAccounts]([Id]),
    [PointDelta] INT NOT NULL,              -- Positive (Earn), Negative (Redeem)
    [EventKey] NVARCHAR(50) NOT NULL,       -- Matches LoyaltyRules.EventKey
    [ReferenceId] NVARCHAR(100),            -- Invoice # or Activity ID
    [Description] NVARCHAR(255),
    [CreatedAt] DATETIME2 DEFAULT GETDATE(),
    INDEX IX_Ledger_Account (AccountId)
);

-- =============================================
-- 4. REWARDS & REDEMPTION (THE GIFT SHOP)
-- =============================================
CREATE TABLE [LoyaltyRewards] (
    [Id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [SystemId] NVARCHAR(50) FOREIGN KEY REFERENCES [LoyaltySystems]([SystemId]),
    [Name] NVARCHAR(100) NOT NULL,
    [Description] NVARCHAR(MAX),
    [PointCost] INT NOT NULL,
    [StockQuantity] INT DEFAULT 0,
    [IsActive] BIT DEFAULT 1
);

CREATE TABLE [LoyaltyRedemptions] (
    [Id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [AccountId] UNIQUEIDENTIFIER FOREIGN KEY REFERENCES [LoyaltyAccounts]([Id]),
    [RewardId] UNIQUEIDENTIFIER FOREIGN KEY REFERENCES [LoyaltyRewards]([Id]),
    [Status] NVARCHAR(20) DEFAULT 'Pending', -- 'Pending', 'Fulfilled', 'Cancelled'
    [RedeemedAt] DATETIME2 DEFAULT GETDATE()
);

```

---

### **Explanation of Key Logic**

#### **1. The Rule Engine (General Logic)**

Your requirement of **1,000 MMK = 1 Point** is stored in `LoyaltyRules`:

* `EventKey`: 'PURCHASE'
* `CalculationType`: 'Ratio'
* `Value`: 1000.00

If you want to give **50 points for a new user** in FTN:

* `EventKey`: 'SIGNUP'
* `CalculationType`: 'Flat'
* `Value`: 50.00

#### **2. Atomic Point Earn Query**

This is how your Backend API should handle an incoming event to ensure data integrity:

```sql
-- Scenario: Gym Member (USER_A) pays 5,000 MMK
BEGIN TRANSACTION;
    DECLARE @Points INT, @AccId UNIQUEIDENTIFIER;

    -- 1. Get Account
    SELECT @AccId = Id FROM LoyaltyAccounts WHERE ExternalUserId = 'USER_A' AND SystemId = 'GenesisGym';

    -- 2. Calculate Points via Rule
    SELECT @Points = FLOOR(5000 / [Value]) 
    FROM LoyaltyRules WHERE EventKey = 'PURCHASE' AND SystemId = 'GenesisGym';

    -- 3. Log to Ledger
    INSERT INTO LoyaltyLedger (AccountId, PointDelta, EventKey, ReferenceId, Description)
    VALUES (@AccId, @Points, 'PURCHASE', 'INV-101', 'Payment for Membership');

    -- 4. Update Wallet
    UPDATE LoyaltyAccounts 
    SET CurrentBalance = CurrentBalance + @Points, 
        LifetimePoints = LifetimePoints + @Points 
    WHERE Id = @AccId;
COMMIT;

```

---

### **Integration Scenarios (User Stories)**

1. **Gym Payment:** User pays 2,500 MMK. The API finds the "Ratio" rule (1000). $2500 / 1000 = 2.5$. The system uses `FLOOR` to award **2 Points**.
2. **Referral Bonus:** A user refers a friend to "Find The Nurse." The system finds the "Flat" rule for `REFERRAL` and awards **100 Points** instantly.
3. **Gift Claim:** A user has 600 points. They select a "Gym Towel" (cost 500). The system checks balance, inserts a `-500` Ledger entry, and creates a `Pending` redemption for the admin to see in the Blazor dashboard.

---

To give you a senior-level perspective on how this **Universal Loyalty Engine (ULE)** handles data in the real world, let's look at three distinct business scenarios running on the same database.

---

## 1. Data Setup (The Rules)

First, we populate our `LoyaltyRules` and `LoyaltyRewards`. This defines the "math" for each system.

| SystemId | EventKey | CalculationType | Value | Description |
| --- | --- | --- | --- | --- |
| **GenesisGym** | `PURCHASE` | `Ratio` | **1000** | 1 Point per 1000 MMK |
| **GenesisGym** | `CHECKIN` | `Flat` | **5** | 5 Points for daily visit |
| **FindTheNurse** | `SIGNUP` | `Flat` | **100** | Welcome points for nurses |

---

## 2. Real-World Scenarios

### **Scenario A: The Gym Purchase (Ratio Rule)**

* **User:** `User_001` (Sann Lynn Htun)
* **Action:** Buys a gym membership for **45,000 MMK**.
* **Processing:** The API receives the event, finds the `Ratio` rule of `1000`.
* **Calculation:** $45,000 / 1000 = 45$ points.
* **Result:** * `LoyaltyLedger` gets a row: `+45 points`.
* `LoyaltyAccounts` balance becomes `45`.



### **Scenario B: The "Power User" (Multiple Events)**

* **Action:** The same user checks into the gym.
* **Processing:** The system finds the `Flat` rule for `CHECKIN`.
* **Result:** * `LoyaltyLedger` gets a row: `+5 points`.
* `LoyaltyAccounts` balance becomes `50` ($45 + 5$).



### **Scenario C: Gift Redemption (The "Burn" Flow)**

* **User Balance:** 50 Points.
* **Action:** User wants a **"Genesis Energy Drink"** (Cost: 40 Points).
* **Processing:** 1.  Check: Is `50 >= 40`? Yes.
2.  `LoyaltyLedger` entry: `-40 points`.
3.  `LoyaltyRedemptions` entry: `Status = 'Pending'`.
4.  `LoyaltyAccounts` balance becomes `10` ($50 - 40$).

---

## 3. Data Visualization (The Admin View)

In your **Blazor Server** dashboard, a staff member would see the following aggregated data:

### **Member Activity Statement**

| Date | Event | Change | Reference | Current Balance |
| --- | --- | --- | --- | --- |
| 2026-02-26 09:00 | `PURCHASE` | +45 | `INV-2026-001` | 45 |
| 2026-02-26 10:00 | `CHECKIN` | +5 | `LOC-01` | 50 |
| 2026-02-26 10:30 | `REDEEM` | -40 | `RED-992` | 10 |

---

## 4. Why this handles "Real World" problems:

1. **Rounding Integrity:** Since we use `FLOOR` in our SQL/C# logic, a purchase of **1,900 MMK** only grants **1 Point** (based on the 1000:1 rule). This prevents "point inflation" where users get more value than intended.
2. **Concurrency Safety:** By using `UPDATE LoyaltyAccounts SET Balance = Balance + @NewPoints`, we avoid "Lost Updates" that happen if two transactions hit the same account at the exact same millisecond.
3. **Traceability:** If Sann Lynn Htun asks why his balance is only 10, the staff can show him the Ledger. The Ledger is the **Source of Truth**.
4. **Multi-Domain:** Notice how **FindTheNurse** can use the exact same logic for `SIGNUP` events without modifying a single line of database schema.

---

To make your development process faster, here is a comprehensive T-SQL script. This script populates the **Universal Loyalty Engine (ULE)** with realistic configuration rules, a sample user, and a full transaction history (Earn, Spend, and Redeem) to test your logic.

### **1. Seed Setup: Systems and Rules**

First, we define the "Source Systems" and the logic for the **1000 MMK = 1 Point** rule.

```sql
-- 1. Setup Source Systems
INSERT INTO [LoyaltySystems] ([SystemId], [DisplayName])
VALUES 
('GenesisGym', 'Genesis Gym Management'),
('FTN', 'Find The Nurse Portal');

-- 2. Setup General Rules
INSERT INTO [LoyaltyRules] ([SystemId], [EventKey], [CalculationType], [Value], [Description])
VALUES 
-- Gym Rules
('GenesisGym', 'PURCHASE', 'Ratio', 1000.00, '1 Point per 1000 MMK spent'),
('GenesisGym', 'CHECKIN',  'Flat',  5.00,    'Daily gym attendance bonus'),
-- Find The Nurse Rules
('FTN', 'SIGNUP',   'Flat',  100.00,  'Welcome points for new nurses'),
('FTN', 'REFERRAL', 'Flat',  200.00,  'Points for referring another nurse');

-- 3. Setup Reward Catalog (The Gift Shop)
INSERT INTO [LoyaltyRewards] ([Id], [SystemId], [Name], [PointCost], [StockQuantity])
VALUES 
(NEWID(), 'GenesisGym', 'Energy Drink', 40, 100),
(NEWID(), 'GenesisGym', 'Genesis T-Shirt', 500, 20),
(NEWID(), 'FTN', 'Premium CV Template', 150, 999);

```

---

### **2. Seed Data: User Account & Activity**

We will now create a sample account for you and simulate a "Real World" flow: Buying a membership, checking in, and then redeeming a gift.

```sql
-- 4. Create Member Account (Link to your Gym User ID)
DECLARE @MemberId UNIQUEIDENTIFIER = NEWID();
INSERT INTO [LoyaltyAccounts] ([Id], [SystemId], [ExternalUserId], [CurrentBalance], [LifetimePoints], [Tier])
VALUES (@MemberId, 'GenesisGym', 'SannLynnHtun_001', 0, 0, 'Bronze');

-- 5. SCENARIO 1: Member pays 50,000 MMK for 1 month
DECLARE @PointsEarned INT = FLOOR(50000 / 1000); -- 50 Points

INSERT INTO [LoyaltyLedger] ([AccountId], [PointDelta], [EventKey], [ReferenceId], [Description])
VALUES (@MemberId, @PointsEarned, 'PURCHASE', 'INV-2026-001', 'Monthly Membership Fee');

UPDATE [LoyaltyAccounts] 
SET CurrentBalance = CurrentBalance + @PointsEarned, 
    LifetimePoints = LifetimePoints + @PointsEarned 
WHERE Id = @MemberId;

-- 6. SCENARIO 2: Member Checks in for 2 days
INSERT INTO [LoyaltyLedger] ([AccountId], [PointDelta], [EventKey], [Description])
VALUES 
(@MemberId, 5, 'CHECKIN', 'Day 1 Attendance'),
(@MemberId, 5, 'CHECKIN', 'Day 2 Attendance');

UPDATE [LoyaltyAccounts] 
SET CurrentBalance = CurrentBalance + 10, 
    LifetimePoints = LifetimePoints + 10 
WHERE Id = @MemberId;

-- 7. SCENARIO 3: Member redeems an Energy Drink (Cost: 40)
DECLARE @DrinkId UNIQUEIDENTIFIER = (SELECT TOP 1 Id FROM LoyaltyRewards WHERE Name = 'Energy Drink');

INSERT INTO [LoyaltyLedger] ([AccountId], [PointDelta], [EventKey], [Description])
VALUES (@MemberId, -40, 'REDEEM', 'Exchanged points for Energy Drink');

INSERT INTO [LoyaltyRedemptions] ([AccountId], [RewardId], [Status])
VALUES (@MemberId, @DrinkId, 'Pending');

UPDATE [LoyaltyAccounts] 
SET CurrentBalance = CurrentBalance - 40 
WHERE Id = @MemberId;

```

---

### **3. Verification Queries**

Run these to visualize your data in the database.

#### **A. Member Point Statement (The Ledger View)**

```sql
SELECT 
    L.CreatedAt, 
    L.EventKey, 
    L.PointDelta as [Change], 
    L.Description,
    A.CurrentBalance as [FinalBalanceAtNow]
FROM [LoyaltyLedger] L
JOIN [LoyaltyAccounts] A ON L.AccountId = A.Id
WHERE A.ExternalUserId = 'SannLynnHtun_001'
ORDER BY L.CreatedAt DESC;

```

#### **B. Redemption Tracking (The Admin View)**

```sql
SELECT 
    A.ExternalUserId, 
    R.Name as RewardRequested, 
    RD.Status, 
    RD.RedeemedAt
FROM [LoyaltyRedemptions] RD
JOIN [LoyaltyAccounts] A ON RD.AccountId = A.Id
JOIN [LoyaltyRewards] R ON RD.RewardId = R.Id
WHERE RD.Status = 'Pending';

```

### **Next Steps for your .NET 8 Project**

* **API:** Implement the `POST /api/v1/events/process` endpoint to dynamically calculate points using the `LoyaltyRules` table.
* **Blazor:** Use **DaisyUI** stats components to display the `CurrentBalance` and `LifetimePoints` on the member profile page.
