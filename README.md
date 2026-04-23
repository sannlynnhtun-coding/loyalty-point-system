# LoyaltySystem

```
dotnet ef dbcontext scaffold "REMOVED" Microsoft.EntityFrameworkCore.SqlServer --output-dir AppDbContextModels --context AppDbContext --force
```

## AI Agent Integration Rules

- Treat tenant routing as header-based for all API integration work.
- Always send tenant context in `x-system-id`.
- Do not move `systemId` into query/body unless an endpoint explicitly requires it.
- For new endpoints, keep `x-system-id` as the default pattern to preserve multi-tenant isolation and consistency across clients.