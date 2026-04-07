# OrderCanvas - Step-by-Step Beginner Walkthrough

This walkthrough guides you through running OrderCanvas and exploring every feature that Aspire provides. Follow each step in order.

---

## Prerequisites

Before you begin, make sure you have:

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 18+](https://nodejs.org/)
- [Python 3.10+](https://www.python.org/downloads/)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) - running

Verify with:
```bash
dotnet --version      # 10.x
node --version        # v18+ or v22+
python --version      # 3.10+
docker --version      # Docker Desktop running
```

---

## Step 1: Run the App

Open a terminal in the repository root and run:

```bash
dotnet run --project src/OrderCanvas.AppHost
```

**What happens behind the scenes:**

1. Aspire reads `Program.cs` in the AppHost - this is the orchestration graph
2. Docker containers start for PostgreSQL and Redis
3. PostgreSQL databases `catalogdb` and `ordersdb` are created
4. The Catalog API starts (with auto-injected PostgreSQL + Redis connections)
5. The Orders API starts (with auto-injected PostgreSQL connection)
6. `npm install` runs in the frontend folder, then `npm run dev` starts the Vite dev server
7. A Python virtual environment is created, `pip install -r requirements.txt` runs, then `main.py` starts
8. The Aspire Dashboard launches

**Within 30–60 seconds, you'll see a Dashboard URL in the terminal.**

Click it - this opens the Aspire Dashboard.

---

## Step 2: Inspect the Dashboard

The Aspire Dashboard shows all resources in the **Resources** tab:

| Resource | Type | What to look for |
|----------|------|-----------------|
| `postgres` | Container | Running (green) |
| `redis` | Container | Running (green) |
| `catalog-api` | Project | Running, health check passing |
| `orders-api` | Project | Running, health check passing |
| `web` | Vite App | Running |
| `fulfillment` | Python | Running |

You may also see helper resources like `fulfillment-venv-creator` and `fulfillment-installer` - these are temporary resources Aspire uses to set up the Python environment. They complete and stop.

**Key insight:** All 7+ resources were started by a single `dotnet run` command. They share the same dashboard. This is what "centralized orchestration" means.

---

## Step 3: Browse Products

1. In the Dashboard **Resources** tab, find the `web` resource
2. Click its HTTP endpoint URL (it will look like `http://localhost:XXXXX`)
3. The browser opens the OrderCanvas frontend

You should see a grid of **8 products** (keyboards, monitors, desks, etc.).

**What just happened:**
- React loaded in the browser
- It fetched `GET /api/catalog/products`
- The Vite dev server proxied this to the Catalog API
- The Catalog API checked Redis → **cache MISS** (first request)
- It queried PostgreSQL for all products
- It stored the result in Redis (30-second TTL)
- The products were returned to the browser

---

## Step 4: Create an Order

1. On the Products page, click **"Add to Cart"** on 2–3 products
2. A cart section appears at the bottom
3. Enter a name (e.g., "Jane Developer") and email (e.g., "jane@example.com")
4. Click **"Place Order"**

You'll see a green success message:
> "Order #1 created successfully! The Python fulfillment worker will process it shortly."

**What just happened:**
- React sent `POST /api/orders/orders` with the cart items
- The Vite proxy forwarded it to the Orders API
- The Orders API saved the order to PostgreSQL with status `"Pending"`
- The order was returned with an ID

---

## Step 5: Inspect Logs

1. Go back to the **Aspire Dashboard**
2. Click the **Structured Logs** tab
3. You should see logs from multiple services:

| Source | Log Message |
|--------|------------|
| `catalog-api` | "Cache MISS for products:all - querying database" |
| `catalog-api` | "Cache HIT for products:all" (if you reloaded products) |
| `orders-api` | "Order 1 created for Jane Developer with 3 items, total $449.97" |
| `fulfillment` | "Found 1 pending order(s) to fulfill" |
| `fulfillment` | "Processing Order #1 for Jane Developer ($449.97)" |
| `fulfillment` | "Order #1 fulfilled successfully!" |

**Key insight:** Logs from .NET APIs, the Python worker, and infrastructure all appear in one place. No tabbing between terminals. You can filter by service, log level, or search for keywords.

---

## Step 6: Inspect Traces

1. In the Aspire Dashboard, click the **Traces** tab
2. You'll see distributed traces - each represents a request path through the system
3. Find a trace that shows `catalog-api` or `orders-api`
4. Click it to expand the trace view

**Example traces you'll see:**

**Product listing trace:**
```
web (Vite proxy)
  └── catalog-api: GET /products
        ├── Redis: GET products:all (cache miss)
        ├── PostgreSQL: SELECT * FROM Products
        └── Redis: SET products:all (cache store)
```

**Order creation trace:**
```
web (Vite proxy)
  └── orders-api: POST /orders
        └── PostgreSQL: INSERT INTO Orders, OrderItems
```

**Fulfillment trace:**
```
fulfillment (Python)
  ├── orders-api: GET /orders?status=Pending
  │     └── PostgreSQL: SELECT * FROM Orders WHERE Status = 'Pending'
  └── orders-api: PUT /orders/1/fulfill
        └── PostgreSQL: UPDATE Orders SET Status = 'Fulfilled'
```

**Key insight:** Traces flow across service boundaries - from Python to .NET to PostgreSQL. This is **distributed tracing** and Aspire configures it automatically.

---

## Step 7: Inspect Health

1. In the Aspire Dashboard **Resources** tab, look at the **State** column
2. Services with health checks show detailed health status
3. `catalog-api` and `orders-api` have HTTP health checks at `/health` and `/alive`

You can also call the health endpoints directly:
- `http://localhost:{catalog-api-port}/health`
- `http://localhost:{orders-api-port}/health`

**Key insight:** Health checks are configured by `AddServiceDefaults()` and mapped by `MapDefaultEndpoints()`. The AppHost adds `WithHttpHealthCheck("/health")` to monitor services. All of this is automatic.

---

## Step 8: Inspect Cache Behavior

1. In the browser, reload the Products page
2. Go to **Structured Logs** in the dashboard
3. Filter by `catalog-api`

**First load (or after 30 seconds):**
- You'll see: `"Cache MISS for products:all - querying database"`
- The trace shows database + Redis calls

**Second load (within 30 seconds):**
- You'll see: `"Cache HIT for products:all"`
- The trace shows only a Redis GET call - **no database query**
- The response is faster

**To force a cache miss:** Wait 30 seconds (the TTL) and reload.

**Key insight:** Redis caching is wired automatically by Aspire. The Catalog API calls `builder.AddRedisDistributedCache("redis")` and the connection is injected from the AppHost's `AddRedis("redis")` - no connection string configuration needed.

---

## Step 9: Inspect Python Worker Activity

1. In the Aspire Dashboard, find the `fulfillment` resource
2. Click it to see its console logs
3. Or go to **Structured Logs** and filter by source

You should see a repeating cycle:

```
OrderCanvas Fulfillment Worker starting
Orders API URL: https://localhost:XXXXX
No pending orders found. Waiting...
No pending orders found. Waiting...    ← until you place an order
Found 1 pending order(s) to fulfill
Processing Order #1 for Jane Developer ($449.97)
Order #1 fulfilled successfully!
Fulfillment cycle complete - processed 1 order(s)
No pending orders found. Waiting...    ← back to polling
```

**Key insight:** The Python worker is a first-class citizen in the Aspire application. It:
- Receives environment variables from Aspire (the Orders API URL)
- Has its virtual environment and dependencies managed by Aspire
- Has its logs visible in the same dashboard
- Has its HTTP calls traceable in the same trace view
- Proves that Aspire orchestrates any language, not just .NET

---

## What to Try Next

1. **Create multiple orders** and watch the Python worker process them one by one
2. **Stop the Orders API** in the dashboard and watch the Python worker log connection errors, then recover when you restart it
3. **Look at the AppHost Program.cs** - every resource and relationship is declared there
4. **Compare to docker-compose** - read [docs/aspire-benefits.md](aspire-benefits.md) for a side-by-side comparison
5. **Add a new service** - try adding another .NET or Python service to the AppHost and see how easy it is

---

## Beginner Takeaway

After completing this walkthrough, you should understand:

> **"Aspire gives me one place to model the app (the AppHost), one way to run everything (`dotnet run`), easier service wiring (no manual connection strings), mixed-runtime support (.NET + TypeScript + Python), and built-in local observability (the Dashboard)."**

The AppHost is written in .NET today, but the same concepts (resource modeling, dependency references, environment injection, service discovery) could be expressed in a TypeScript AppHost - the distributed system design stays the same.
