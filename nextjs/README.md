# Loyalty Desk

## Code organization

The application is organized by its existing screen workflows. `app/` keeps route entry points and URLs; `features/` owns screen UI, feature schemas/types and feature server operations; `domain/` owns the unchanged persisted model and shared point calculations/ledger invariants; `server/` owns auth, storage, queue and HTTP dispatch; `shared/` owns layout, generic UI, browser transport and utilities.

The root console still uses its existing hash URLs. Workspace navigation, request cancellation and cross-screen reset state remain coordinated in `shared/layout/workspace.tsx`; rendering and sidebar/navigation metadata are separate modules. Privileged feature operations are under `features/*/server/`. Client modules must not import server runtime, and domain modules must not import UI or infrastructure. Run `npm run check:boundaries` to check these import boundaries.

The restructuring retains API paths, request/response semantics, permission names, Google Sheets serialization and queue identities. No database migration or dependency upgrade is required. See `../docs/plans/nextjs-workflow-restructure/execution.md` for implementation checkpoints and validation.

Next.js serves the ReUI admin console and the loyalty API from the same deployment. The API reads and writes a private Google Sheet through a server-side service account.

## Run locally

Use Node.js 24. From the repository root:

```powershell
Set-Location nextjs
npm ci
$env:LOYALTY_DEMO = '1'
npm run dev
```

Open [the local console](http://localhost:3000) and sign in with username `demo` and password `loyalty-demo`. Demo mode uses a local file with synthetic records and is disabled on Vercel. Run `npm test` for the points and claims checks and `npm run build` for the production build.

## Connect Google Sheets

1. Enable the Google Sheets API in a Google Cloud project and create a service account with a key.
2. Create a private spreadsheet and share it with that service account as **Editor**. Use separate spreadsheets for Production and Preview.
3. Copy `.env.example` to `.env.local`. Set `GOOGLE_SHEETS_ID`, `GOOGLE_SERVICE_ACCOUNT_EMAIL`, and `GOOGLE_PRIVATE_KEY`. The spreadsheet ID is the value between `/d/` and `/edit` in its URL. The private key can contain literal newlines or escaped `\n`.
4. Choose a unique bootstrap administrator username, generate an administrator password hash, and set `LOYALTY_ADMIN_USERNAME`, `LOYALTY_ADMIN_PASSWORD_HASH`, and `LOYALTY_SESSION_SECRET`. Use a generated secret of at least 32 bytes. The bootstrap account can add team members and roles.
5. Run `npm run sheets:init` against each spreadsheet. The command creates the **Loyalty Store** tab and initializes its revision. The app owns this tab and its named range. Use the console or API for changes.

The hash format is a random 16-byte hex salt followed by a colon and a 64-byte hex scrypt digest. Generate the secret with `node -e "console.log(require('node:crypto').randomBytes(32).toString('hex'))"`. To generate the administrator hash without putting the password in shell history, run `npm run admin:hash` and enter it at the prompt.

The Sheets storage is intended for low-volume workloads. Each read loads the workbook snapshot, and a write uses a revision check and a single atomic batch. The adapter accepts up to 19,998 records or about 1.8 MB of serialized rows, whichever comes first. Google also applies per-minute quotas, including 60 reads and 60 writes per user per project. Use stable reference IDs so integration callers can retry after a timeout or a `503`. [Google Sheets API limits](https://developers.google.com/workspace/sheets/api/limits)

## Migrate existing loyalty data

Use a read-only MySQL account or a consistent copy of the Turso database. Pause legacy writes during the final export and keep the export file outside the repository. The file contains customer data, integration keys, and password hashes.

1. Set `LOYALTY_LEGACY_CONNECTION` locally. From the repository root, run `dotnet run --project scripts/LoyaltySheetsExport -- turso <new-private-export-path>`, using `mysql` for a MySQL source.
2. From `nextjs`, run `npm run sheets:import -- <private-export-path>` to verify schema, references, and counts.
3. Initialize the destination, then run `npm run sheets:import -- <private-export-path> --apply`. Import requires an empty loyalty store and writes all records in one batch.
4. Before switching traffic, compare record counts and customer balances, verify existing integration keys, and rerun the award and claim retry checks. Sign in again after the switch. Imported ASP.NET Identity hashes remain usable. Accounts carrying the legacy bootstrap placeholder need a new credential.

## Merchant registration

Merchants apply on `/register` with a shop name, email address, and password. A platform admin with system creation access reviews applications under **Merchant applications**. Approval creates the merchant account and its shop together. Pending applications cannot sign in. A rejected applicant can submit a new application.

After approval, the merchant signs in with the application email and password. The account is limited to its own shop, rules, customers, points, rewards, claims, reports, and integration credentials. Existing platform roles continue to use their configured permissions.

## Third-party API

Send `x-system-id` and `x-api-key` with each request. The system ID scopes data to a single loyalty program. Authorized admins can copy or rotate the key in **Systems**.

| Method | Path | Request | Success |
| --- | --- | --- | --- |
| POST | `/api/v1/events/process` | `externalUserId`, `fullName`, optional `mobile` and `email`, `eventKey`, `customerAmount`, `referenceId` | `{"currentBalance":500}` |
| GET | `/api/v1/accounts/lookup/{externalUserId}` | URL-encoded external customer ID | Account ID, balance, lifetime points, tier and name |
| GET | `/api/v1/rewards/active` | Headers only | Array of active rewards with point cost and stock |
| POST | `/api/v1/redemption/claim` | `externalUserId`, `rewardId`, `referenceId` | `{"success":true}` |

Send JSON for POST requests. Award references are scoped to the customer and event key. Claim references are scoped to the customer. Reusing a claim reference with a different reward returns `409`. Always send a stable, case-sensitive reference ID for each intentional transaction.

Optional mobile and email are saved when an award creates a new customer. Award requests do not update existing contact details, and balance lookup responses do not return them.

The point rule editor includes a live formula preview using the same decimal calculation and rounding as the award API; its test purchase amount is not saved.

### Async purchase checkout

1. Send the normal purchase payload to `POST /api/v1/events/process/async` with the two integration headers. Include a purchase amount and a stable order reference, unique per system and event key. The immediate `POST /api/v1/events/process` is also available.
2. On `202 Accepted`, show **Points pending**. Keep the returned `jobId`, `statusUrl`, and `statusToken` in the checkout server. On an enqueue timeout, retry the same payload and reference. An already finished job returns `200`. A changed payload with the same reference returns `409`.
3. Poll the returned `GET /api/v1/jobs/{jobId}` URL with `Authorization: Bearer <statusToken>` and honor the `Retry-After` header. Polls do not read Google Sheets. `pending` means keep waiting, `succeeded` includes the balance observed after awarding, and `failed` includes the reason the purchase did not qualify. `unconfirmed` means delivery retries ended without confirmation. Reconcile the original order before submitting another award. Job records expire after seven days.
4. Configure Upstash Redis and QStash for this Vercel deployment. Use the variable names in `.env.example` or the Vercel Marketplace Redis aliases `KV_REST_API_URL` and `KV_REST_API_TOKEN`. Set `LOYALTY_QUEUE_ORIGIN` to the deployment's HTTPS origin, without a path. Keep the QStash FIFO queue at its default parallelism of one. QStash carries job IDs, and Redis holds job payloads until completion and job status until expiration.

## Deploy automatically on Vercel

Import the existing GitHub repository into Vercel and set **Root Directory** to `nextjs`, **Framework** to **Next.js**, and **Node.js** to **24.x**. Set the variables from `.env.example` in the relevant Vercel environment. Keep signing secrets, private keys, and password hashes in sensitive environment variables. Leave demo mode off. The Git integration builds branch pushes as previews and deploys the configured production branch on updates. [Vercel Git deployments](https://vercel.com/docs/git)

Confirm the sign-in page renders, then verify admin sign-in and a dedicated test system's API operations using the configured Preview spreadsheet before enabling production traffic.
