# 🛒 E-Commerce API (+ mini-ERP)

[![CI](https://github.com/Ahmed03555/E_Commerce/actions/workflows/ci.yml/badge.svg)](https://github.com/Ahmed03555/E_Commerce/actions/workflows/ci.yml)

A high-performance, scalable **E-Commerce & ERP backend** built with **.NET 10**, **Clean Architecture** and **CQRS**.
Catalog, basket, checkout (Stripe card / cash on delivery), invoices, refunds, inventory, suppliers, purchase orders, coupons, reviews, wishlist, reports, audit log and automatic database backups.

> Frontend developers: see **[FRONTEND_API.md](FRONTEND_API.md)** for every endpoint, the request/response types and the performance checklist.

---

## 🏗 Architecture

```text
E_Commerce/
├── E_Commerce.Domain/          # Entities, business rules (Order state machine, Coupon, Stock), Result/Error, Specifications
├── E_Commerce.Application/     # CQRS: Commands / Queries + Handlers (one file each), pipeline behaviours, DTOs
├── E_Commerce.Infrastructure/  # EF Core (SQL Server), Identity + JWT, Redis, Hangfire, Stripe, SMTP, images, backups
├── E_Commerce.Api/             # Thin controllers, HTTP pipeline, OpenTelemetry, static files (/Files)
├── E_Commerce.Tests/           # Unit tests (domain + CQRS pipeline + pricing)
├── deploy/nginx.conf           # Load balancer
├── docker-compose.yml          # SQL Server + Redis + Aspire dashboard + 3 API replicas + worker + nginx
├── Directory.Build.props       # Shared build settings
└── Directory.Packages.props    # Central NuGet versions
```

Dependencies point inwards only: `Api → Infrastructure → Application → Domain`.

### CQRS — one request, one handler, one file each

```text
Features/Orders/
├── Commands/CreateOrder/
│   ├── CreateOrderCommand.cs          ← what the client sends (+ validation attributes)
│   └── CreateOrderCommandHandler.cs   ← the use case
├── Queries/GetMyOrders/
│   ├── GetMyOrdersQuery.cs
│   └── GetMyOrdersQueryHandler.cs
├── OrderDtos.cs  OrderProjections.cs  OrderErrors.cs  Specifications/  Services/
```

A **lightweight in-house mediator** (`ISender`) dispatches every request through a pipeline. It has no dependencies, needs no license, and does reflection only once per request type:

| # | Behaviour | What it does |
|---|---|---|
| 1 | `LoggingBehavior` | OpenTelemetry span per command/query, duration metric, **logs SLOW handlers** (> `Performance:SlowRequestThresholdMs`) |
| 2 | `ValidationBehavior` | DataAnnotations (recursive, nested objects/lists) + custom `IValidator<T>` → `400` before the handler runs |
| 3 | `QueryCachingBehavior` | Caches results of `ICacheableQuery` (Redis + in-memory) |
| 4 | `CacheInvalidationBehavior` | `ICacheInvalidator` commands invalidate cache tags after success |

### Result pattern
Handlers never throw for business errors: they return `Result` / `Result<T>` with typed `Error`s (`Validation`, `NotFound`, `Conflict`, `Unauthorized`, `Forbidden` ...). One method in `ApiController` maps them to HTTP status codes + `ProblemDetails`, so there's no duplicated error code in controllers.

---

## ⚡ Performance & scalability

| Topic | Implementation |
|---|---|
| **Only needed columns** | Every query handler uses **projections** (`Select(p => new ProductDto(...))`) → SQL selects just those columns; related names come from a JOIN in the same query |
| **N+1 fixed** | No lazy loading. Orders + items + delivery method + address in **one** query via projection; `Include` only for write-side aggregates |
| **Parallel queries** | `IReadRepository` rents a **pooled DbContext per call** → independent queries run with `Task.WhenAll` (page + count, pricing reads, dashboard = 8 parallel aggregates) |
| **Connection pooling** | `AddPooledDbContextFactory` / `AddDbContextPool` (DbContext reuse) + ADO.NET pool (`Min/Max Pool Size`) + single Redis `ConnectionMultiplexer` + `IHttpClientFactory` |
| **Indexes** | Covering index for catalog filters `(TypeId, BrandId, Price) INCLUDE (...)`, `Name` index for autocomplete (`LIKE 'term%'` → seek), `(BuyerEmail, OrderDate DESC)`, `(Status, OrderDate)`, unique filtered `PaymentIntentId`, `Sku`, coupon `Code`, invoice number, stock ledger `(ProductId, CreatedAt)`, review `(ProductId, UserEmail)` ... |
| **Caching** | 2-level cache: L1 in-memory (≤30 s) + L2 **Redis** shared by all instances. **Tag versioning** gives O(1) invalidation across every replica. A Redis outage only makes the API slower, never broken |
| **HTTP caching** | `Cache-Control` on public catalog endpoints (browser / CDN) |
| **Pagination** | Every list endpoint; page size capped at 50; stable ordering |
| **Compression** | Brotli + Gzip response compression |
| **Images** | AVIF / WebP generated (−48 % / −57 % vs JPG for the seed images) and served automatically via `Accept` content negotiation from the same URL; uploads converted to WebP in the background; 30-day cache headers |
| **CDN** | Set `Media:CdnBaseUrl` → every `pictureUrl` points to the CDN |
| **Background jobs** | **Hangfire** (persistent, retried, shared by all instances): e-mails, Stripe webhooks, image optimisation, daily backup, low-stock alert |
| **Timeouts** | Stripe `HttpClient` timeout (+ safe retries with idempotency keys), SMTP timeout, ASP.NET request timeouts (30 s default, 5 s for autocomplete), SQL command timeout |
| **Atomic stock** | `UPDATE ... SET Stock = Stock - @q WHERE Id=@id AND Stock >= @q` inside the order transaction → no overselling under concurrency; rows locked in a stable order (no deadlocks) |
| **Resilience** | SQL `EnableRetryOnFailure` + transactions through the execution strategy, rate limiting (global + strict on auth), optimistic concurrency (`RowVersion`) |
| **Load balancing** | Stateless API (JWT, Redis basket/cache, shared files volume, Hangfire in SQL) → `docker compose up --scale api=N` behind **nginx `least_conn`**; health probes `/health/live`, `/health/ready` |
| **Observability** | **OpenTelemetry** traces (HTTP → handler → SQL → Stripe), metrics (orders, revenue, cache hit/miss, handler duration, runtime) and logs → OTLP (Aspire dashboard in docker-compose). Slow handlers & slow SQL are logged and tagged. `Server-Timing` header for the browser |
| **Runtime** | .NET 10, Server GC, Tiered PGO, `JsonWebTokenHandler`, `Guid v7` order ids (less index fragmentation) |

---

## 🧾 Features

**Customer**
- Register / login (JWT + **rotating refresh tokens**, lock-out after 5 failed attempts), profile address
- Catalog with filters, sorting, search, **autocomplete**, reviews & ratings
- Redis basket (prices always re-validated against the DB)
- Checkout: **Stripe** card payment (PaymentIntent + verified webhook) or **cash on delivery**, coupons, delivery methods
- Order history, order details, cancellation (auto-refund + restock), **invoices**, wishlist

**Back-office / ERP**
- Products CRUD (soft delete), image upload, brands & types
- **Inventory**: stock levels, low-stock report, manual adjustments, full **stock ledger** (StockMovements)
- **Purchasing**: suppliers, purchase orders (Draft → Ordered → Received → stock in)
- **Sales**: order workflow (Processing → Shipped with tracking → Delivered), refunds, payment transactions ledger, invoices
- **Marketing**: coupons (percentage / fixed, minimum amount, usage limit, expiry)
- **Reports**: revenue, orders by status, average order value, top products, daily sales, inventory value
- **CRM**: customer list, role assignment
- **Audit log**: who changed what (JSON diff) for products, orders, coupons, suppliers, purchase orders
- **Backups**: scheduled daily SQL Server backups (+ on demand), history table, retention clean-up
- **Notifications**: order e-mails, daily low-stock e-mail
- Hangfire dashboard at `/hangfire`

---

## 🚀 Getting started

### Option A — Docker (everything, with load balancer)
```bash
docker compose up -d --build
# API (through nginx):  http://localhost:8080/swagger
# Traces / metrics / logs: http://localhost:18888
# Scale out:            docker compose up -d --scale api=5
```
First copy `.env.example` to `.env` and set `SA_PASSWORD` and `JWT_SECRET` (required). Set `SWAGGER_ENABLED=true` to get `/swagger`; Stripe keys are optional.

### Option B — Local
Prerequisites: **.NET 10 SDK**, SQL Server (LocalDB/Express/Developer), Redis (`docker run -d -p 6379:6379 redis:7-alpine`).

```bash
git clone https://github.com/Ahmed03555/E_Commerce.git
cd E_Commerce
dotnet run --project E_Commerce.Api        # https://localhost:7060/swagger
```
On first start the API creates both databases, seeds roles, the SuperAdmin, the catalog (13 products), delivery methods and coupons.

**Seeded admin:** `ahmed@gmail.com`, password from `SeedAdmin:Password` (no default): `dotnet user-secrets set "SeedAdmin:Password" "<strong password>" --project E_Commerce.Api`, or `SEED_ADMIN_PASSWORD` in `.env` for Docker (copy `.env.example`).

Review notes: [docs/CODE_REVIEW.md](docs/CODE_REVIEW.md).

### Database migrations
The old migrations were inconsistent (one was attached to the wrong `DbContext`), so they were removed. Without migrations, the schema is created from the model on startup (`EnsureCreated`). For a real deployment, generate the initial migrations once:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate -p E_Commerce.Infrastructure -s E_Commerce.Api -c StoreDbContext -o Persistence/Migrations/Store
dotnet ef migrations add InitialIdentity -p E_Commerce.Infrastructure -s E_Commerce.Api -c StoreIdentityDbContext -o Identity/Migrations
```
From then on the app applies pending migrations automatically at startup (EF Core takes a migration lock, so several instances are safe).
> If you still have the old local databases (`StoreDb_E_Commerce`, `Identity_E_Commerce`), drop them once before the first run.

### Configuration (`appsettings.json` / environment variables)
| Section | Keys |
|---|---|
| `ConnectionStrings` | `DefaultConnection`, `IdentityConnection`, `RedisConnection` |
| `Jwt` | `SecretKey` (≥ 32 chars, **use user-secrets / env vars**), `Issuer`, `Audience`, `AccessTokenMinutes`, `RefreshTokenDays` |
| `Stripe` | `SecretKey`, `PublishableKey`, `WebhookSecret`, `DefaultCurrency`, `TimeoutSeconds` |
| `Media` | `BaseUrl`, `CdnBaseUrl`, `MaxUploadBytes` |
| `Email` | SMTP `Host`, `Port`, `UserName`, `Password`, `From`, `TimeoutSeconds` (empty host = log only) |
| `Backup` | `Enabled`, `Directory` (on the SQL Server machine), `Cron`, `RetentionDays`, `Compression` |
| `Performance` | `SlowRequestThresholdMs`, `DefaultCacheSeconds` |
| `OpenTelemetry` | `OtlpEndpoint` (e.g. `http://localhost:4317`), `ConsoleExporter` |
| `Cors` | `AllowedOrigins` |

```bash
dotnet user-secrets set "Jwt:SecretKey" "<long-random-secret>" --project E_Commerce.Api
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..." --project E_Commerce.Api
```

### Stripe webhook (local)
```bash
stripe listen --forward-to https://localhost:7060/api/payments/webhook
# copy the whsec_... into Stripe:WebhookSecret
```

### Tests
```bash
dotnet test
```

### CI (GitHub Actions)
Every push / pull request to `master` or `Dev` runs `.github/workflows/ci.yml`: restore → build (Release) → unit tests (+ coverage, results uploaded as an artifact) → Docker image build.

---

## 🛠 Tech stack
.NET 10 · ASP.NET Core · EF Core 10 (SQL Server) · ASP.NET Core Identity + JWT · Redis (StackExchange.Redis) · Hangfire · Stripe · SkiaSharp · OpenTelemetry · Swagger · xUnit · Docker · nginx

---

## 👨‍💻 Author
**Ahmed Yasser** — GitHub: [@Ahmed03555](https://github.com/Ahmed03555)
