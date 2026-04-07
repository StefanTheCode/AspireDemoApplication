# OrderCanvas - Architecture

## Overview

OrderCanvas is a distributed application composed of **7 resources** managed by a single .NET Aspire AppHost:

| Resource | Type | Language | Purpose |
|----------|------|----------|---------|
| `postgres` | Container | PostgreSQL 17 | Relational database server |
| `catalogdb` | Database | - | Product catalog data |
| `ordersdb` | Database | - | Order and order item data |
| `redis` | Container | Redis 7 | Cache for product lookups |
| `catalog-api` | Project | C# (.NET) | REST API for product catalog |
| `orders-api` | Project | C# (.NET) | REST API for order management |
| `web` | Vite App | TypeScript (React) | Browser-based user interface |
| `fulfillment` | Python App | Python | Background order fulfillment worker |

---

## Dependency Graph

```
                        ┌──────────────────┐
                        │    AppHost        │
                        │  (orchestrator)   │
                        └──────┬───────────┘
                               │ defines all resources
                ┌──────────────┼──────────────────────┐
                │              │                      │
       ┌────────▼───┐   ┌─────▼──────┐   ┌───────────▼──┐
       │  postgres   │   │   redis    │   │ (all services │
       │ (container) │   │(container) │   │  depend on    │
       └──┬─────┬────┘   └─────┬──────┘   │  infra first) │
          │     │               │          └──────────────┘
   ┌──────▼┐  ┌─▼────────┐     │
   │catalogdb│ │ ordersdb │     │
   └────┬───┘  └────┬─────┘    │
        │           │          │
   ┌────▼────┐  ┌───▼──────┐  │
   │ catalog  │  │ orders   │  │
   │   api    ├──┤   api    │  │
   │ (.NET)   │  │ (.NET)   │  │
   └──┬────┬──┘  └──┬─────┬┘  │
      │    │        │     │    │
      │    └────┬───┘     │    │
      │         │         │    │
   ┌──▼─────────▼──┐  ┌──▼────▼──────┐
   │ web (React)    │  │ fulfillment  │
   │ calls both     │  │ (Python)     │
   │ APIs via proxy │  │ polls orders │
   └────────────────┘  └─────────────┘
```

### Dependency Summary

| Resource | Depends On |
|----------|-----------|
| `catalog-api` | `catalogdb`, `redis` |
| `orders-api` | `ordersdb` |
| `web` | `catalog-api`, `orders-api` |
| `fulfillment` | `orders-api` |

Aspire enforces these dependencies using `WaitFor()` - a service won't start until its dependencies are healthy.

---

## Request Flow Examples

### 1. Browse Products (Cache Miss)

```
User clicks "Products" in browser
  │
  ▼
React App (web)
  │  GET /api/catalog/products
  ▼
Vite Proxy → rewrites to Catalog API
  │  GET /products
  ▼
Catalog API (.NET)
  │  Check Redis cache → MISS
  │  Log: "Cache MISS for products:all - querying database"
  │
  ▼
PostgreSQL (catalogdb)
  │  SELECT * FROM "Products" ORDER BY "Name"
  │
  ▼
Catalog API
  │  Store result in Redis (TTL: 30 seconds)
  │  Return JSON array of products
  ▼
React App renders product cards
```

**What you'll see in the Aspire Dashboard:**
- **Trace**: web → catalog-api → Redis (GET) → PostgreSQL (SELECT) → Redis (SET)
- **Log**: "Cache MISS for products:all - querying database"

### 2. Browse Products (Cache Hit - within 30 seconds)

```
User reloads the page
  │
  ▼
React App → Vite Proxy → Catalog API
  │  Check Redis cache → HIT
  │  Log: "Cache HIT for products:all"
  │  Return cached JSON (no database query)
  ▼
React App renders (faster this time)
```

**What you'll see in the Aspire Dashboard:**
- **Trace**: web → catalog-api → Redis (GET) - no PostgreSQL step
- **Log**: "Cache HIT for products:all"
- **Time**: noticeably faster than the cache miss

### 3. Create an Order

```
User fills cart, enters name/email, clicks "Place Order"
  │
  ▼
React App (web)
  │  POST /api/orders/orders
  │  Body: { customerName, customerEmail, items: [...] }
  ▼
Vite Proxy → rewrites to Orders API
  │  POST /orders
  ▼
Orders API (.NET)
  │  Validate request
  │  Create Order entity with status="Pending"
  │  Calculate TotalAmount
  │  INSERT INTO "Orders" + "OrderItems"
  │  Log: "Order 5 created for Jane Developer with 3 items, total $249.97"
  │  Return 201 Created with order JSON
  ▼
React App shows success message:
  "Order #5 created! The Python fulfillment worker will process it shortly."
```

**What you'll see in the Aspire Dashboard:**
- **Trace**: web → orders-api → PostgreSQL (INSERT)
- **Log**: "Order 5 created for Jane Developer..."

### 4. Fulfillment Worker Processes Pending Orders

```
Python worker wakes up (every 10 seconds)
  │
  ▼
GET /orders?status=Pending → Orders API
  │  Returns list of pending orders
  ▼
For each pending order:
  │  Log: "Processing Order #5 for Jane Developer ($249.97)"
  │  Sleep 2 seconds (simulating work)
  │
  ▼
PUT /orders/5/fulfill → Orders API
  │  Updates status to "Fulfilled", sets FulfilledAt timestamp
  │  Log: "Order 5 fulfilled for Jane Developer"
  ▼
Python worker logs: "Order #5 fulfilled successfully!"
```

**What you'll see in the Aspire Dashboard:**
- **Trace**: fulfillment (Python) → orders-api → PostgreSQL
- **Structured Logs** (from orders-api): "Order 5 fulfilled for Jane Developer"
- **Console Logs** (from fulfillment): "Processing Order #5..."

### 5. User Sees Fulfilled Order

```
OrdersPage auto-refreshes every 5 seconds
  │
  ▼
React App → GET /api/orders/orders → Orders API → PostgreSQL
  │  Returns all orders (now with status="Fulfilled")
  ▼
React App updates the UI:
  Order #5: Status badge changes from "Pending" (purple) to "Fulfilled" (green)
  FulfilledAt timestamp appears
```

---

## Observability Flow

All observability flows through **OpenTelemetry** and the **Aspire Dashboard**:

```
                        ┌─────────────────────┐
                        │   Aspire Dashboard   │
                        │  (auto-started by    │
                        │   the AppHost)       │
                        └──────┬──────────────┘
                               │ receives OTLP data
                ┌──────────────┼──────────────────────┐
                │              │                      │
          ┌─────▼─────┐  ┌────▼──────┐  ┌────────────▼──┐
          │ .NET APIs  │  │  Python   │  │    Vite dev   │
          │ (auto via  │  │ (auto via │  │   server      │
          │  Service   │  │  OTEL env │  │ (no telemetry,│
          │ Defaults)  │  │  vars set │  │  but health   │
          │            │  │  by Aspire│  │  visible)     │
          └────────────┘  └───────────┘  └───────────────┘
```

- **.NET services**: OpenTelemetry is configured by `AddServiceDefaults()` in `ServiceDefaults/Extensions.cs`. Aspire injects `OTEL_EXPORTER_OTLP_ENDPOINT` automatically.
- **Python worker**: Aspire sets `OTEL_EXPORTER_OTLP_ENDPOINT` and `OTEL_PYTHON_LOGGING_AUTO_INSTRUMENTATION_ENABLED=true` automatically. For full trace propagation, you'd add `opentelemetry-api` to the Python service (the current demo relies on structured stdout logs which Aspire captures).
- **Vite frontend**: JavaScript in the browser doesn't send telemetry to OTLP by default, but Aspire tracks the Vite dev server process health and captures its console output.

---

## Database Schema

### catalogdb

```sql
Products
├── Id              (int, PK, auto-increment)
├── Name            (varchar 200, NOT NULL)
├── Description     (varchar 1000)
├── Price           (decimal 10,2)
├── Category        (varchar 100)
├── ImageUrl        (varchar 500)
└── StockQuantity   (int)
```

### ordersdb

```sql
Orders
├── Id              (int, PK, auto-increment)
├── CustomerName    (varchar 200, NOT NULL)
├── CustomerEmail   (varchar 200)
├── CreatedAt       (timestamp)
├── FulfilledAt     (timestamp, nullable)
├── Status          (varchar 50)     -- "Pending" or "Fulfilled"
└── TotalAmount     (decimal 10,2)

OrderItems
├── Id              (int, PK, auto-increment)
├── OrderId         (int, FK → Orders.Id)
├── ProductId       (int)
├── ProductName     (varchar 200)
├── UnitPrice       (decimal 10,2)
└── Quantity        (int)
```

Both schemas are created automatically via EF Core's `EnsureCreatedAsync()` on first startup. Product seed data (8 products) is inserted if the catalog is empty.
