# LoyaltySystem

The Next.js app in [nextjs](nextjs/README.md) includes the ReUI admin workspace, the third-party API, and Google Sheets storage. The legacy .NET instructions below cover existing installations and the migration source.

LoyaltySystem is a multi-system loyalty points platform for businesses that need to issue points, manage customer balances, offer rewards, and safely handle reward claims from an admin portal.

The product is designed for non-technical office users. The admin UI focuses on clear labels, simple workflows, confirmation steps for risky actions, and role-based access so staff can work quickly without accidentally changing critical data.

## Run the demo

Install the .NET 10 SDK, then run this from the repository root:

```sh
dotnet run --project LoyaltySystem.App
```

Open the [admin portal](http://localhost:11300) and sign in with the local demo account.

| Field | Value |
| --- | --- |
| Admin username | `loyalty_admin` |
| Admin password | `Admin@12345!` |

Choose **Demo Coffee Shop** to explore six fictional customers, recent purchases, and five rewards, including low-stock and sold-out items. Open **Reward Claims** to see pending pickups and a history of fulfilled and cancelled claims. Open a customerâ€™s **Point History** to see purchases, deductions, and a cancellation refund. Use **Sandbox** to send a purchase event for `demo-customer` with event key `PURCHASE`. [Swagger](http://localhost:11300/swagger) shows the API.

The default launch profile serves the API and portal from the same .NET process on loopback. At startup the API creates the local Turso file at `LoyaltySystem.App/data/loyalty.db` if needed. The C# startup seeder creates the demo shop, customers, rewards, and claims when there are no loyalty systems. The database file is generated locally and ignored by Git. Data persists between runs. To try an updated seed with an existing demo install, stop the app and move the local `LoyaltySystem.App/data/` folder aside before restarting. Press Ctrl+C to stop the app. The first build restores NuGet packages. The demo uses the checked-in CSS and requires no Node.js, MySQL server, or Turso Cloud account.

## Project Overview

The solution has three main projects:

- `LoyaltySystem.Api`: ASP.NET Core API for public integrations, customer/reward operations, and protected admin operations.
- `LoyaltySystem.App`: Blazor Server admin portal used by staff, managers, and admins.
- `LoyaltySystem.Database`: EF Core database models for embedded Turso and existing MySQL deployments.

Supporting folders:

- `Config`: shared environment configuration files.
- `LoyaltySystem.Database/Sql/setup` contains the schema for existing MySQL workflows.
- `LoyaltySystem.Database/Sql` contains MySQL upgrades. `LoyaltySystem.Database/Sql/sql-server` contains historical SQL Server scripts.
- `docs` contains project reference notes.
- Run `./scripts/deploy.ps1 -List` to see the IIS deployment targets.
- `LoyaltySystem.App/Components/Pages` groups Blazor pages by workflow.
- `LoyaltySystem.App/Styles`: Tailwind source CSS.
- `LoyaltySystem.App/wwwroot/app.css`: generated/minified CSS output.

## Core Concepts

`System`
: A business, branch, or external application using the loyalty platform. API integrations route data by sending `x-system-id`.

`Customer`
: A loyalty account inside one system. Customers are identified by `ExternalUserId` and can also have mobile/email contact data.

`Point Rule`
: Defines how points are earned for an event key. Rules now support `Draft`, `Published`, and `Archived`.

`Ledger`
: The point history. Every earn, redeem, refund, and manual adjustment is written as a ledger entry.

`Reward`
: An item customers can claim using points. Rewards have point cost, stock quantity, and active/inactive status.

`Reward Claim`
: A customer's reward redemption request. Claim statuses are `Pending`, `Fulfilled`, or `Cancelled`.

## Main User Roles

- `Staff`: Can view dashboards, customers, point history, claims, reports, and fulfill/cancel pending reward claims.
- `Manager`: Has Staff access plus operational actions such as manual point adjustment, reward restock, rule create/update/publish/archive, and balance repair.
- `Admin`: Has Manager access plus security/system actions such as API key rotation.

Admin APIs under `/api/v1/admin/*` require an admin token. The Blazor app manages login using a secure cookie session and forwards the admin token to the API.

## Admin Login Flow

1. User opens the admin portal.
2. If not authenticated, the app redirects to `/login`.
3. Login posts to the app endpoint `/auth/login`.
4. The app calls API endpoint `POST /api/v1/admin/auth/login`.
5. API validates the admin user and returns an admin token.
6. The app stores the session in a secure cookie.
7. Admin API calls include `x-admin-token`.

The local demo creates the account listed under [Run the demo](#run-the-demo). Configured databases require their own users and role grants.

## Admin Portal Flow

### 1. Dashboard

The dashboard gives staff a quick operational overview:

- Pending reward claims
- Issued points
- Redeemed points
- Low-stock rewards
- Shortcuts to customers, rules, claims, and point history

Goal: show office staff what needs attention without forcing them to inspect every screen.

### 2. Systems

Systems represent businesses/branches using the loyalty platform.

Flow:

1. Admin creates a system.
2. API key is generated automatically.
3. API key is masked by default in the UI.
4. Admin can copy or rotate the API key.
5. `LastApiKeyRotatedAt` is tracked for safety.

Admin-only action:

- Rotate API key.

### 3. Point Rules

Point rules control how customers earn points.

Flow:

1. Manager/Admin creates a rule as `Draft`.
2. Rule is reviewed before use.
3. Manager/Admin publishes the rule.
4. When publishing a rule for the same `SystemId + EventKey`, the old published rule is archived.
5. Public event processing uses only `Published` rules.

Calculation types:

- `Ratio`: amount-based earning.
- `Flat`: fixed points earning.

### 4. Customers

The Customers screen shows loyalty accounts with balances and contact info.

Common flow:

1. Staff searches customers by ID, mobile, or email.
2. Staff opens point history for a customer.
3. Staff checks current balance and recent activity.

### 5. Customer Quick Lookup

Quick Lookup is the counter-first workflow for busy staff.

Search options:

- `ExternalUserId`
- `Mobile`
- `Email`

The screen shows:

- Current balance
- Lifetime points
- Recent point history
- Available rewards
- Recent reward claims

Manager/Admin can also perform manual point adjustments:

- Add points
- Deduct points
- Required reason
- Deduct is blocked if balance would go below zero
- Adjustment is written to ledger using dedicated event keys

Ledger event keys:

- `MANUAL_ADD`
- `MANUAL_DEDUCT`

### 6. Rewards

Rewards are items customers exchange points for.

Flow:

1. Manager/Admin creates a reward.
2. Staff can search/filter rewards.
3. Manager/Admin can update reward details.
4. Delete action is treated as `Deactivate Reward`.
5. Inactive rewards remain searchable.
6. Manager/Admin can restock rewards with a required reason.

Reward filters:

- Active
- Inactive
- Low Stock (`<= 5`)
- Out of Stock

Restock creates a `RewardStockAdjustment` audit record.

### 7. Reward Claims

Reward Claims are the main daily work queue.

Flow:

1. Customer claims a reward through the public claim API.
2. Points are deducted and reward stock is reduced.
3. Claim is created as `Pending`.
4. Staff reviews pending claims.
5. Staff can mark claim as `Fulfilled` or `Cancelled`.

Fulfill:

- Optional staff note.
- Saves `HandledBy` and `HandledAt`.
- Completed claims cannot be changed again.

Cancel:

- Requires cancel reason.
- Refunds the original points deducted for that claim, even if the reward price changes.
- Restores reward stock.
- Saves `CancelReason`, `HandledBy`, `HandledAt`, and optional `StaffNote`.
- Cancelled claims cannot be changed again.

### 8. Point History

Point History shows customer-friendly transaction history.

It is used to answer:

- Why did the customer get points?
- Why were points deducted?
- Was a claim cancelled and refunded?
- Did a manual adjustment happen?

### 9. Balance Check / Reconciliation

Reconciliation is split into two clear steps:

1. `Check Balances`: finds mismatches between stored balances and ledger totals.
2. `Repair Balances`: updates stored balances after confirmation.

Repair is Manager/Admin only.

The UI shows affected count before repair so staff can review impact first.

### 10. Daily Reports

Daily report shows operational totals for a selected date/system:

- Issued points
- Redeemed points
- Pending claims
- Low-stock rewards

API endpoint:

```http
GET /api/v1/admin/reports/daily
```

## Public Integration Flow

Public integration APIs remain backward-compatible and do not require admin login.

External systems must send:

```http
x-system-id: your-system-id
x-api-key: your-system-api-key
```

`x-system-id` selects the tenant; `x-api-key` authenticates the caller. Both
headers are required for public integration endpoints.

### Earn Points

1. External system sends an event to `POST /api/v1/events/process`.
2. API finds or creates the customer account.
3. API checks idempotency using `EventKey + ReferenceId`.
4. API finds a `Published` point rule.
5. API calculates points.
6. API writes a ledger entry.
7. API updates customer balance.

### Claim Reward

1. External system sends claim request to `POST /api/v1/redemption/claim`.
2. API validates customer, reward, balance, and stock.
3. API deducts points using FIFO remaining points.
4. API decreases reward stock.
5. API creates a `Pending` reward claim.
6. Staff handles fulfillment/cancellation from the admin portal.

To make retries safe, send a stable, case-sensitive referenceId (up to 100 characters)
for each intentional claim by the same customer. Reuse it after a timeout or a
server error. A replay for the same reward returns the original success even if
the claim has since closed. Reusing the reference for a different reward returns
HTTP 409. Existing requests without a reference still create a new claim each time.

## Admin API Summary

Auth:

```http
POST /api/v1/admin/auth/login
POST /api/v1/admin/auth/logout
GET  /api/v1/admin/auth/me
```

Operations:

```http
GET  /api/v1/admin/customers/quick-lookup
POST /api/v1/admin/points/adjust
POST /api/v1/admin/rewards/{id}/stock-adjustments
POST /api/v1/admin/systems/{systemId}/rotate-api-key
GET  /api/v1/admin/reports/daily
POST /api/v1/admin/rules/{id}/publish
POST /api/v1/admin/reconcile/check
POST /api/v1/admin/reconcile/repair
```

Existing admin endpoints are still available, but protected by admin token enforcement.

## Database configuration

The local development demo uses embedded Turso with EF Core. The Turso EF adapter is included under `LoyaltySystem.Database/Turso` from upstream v0.8.3 because that versionâ€™s EF package is unavailable on NuGet. [Turso .NET bindings](https://github.com/tursodatabase/turso/tree/v0.8.3/bindings/dotnet)

Set `ConnectionStrings__DefaultConnection` in the API environment to use a separate Turso file. Use an absolute path, for example `Data Source=C:/data/loyalty.db;Foreign Keys=True`. The API creates the schema in an empty Turso database. Automatic demo seeding is limited to Development with no connection string. The demo does not import existing MySQL data.

For existing MySQL installations, set `Database__Provider=MySql` and supply the connection string through `ConnectionStrings__DefaultConnection`. The existing MySQL setup and upgrade scripts are under `LoyaltySystem.Database/Sql`.

For separate development hosts, start `LoyaltySystem.Api` and run the portal with `dotnet run --project LoyaltySystem.App --launch-profile external-api`. Set `ApiBaseAddress` in the portal environment if the API address differs from the value under `Config`.

## Local Development

Build the solution with `dotnet build LoyaltySystem.slnx`. To regenerate the checked-in Tailwind stylesheet, run `npm ci` and `npm run build:css`.

## AI Agent Integration Rules

- Treat system routing as header-based for all API integration work.
- Always send system context in `x-system-id`.
- Do not move `systemId` into query/body unless an endpoint explicitly requires it.
- For new endpoints, keep `x-system-id` as the default pattern to preserve multi-system isolation and consistency across clients.
- Do not change public integration routes unless backward compatibility is explicitly planned.
- Admin-only routes belong under `/api/v1/admin/*`.
- Admin API changes must enforce role checks server-side, not only hide UI buttons.

## Current Safety Defaults

- Low-stock threshold: `<= 5`.
- Admin session timeout: 8 hours.
- Reward claim statuses: `Pending`, `Fulfilled`, `Cancelled`.
- Rule statuses: `Draft`, `Published`, `Archived`.
- Public integration APIs keep existing behavior and route contracts.


## Dynamic admin RBAC

The Blazor admin application keeps cookie authentication and applies permission policies adapted from the MVC reference project. The API issues HS256 JWTs and accepts `Authorization: Bearer <token>` (`x-admin-token` also accepts the new JWT for existing clients). Integration API keys continue to authenticate public integration endpoints.

For existing MySQL installations that predate dynamic RBAC, run `LoyaltySystem.Database/Sql/20261004_dynamic_rbac.sql` after the schema is in place. It adds roles, permissions and role grants, preserving existing Staff/Manager/Admin access. Rerunning this migration does not restore revoked grants. Existing protected-token sessions must log in again.

Permissions are named for actions, such as `admin.AdjustPoints`, `rewards.CreateReward`, and `systems.ViewCredentials`. The API reads the active user's current role and grants on every request; changes apply without issuing another JWT. Page policies and navigation query the API for current permissions. Buttons refresh their permission state when pages initialize; the API always enforces the current grant.

Use these endpoints with an Admin JWT (or a role granted `rbac.Manage`):

- `GET /api/v1/admin/rbac`: roles, permission catalog, grants and user assignments.
- `POST /api/v1/admin/rbac/roles`: `{ "name": "Auditor" }`.
- `PUT /api/v1/admin/rbac/roles/Auditor/permissions`: `{ "permissions": ["admin.SearchLedger", "systems.GetSystems"] }` replaces that role's grants.
- `PUT /api/v1/admin/rbac/users/{userId}/role`: `{ "name": "Auditor" }`.

Grant `systems.ViewCredentials` explicitly when a role should see system API keys/passwords. A role has no inherited access. Keep at least one active user with `rbac.Manage` to administer permissions.

Configure `Jwt:Key` with a secret of at least 32 UTF-8 bytes, plus optional `Jwt:Issuer` and `Jwt:Audience`. When no key is configured, the API creates a random signing key in the configured DataProtection key directory and reuses it after restarts. Protect that directory and share signing material across API replicas. Never commit signing keys. JWT sessions expire after eight hours.

Run `dotnet run --project tests/LoyaltySystem.SecurityChecks` for the JWT and permission enforcement regression checks.
