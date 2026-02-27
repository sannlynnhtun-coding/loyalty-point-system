To help you and your **Cursor Agent** visualize exactly how the data flows through the **Universal Loyalty Engine (ULE)**, here are the three core workflows represented in Mermaid diagrams.

### 1. Point Earning Workflow (The "Earn" Flow)

This flowchart shows how the Standard API handles a request from an external system, calculates points, and ensures data integrity.

```mermaid
graph TD
    A[External System: Gym/FTN] -->|POST /events/process| B{API Gateway}
    B -->|Check API Key| C[Verify SystemId]
    C -->|Valid| D{Check ReferenceId}
    D -->|Duplicate| E[Return 409 Conflict]
    D -->|New| F[Check User Account]
    F -->|Not Found| G[Auto-Create Account]
    G --> H[Rule Engine]
    F -->|Exists| H[Rule Engine]
    H -->|Calculate| I{Rule Type}
    I -->|Ratio| J[Amount / Value]
    I -->|Flat| K[Fixed Value]
    J --> L[Start DB Transaction]
    K --> L
    L --> M[Insert Ledger: ExpiryDate = 1yr]
    M --> N[Update Account: CurrentBalance]
    N --> O[Commit Transaction]
    O --> P[Return 200 OK & New Balance]

```

---

### 2. Point Redemption & FIFO Workflow (The "Burn" Flow)

This diagram illustrates the **First-In-First-Out (FIFO)** logic, ensuring the oldest points are used first before they expire.

```mermaid
graph TD
    A[User/External App] -->|POST /redemption/claim| B[Check Balance]
    B -->|Insufficient| C[Return 400 Error]
    B -->|Sufficient| D[Check Stock]
    D -->|Out of Stock| E[Return 400 Error]
    D -->|In Stock| F[Start DB Transaction]
    F --> G[Query Ledger: RemainingPoints > 0 ORDER BY ExpiryDate ASC]
    G --> H[Deduct from RemainingPoints records until PointCost met]
    H --> I[Insert Negative Ledger Entry: REDEEM]
    I --> J[Insert Redemption Table: Status=Pending]
    J --> K[Update Account: CurrentBalance]
    K --> L[Commit Transaction]
    L --> M[Return 200 OK & Success Message]

```

---

### 3. Maintenance & Reconciliation Workflow

This flow shows the background operations that keep the system healthy.

```mermaid
graph LR
    subgraph Background Jobs
    A[Hangfire Job] -->|Daily| B[Find Ledger Entries: ExpiryDate < Today]
    B --> C[Set IsExpired = 1 & RemainingPoints = 0]
    C --> D[Update Account: Deduct Expired Points]
    end

    subgraph Admin Audit
    E[Admin Dashboard] -->|Trigger sp_Reconcile| F[Compare Ledger Sum vs Account Balance]
    F --> G{Match?}
    G -->|No| H[Flag Discrepancy]
    H --> I[Admin Auto-Repair Sync]
    G -->|Yes| J[System Health: Green]
    end

```
