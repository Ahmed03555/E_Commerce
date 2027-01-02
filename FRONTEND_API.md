# 🧩 Frontend Integration Guide — E-Commerce API

دليل ربط الفرونت (Angular / React / Next.js / Vue) بالباك. كل الـ endpoints، شكل الـ request والـ response، الـ errors، وأفضل طريقة للأداء.

---

## 1. Basics

| Item | Value |
|---|---|
| Base URL (local) | `https://localhost:7060` |
| Base URL (docker + load balancer) | `http://localhost:8080` |
| Swagger | `/swagger` |
| Format | JSON, **camelCase**, enums as **strings** (`"PriceAsc"`, `"Pending"`) |
| Auth | `Authorization: Bearer <token>` |
| Compression | send `Accept-Encoding: br, gzip` (browsers do it automatically) |
| Null fields | omitted from responses (smaller payloads) |

### Response headers you can use
| Header | Meaning |
|---|---|
| `Server-Timing: app;dur=12.3` | backend time — visible in DevTools › Network › Timing |
| `X-Instance` | which API replica answered (load-balancing debug) |
| `Retry-After` | sent with `429 Too Many Requests` |

### Pagination (every list endpoint)
Query: `?pageIndex=1&pageSize=12` (pageIndex starts at **1**, max pageSize = **50**)

```json
{
  "pageIndex": 1,
  "pageSize": 12,
  "totalCount": 57,
  "totalPages": 5,
  "hasPreviousPage": false,
  "hasNextPage": true,
  "items": [ ... ]
}
```

### Errors (same shape everywhere – `application/problem+json`)
```json
{
  "type": "https://httpstatuses.io/400",
  "title": "ShipToAddress.FirstName",
  "status": 400,
  "detail": "The FirstName field is required.",
  "errors": [ { "code": "ShipToAddress.FirstName", "description": "The FirstName field is required." } ],
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```
| Status | When |
|---|---|
| 400 | validation error → show `errors[].description` next to the field (`code` = field path) |
| 401 | not logged in / token expired → call **refresh** then retry once |
| 403 | logged in but not allowed (admin endpoints) |
| 404 | not found |
| 409 | conflict (out of stock, duplicate, invalid order status change) |
| 429 | rate limited → wait `Retry-After` seconds |
| 5xx | server error → show generic message + `traceId` |

---

## 2. Auth — `/api/auth`

| Method | Endpoint | Auth | Body / Query | Response |
|---|---|---|---|---|
| POST | `/api/auth/register` | – | `{ email, password, displayName, userName, phoneNumber? }` | `AuthResponse` |
| POST | `/api/auth/login` | – | `{ email, password }` | `AuthResponse` |
| POST | `/api/auth/refresh` | – | `{ refreshToken }` | `AuthResponse` (new tokens) |
| POST | `/api/auth/logout` | – | `{ refreshToken }` | 204 |
| GET | `/api/auth/email-exists?email=` | – | – | `true/false` |
| GET | `/api/auth/me` | ✅ | – | `{ id, email, displayName, userName, roles[] }` |
| GET | `/api/auth/address` | ✅ | – | `AddressDto` (404 if none) |
| PUT | `/api/auth/address` | ✅ | `AddressDto` | `AddressDto` |

```ts
type AuthResponse = {
  email: string; displayName: string;
  token: string;          // JWT (30 min)
  expiresAt: string;      // ISO date
  refreshToken: string;   // 14 days, rotated on every refresh
  roles: string[];        // "Customer" | "Admin" | "SuperAdmin"
};
type AddressDto = { firstName: string; lastName: string; street: string; city: string; country: string };
```

**Token flow:** store `token` in memory (or a cookie set by your SSR server), `refreshToken` in secure storage.
On `401` → `POST /api/auth/refresh` once → retry the original request → if it fails again, logout.
Login/register/refresh are rate-limited (10/min per IP).

Seeded admin: `ahmed@gmail.com`, password set through `SeedAdmin:Password`.

---

## 3. Catalog — `/api/products` (public, cached)

| Method | Endpoint | Query / Body | Response |
|---|---|---|---|
| GET | `/api/products` | `pageIndex, pageSize, brandId?, typeId?, search?, minPrice?, maxPrice?, sort?` | `Paginated<ProductDto>` |
| GET | `/api/products/{id}` | – | `ProductDto` |
| GET | `/api/products/search` | `term` (≥ 2 chars), `limit` (1-20, default 8) | `ProductSuggestionDto[]` |
| GET | `/api/products/brands` | – | `{ id, name }[]` |
| GET | `/api/products/types` | – | `{ id, name }[]` |
| GET | `/api/products/{id}/reviews` | `pageIndex, pageSize` | `Paginated<ReviewDto>` |
| POST | `/api/products/{id}/reviews` ✅ | `{ rating: 1-5, comment? }` | `ReviewDto` (409 if already reviewed) |

`sort`: `Newest` (default) · `NameAsc` · `NameDesc` · `PriceAsc` · `PriceDesc` · `TopRated`

```ts
type ProductDto = {
  id: number; name: string; description: string;
  pictureUrl: string;            // absolute URL (CDN when configured)
  price: number;
  brandId: number; productBrand: string;
  typeId: number; productType: string;
  stockQuantity: number; inStock: boolean;
  averageRating: number; reviewCount: number;
};
type ProductSuggestionDto = { id: number; name: string; pictureUrl: string; price: number };
type ReviewDto = { id: number; displayName: string; rating: number; comment?: string; createdAt: string };
```

---

## 4. Basket — `/api/basket` (anonymous, stored in Redis 7 days)

Generate the basket id on the client once (`crypto.randomUUID()`) and keep it in `localStorage`.

| Method | Endpoint | Body | Response |
|---|---|---|---|
| GET | `/api/basket/{id}` | – | `BasketDto` (404 → start a new one) |
| POST | `/api/basket` | `BasketDto` | `BasketDto` (**prices/names refreshed from DB**) |
| DELETE | `/api/basket/{id}` | – | 204 |

```ts
type BasketDto = {
  id: string;
  items: { id: number; name: string; pictureUrl: string; price: number; quantity: number /*1-100*/ }[];
  deliveryMethodId?: number;
  shippingPrice?: number;
  couponCode?: string;
  paymentIntentId?: string;   // set by the server
  clientSecret?: string;      // set by the server → Stripe.js
};
```
> Always render the basket returned by the server (removed/disabled products are dropped, prices are the real ones).

### Coupons
`GET /api/coupons/validate?code=WELCOME10&subTotal=120` → `{ code, discount, subTotalAfterDiscount }`
Seed coupons: `WELCOME10` (10 %), `SAVE20` (20 off orders ≥ 150).

---

## 5. Checkout & Orders

### Delivery methods
`GET /api/orders/delivery-methods` → `{ id, shortName, description, deliveryTime, price }[]`

### A) Card payment (Stripe)
1. `POST /api/basket` with `deliveryMethodId` (+ optional `couponCode`).
2. `GET /api/payments/config` → `{ publishableKey, currency }` → `loadStripe(publishableKey)`.
3. `POST /api/payments/{basketId}` ✅ → basket with `clientSecret` (call again if the basket changes).
4. Stripe Elements: `stripe.confirmPayment({ elements, clientSecret, redirect: 'if_required' })`.
5. `POST /api/orders` ✅ with `paymentMethod: "Card"`.
6. The webhook marks the order **PaymentReceived** (a few seconds later) → poll `GET /api/orders/{id}` or just show "processing".

### B) Cash on delivery
1. `POST /api/basket` with `deliveryMethodId`.
2. `POST /api/orders` ✅ with `paymentMethod: "CashOnDelivery"`.

### Order endpoints — `/api/orders` (all ✅)
| Method | Endpoint | Body / Query | Response |
|---|---|---|---|
| POST | `/api/orders` | `CreateOrder` | **201** `OrderDto` (+ `Location` header) |
| GET | `/api/orders` | `pageIndex, pageSize, status?` | `Paginated<OrderSummaryDto>` |
| GET | `/api/orders/{id}` | – | `OrderDto` |
| POST | `/api/orders/{id}/cancel` | `{ reason? }` | 204 (stock released; card payments refunded automatically) |
| GET | `/api/orders/{id}/invoice` | – | `InvoiceDto` (404 until paid / delivered) |

```ts
type CreateOrder = {
  basketId: string;
  deliveryMethodId: number;
  paymentMethod: 'Card' | 'CashOnDelivery';
  shipToAddress: AddressDto;   // prefill from GET /api/auth/address
};
type OrderStatus = 'Pending' | 'PaymentReceived' | 'PaymentFailed' | 'Processing'
                 | 'Shipped' | 'Delivered' | 'Cancelled' | 'Refunded';
type OrderDto = {
  id: string; buyerEmail: string; orderDate: string; status: OrderStatus;
  paymentMethod: 'Card' | 'CashOnDelivery';
  shipToAddress: AddressDto; deliveryMethod: string; shippingPrice: number;
  items: { productId: number; productName: string; pictureUrl: string; price: number; quantity: number }[];
  subTotal: number; discount: number; couponCode?: string; total: number;
  trackingNumber?: string; paymentIntentId?: string;
};
type OrderSummaryDto = { id: string; buyerEmail: string; orderDate: string; status: OrderStatus;
                         paymentMethod: string; total: number; itemsCount: number };
```
Errors to handle on checkout: `409 Product.OutOfStock`, `400 Order.PaymentIntentRequired`, `400 Coupon.*`, `404 Basket.NotFound`.

---

## 6. Wishlist — `/api/wishlist` (✅)
| Method | Endpoint | Response |
|---|---|---|
| GET | `/api/wishlist` | `{ productId, name, pictureUrl, price, inStock, addedAt }[]` |
| POST | `/api/wishlist/{productId}` | 204 (idempotent) |
| DELETE | `/api/wishlist/{productId}` | 204 |

---

## 7. Admin / ERP (role **Admin** or **SuperAdmin**)

| Area | Method | Endpoint | Body / Query |
|---|---|---|---|
| Products | GET | `/api/admin/products` | `pageIndex, pageSize, brandId?, typeId?, search?, lowStockOnly?, sort?` |
| | POST | `/api/admin/products` | `{ name, description, price, brandId, typeId, sku?, pictureUrl?, initialStock, reorderLevel }` → id |
| | PUT | `/api/admin/products/{id}` | `{ name, description, price, brandId, typeId, sku?, reorderLevel, isActive }` |
| | DELETE | `/api/admin/products/{id}` | soft delete |
| | POST | `/api/admin/products/{id}/image` | `multipart/form-data` field **file** (jpg/png/webp/avif ≤ 5 MB) → image URL |
| | POST | `/api/admin/products/brands` · `/types` | `{ name }` |
| Orders | GET | `/api/admin/orders` | `pageIndex, pageSize, status?, buyerEmail?, from?, to?` |
| | GET | `/api/admin/orders/{id}` | |
| | PUT | `/api/admin/orders/{id}/status` | `{ action: "StartProcessing" \| "Ship" \| "Deliver", trackingNumber? }` |
| | POST | `/api/admin/orders/{id}/refund` | `{ reason?, restockReturnedItems }` |
| Inventory | GET | `/api/admin/inventory/low-stock` | |
| | GET | `/api/admin/inventory/movements` | `productId?, type?, pageIndex, pageSize` |
| | POST | `/api/admin/inventory/products/{id}/adjust` | `{ quantity: -3, reason }` → new stock |
| Suppliers | GET/POST | `/api/admin/suppliers` | `{ name, contactName?, email?, phone?, address? }` |
| | GET/PUT | `/api/admin/suppliers/{id}` | `+ isActive` |
| Purchase orders | GET/POST | `/api/admin/purchase-orders` | `{ supplierId, expectedDeliveryDate?, notes?, items: [{ productId, quantity, unitCost }] }` |
| | GET | `/api/admin/purchase-orders/{id}` | |
| | PUT | `/api/admin/purchase-orders/{id}/status` | `{ action: "Submit" \| "Receive" \| "Cancel" }` (Receive = stock in) |
| Coupons | GET/POST | `/api/admin/coupons` | `{ code, discountType: "Percentage" \| "FixedAmount", value, minimumOrderAmount, maxUses?, expiresAt? }` |
| | PUT | `/api/admin/coupons/{id}/status` | `{ isActive }` |
| Reports | GET | `/api/admin/reports/dashboard` | `from?, to?` (default last 30 days) |
| Customers | GET | `/api/admin/customers` | `pageIndex, pageSize, search?` |
| | POST | `/api/admin/customers/roles` (SuperAdmin) | `{ email, role }` |
| Backups | GET / POST | `/api/admin/backups` (SuperAdmin) | POST = backup now (returns job id) |

Dashboard response:
```ts
type Dashboard = {
  from: string; to: string; revenue: number; ordersCount: number; averageOrderValue: number;
  ordersByStatus: Record<OrderStatus, number>;
  topProducts: { productId: number; productName: string; quantitySold: number; revenue: number }[];
  salesByDay: { date: string; orders: number; revenue: number }[];   // → line chart
  lowStockProducts: number; activeProducts: number; inventoryValue: number;
};
```

---

## 8. Frontend performance checklist ✅

The backend is built for these patterns — please use them:

### 8.1 Skeleton loading
Show skeletons while waiting (product grid, product page, orders table, dashboard cards). Keep the same size as the real content → **no layout shift (CLS)**.
```tsx
{isLoading ? <ProductCardSkeleton count={12} /> : products.map(p => <ProductCard key={p.id} {...p} />)}
```

### 8.2 Debounced autocomplete (search box)
Use `GET /api/products/search` (tiny payload, index seek, cached). Debounce **300 ms**, min **2** chars, cancel the previous request.
```ts
// RxJS (Angular)
this.term$.pipe(
  map(t => t.trim()), filter(t => t.length >= 2),
  debounceTime(300), distinctUntilChanged(),
  switchMap(t => this.http.get<ProductSuggestionDto[]>(`/api/products/search`, { params: { term: t, limit: 8 } }))
).subscribe(s => this.suggestions = s);
```
```ts
// React
const [term, setTerm] = useState('');
const debounced = useDebounce(term, 300);
const { data } = useQuery({
  queryKey: ['suggest', debounced],
  queryFn: ({ signal }) => api.get('/api/products/search', { params: { term: debounced }, signal }),
  enabled: debounced.trim().length >= 2,
  staleTime: 60_000,
});
```
Same idea for `GET /api/auth/email-exists` on the register form.

### 8.3 Images — WebP / AVIF + lazy loading
`pictureUrl` is a normal `.jpg` URL, but the server **automatically returns AVIF or WebP** when the browser supports it (content negotiation, `Vary: Accept`). So a plain `<img>` is enough:
```html
<img src="{{ p.pictureUrl }}" alt="{{ p.name }}" width="300" height="300"
     loading="lazy" decoding="async" />
```
- `loading="lazy"` for everything below the fold; `fetchpriority="high"` (no lazy) for the main product image / LCP image.
- Always set `width`/`height` (or `aspect-ratio`) → no layout shift.
- Images are cached 30 days (put a CDN in front: `Media:CdnBaseUrl`).

### 8.4 Lazy-load routes / heavy components
- Angular: `loadComponent` / `loadChildren` for `admin`, `checkout`, `account`.
- React/Next: `React.lazy` / `next/dynamic` for admin dashboard charts, Stripe Elements (load Stripe only on the checkout page).

### 8.5 Run independent requests in parallel
```ts
// product page
const [product, reviews] = await Promise.all([
  api.get(`/api/products/${id}`),
  api.get(`/api/products/${id}/reviews?pageIndex=1&pageSize=5`),
]);
// Angular: forkJoin({ brands: ..., types: ..., products: ... })
```
Brands, types and delivery methods rarely change → load once at app start and keep in memory (`staleTime: Infinity` / a shared service).

### 8.6 Avoid duplicated API code
One HTTP client wrapper with: base URL, `Authorization` header, refresh-on-401, problem-details parsing, and one place that maps `errors[]` to form fields. Generate types from Swagger (`npx openapi-typescript https://localhost:7060/swagger/v1/swagger.json -o api.d.ts`) instead of writing DTOs by hand.

### 8.7 Avoid unnecessary re-renders
- React: `React.memo(ProductCard)`, `useMemo` for filtered/sorted lists, `useCallback` for handlers passed to children, stable `key={p.id}`.
- Angular: `ChangeDetectionStrategy.OnPush`, signals, `@for (p of products; track p.id)`, `async` pipe.
- Keep server state in a cache library (TanStack Query / NgRx / Angular `resource`) – not in many `useState`s.

### 8.8 SSR / SSG
- Next.js: product list & product page as **Server Components** with `fetch(url, { next: { revalidate: 60 } })` → matches the API cache (60 s). Use `generateMetadata` for SEO.
- Angular: `@angular/ssr` + `withHttpTransferCache()` so data fetched on the server isn't fetched again in the browser.
- Keep cart / checkout / account client-side (user-specific, not cacheable).

### 8.9 Pagination / infinite scroll
Use `hasNextPage` + `pageIndex`. For infinite scroll prefetch the next page when the user is ~80 % down.

### 8.10 Cache headers
Public catalog responses send `Cache-Control: public, max-age=30..300` → browsers/CDN reuse them. Don't add cache-busting query params to these calls.

## Added endpoints

| Method & route | Auth | Body / query |
|---|---|---|
| POST `/api/basket/{id}/items` | – | `{ productId, quantity }` |
| PUT / DELETE `/api/basket/{id}/items/{productId}` | – | PUT: `{ quantity }` |
| PUT / DELETE `/api/basket/{id}/coupon` | – | PUT: `{ code }` |
| POST `/api/orders/{id}/reorder` | user | `{ basketId }` |
| GET `/api/products/batch` | – | `?ids=1&ids=2` |
| GET `/api/products/{id}/related` | – | `?take=8` |
| PUT / DELETE `/api/products/{id}/reviews/mine` | user | PUT: `{ rating, comment }` |
| POST `/api/auth/forgot-password` | – | `{ email }` |
| POST `/api/auth/reset-password` | – | `{ email, token, newPassword }` |
| POST `/api/auth/change-password` | user | `{ currentPassword, newPassword }` |
| PUT `/api/auth/profile` | user | `{ displayName, phoneNumber }` |
| POST `/api/auth/logout-all` | user | – |
| PUT / DELETE `/api/admin/products/brands/{id}`, `/types/{id}` | admin | PUT: `{ name }` |
| DELETE `/api/admin/reviews/{id}` | admin | – |
| POST `/api/admin/delivery-methods`, PUT / DELETE `.../{id}` | admin | `{ shortName, description, deliveryTime, price }` |
