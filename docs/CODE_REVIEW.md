# Code & system design review

## Fixed in this change

| Severity | Problem | Fix |
|---|---|---|
| Critical | Over-posting: `POST /api/basket` accepted `paymentIntentId`, `clientSecret`, `shippingPrice` from the client | Server keeps its own values |
| Critical | A webhook with the wrong amount still marked the order paid (pay for a cheap basket, order an expensive one) | Order stays `Pending`, a failed transaction is recorded, error logged |
| High | IDOR: the checkout idempotency path returned another user's order for the same payment intent | Owner check |
| High | Secrets: default admin, SA and JWT passwords in the repo | Required from environment / user-secrets; JWT length checked at startup |
| High | Parallel cancel / refund / purchase receive could move stock twice | `Status` is a concurrency token (no schema change) |
| High | Coupon usage limit could be exceeded under concurrency | Atomic `UPDATE ... WHERE UsedCount < MaxUses` |
| High | Double-submitted checkout could create two cash orders | Redis lock per basket |
| Medium | One refresh token could be exchanged twice in parallel | Atomic revoke first |
| Medium | Repeated refund after a DB failure | Stripe idempotency key |
| Medium | Cache stampede on hot keys | Per-key single-flight (per instance) |
| Medium | Unbounded memory cache keyed by user input | Size limit |
| Medium | Image jobs competed with API requests; half-written files could be served | Separate worker and queues, one job per image, atomic rename, pixel limit |
| Medium | Metrics and logs were sent to Jaeger, which only takes traces | Aspire dashboard; sampling ratio; Kestrel and rate-limit meters |
| Medium | Redis `allkeys-lru` could evict cache tag versions and revive stale entries | `volatile-lru` |
| Low | Upload checked by extension only; page index overflow; unlimited basket lines; unique-index race returned 500; e-mail enumeration; spoofable `X-Forwarded-For` at nginx | Fixed |

## N+1, throughput, thread pool

* No N+1 on the read side: handlers project in SQL and there is no lazy loading.
* Stock reserve / release runs one `UPDATE` per order line. This is deliberate (atomic, stable lock order) and bounded by the basket size.
* No `.Wait()` / blocking `.Result` on incomplete tasks was found. Redis `Connect()` moved to startup.

## Open items (need a database, a migration or a product decision)

1. **No EF migrations.** `EnsureCreated()` never updates an existing schema, and replicas can race on first start. Add `InitialCreate` for both contexts.
2. **Payment before order.** The client pays, then calls `POST /api/orders`; if that never happens or stock ran out, money is taken with no order. Better: create the order (reserve stock) first, then confirm the payment.
3. **Outbox.** A job enqueued after commit can be lost if the process dies in between.
4. `IBackgroundJobClient.Enqueue` is synchronous SQL inside checkout and webhook requests.
5. Transaction retry: if `COMMIT` itself fails transiently, tracked entities are already marked saved. Reload inside the retried block.
6. Cancelling an unpaid card order does not cancel its Stripe intent. A coupon use is not given back on cancel.
7. Baskets are protected only by an unguessable id: the frontend must use a random UUID.
8. The in-app rate limiter counts per instance (nginx limits auth routes globally).
9. Product search `Contains` scans the table: use SQL Server Full-Text Search as the catalog grows.
10. Refresh token reuse detection (revoke the whole family).
11. The secrets removed here are still in git history: rotate them, and change the admin password in any existing database.

## How to measure

```bash
docker compose up -d --build
k6 run deploy/loadtest/catalog.k6.js      # read the limit note at the top of the file
```
Dashboard: http://localhost:18888. Watch p95/p99 latency, `dotnet.thread_pool.queue.length`, cache hit ratio and SQL span duration, before and after each change.

## Added endpoints (no schema change)

Basket items and coupon, reorder, related and batch products, edit / delete own review, admin review
moderation, brand / type update and delete, delivery method management, forgot / reset / change
password, profile update, logout from all devices. Daily refresh-token cleanup job.

Still missing because they need new tables (add EF migrations first): address book, product variants,
categories tree, returns (RMA), shipment tracking history, notifications, banners.

Notes: access tokens stay valid until they expire after a password change. `POST /api/basket`
(full replace) does not take the basket lock.
