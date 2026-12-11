# Retire customer membership tiers

Customer membership tiers are no longer used. Next.js and Blazor customer creation/edit forms, tables, lookup displays, sandbox and API documentation no longer expose Tier. Customer API request/response DTOs and tier filtering have been retired in both implementations; URLs and point/reward workflows remain unchanged. Clients must stop reading or sending the tier field. Unknown legacy input is ignored under existing request parsing behavior.

Database schema and existing stored values are preserved. The legacy persistence field remains internal, with its existing Bronze default for new records. Editing a customer does not overwrite their stored tier. There is no automatic tier-upgrade logic.

The .NET compatibility baseline intentionally removes only the 12 Tier DTO properties. Routes, binding, permissions and remaining contract properties are unchanged. Next.js regression coverage verifies create/edit/list/details/quick-lookup omit tier and editing preserves legacy values; both provider suites check legacy-value preservation.

Validation: Next.js 18 tests, typecheck, module boundaries and production build; .NET production build and 78 security/compatibility checks; disposable Turso/MySQL integration checks. No configured production database was opened for validation.
