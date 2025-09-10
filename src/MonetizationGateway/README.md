- Dynamic tier configs (from `appsettings.json`).
- Per-second rate limiting + monthly quota (HTTP `429` with `Retry-After` for per-second breaches).
- Logs each successful API call with metadata (customerId, userId, endpoint, timestamp).
- Background worker summarizes monthly usage per customer & endpoint (SQLite).
- Unit tests for rate limiter; integration tests for end-to-end gateway behavior.

## Architecture Diagram
flowchart LR
  A[External API Consumer] -->|HTTPS| G[Monetization Gateway]
  G -->|Authn/Authz (future)| RL[Rate Limiter]
  RL --> DB[(SQLite)]
  G -->|Forward| S[Internal Services]
  G --> UL[Usage Logger]
  UL --> DB
  BG[Monthly Aggregator Job] --> DB
  DB --> BI[(Billing/Reporting)]
```

## ERD
erDiagram
    ApiRequestLog ||--o{ MonthlyUsage : aggregates
    ApiRequestLog {
        int Id PK
        string CustomerId
        string UserId
        string Endpoint
        datetime TimestampUtc
        bool Success
    }
    MonthlyUsage {
        int Id PK
        string CustomerId
        int Year
        int Month
        string Endpoint
        int RequestCount
        decimal Price
        string Tier
        datetime GeneratedAtUtc
    }
```
**Per-second**: fixed window counter in `IMemoryCache` per customer.
- **Monthly quota**: count successful requests for the current month from DB.
- **Config**: `Tiers` in `appsettings.json` (dynamic via `IOptionsMonitor`).

### Error Handling
- On per-second breach: `429 Too Many Requests` + `Retry-After: 1`.
- On monthly quota breach: `429 Too Many Requests` + JSON body `{ error, reason, tier }`.

## Tests
- **Unit**: `RateLimiterTests` covers per-second limit and monthly quota logic.
- **Integration**: `GatewayIntegrationTests` boots the app and verifies 429s when limits are exceeded.