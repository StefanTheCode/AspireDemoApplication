# OrderCanvas - Aspire Distributed Application Demo

A realistic, beginner-friendly distributed application that demonstrates **why Aspire exists** and **what it gives you**.

OrderCanvas is a small order and fulfillment platform built with:
- **.NET AppHost** - the orchestrator that defines the entire system
- **Catalog API** (.NET) - serves product data from PostgreSQL with Redis caching
- **Orders API** (.NET) - creates and manages orders in PostgreSQL
- **Web Frontend** (React + TypeScript + Vite) - browser UI for browsing and ordering
- **Fulfillment Worker** (Python) - background service that processes pending orders
- **PostgreSQL** - relational database (containerized by Aspire)
- **Redis** - cache layer (containerized by Aspire)

---

## What Is Aspire?

**Aspire is a code-first orchestration layer for distributed applications.**

Instead of manually wiring together Docker Compose files, connection strings, environment variables, multiple terminals, and ad-hoc observability tools, you describe your entire system - services, infrastructure, and dependencies - in a single place (the AppHost). Aspire then:

1. **Starts everything** with one command
2. **Wires connections** automatically (database URLs, cache connections, service endpoints)
3. **Provides a unified dashboard** with logs, traces, metrics, and health for all services
4. **Supports multiple languages** - the orchestrator is .NET, but the services can be .NET, TypeScript, Python, or anything else

### Why the AppHost Is .NET

This demo uses a **.NET AppHost** because it's the most mature and feature-complete Aspire host today. However, Aspire also supports a **TypeScript AppHost** for teams that prefer the JavaScript/TypeScript toolchain. The key insight: **the orchestrator's language is independent of the services' languages**. This demo orchestrates .NET, TypeScript, and Python services from a single .NET AppHost.

---

## Architecture

```
┌─────────────────────────────────────────────────────────────────────┐
│                     OrderCanvas.AppHost (.NET)                      │
│                  One place to define the whole system                │
│                                                                     │
│   ┌──────────┐   ┌───────┐   ┌───────────┐   ┌──────────────────┐  │
│   │PostgreSQL│   │ Redis │   │Catalog API│   │   Orders API     │  │
│   │(container)│  │(cont.)│   │  (.NET)   │   │    (.NET)        │  │
│   └────┬─────┘   └───┬───┘   └─────┬─────┘   └──────┬───────────┘  │
│        │             │             │                 │               │
│   ┌────┴─────┐  ┌────┴────┐  ┌────┴─────┐   ┌──────┴────────────┐  │
│   │catalogdb │  │  cache  │  │ products │   │ orders, items     │  │
│   │ordersdb  │  │         │  │  cached  │   │                   │  │
│   └──────────┘  └─────────┘  └──────────┘   └───────────────────┘  │
│                                                                     │
│   ┌──────────────────────┐   ┌──────────────────────────────────┐   │
│   │      Web (React)     │   │  Fulfillment Worker (Python)    │   │
│   │  Calls Catalog API   │   │  Polls Orders API for pending   │   │
│   │  Calls Orders API    │   │  Marks orders as fulfilled      │   │
│   └──────────────────────┘   └──────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────┘
```

### Service List

| Service | Language | Role | Port |
|---------|----------|------|------|
| AppHost | C# (.NET) | Orchestrates everything | Aspire Dashboard |
| Catalog API | C# (.NET) | Product catalog with caching | Auto-assigned |
| Orders API | C# (.NET) | Order management | Auto-assigned |
| Web Frontend | TypeScript (React) | Browser UI | Auto-assigned |
| Fulfillment Worker | Python | Background order processing | N/A (no HTTP) |
| PostgreSQL | Container | Databases for catalog and orders | Auto-assigned |
| Redis | Container | Cache for product lookups | Auto-assigned |

### How Services Relate

- **Web Frontend** → calls **Catalog API** (browse products) and **Orders API** (place orders)
- **Catalog API** → reads from **PostgreSQL** (catalog database) via **Redis** (cache)
- **Orders API** → reads/writes to **PostgreSQL** (orders database)
- **Fulfillment Worker** → polls **Orders API** for pending orders, marks them fulfilled
- **AppHost** → defines and wires ALL of the above

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (10.0 or later)
- [Node.js](https://nodejs.org/) (v18 or later)
- [Python](https://www.python.org/downloads/) (3.10 or later)
- [Docker](https://www.docker.com/products/docker-desktop/) (for PostgreSQL and Redis containers)

### Verify your setup

```bash
dotnet --version      # Should show 10.x
node --version        # Should show v18+ or v22+
python --version      # Should show 3.10+
docker --version      # Docker Desktop running
```

---

## How to Run

**One command starts everything:**

```bash
# From the repository root
dotnet run --project src/OrderCanvas.AppHost
```

That's it. Aspire will:
1. Pull and start PostgreSQL and Redis containers
2. Create the `catalogdb` and `ordersdb` databases
3. Start the Catalog API and Orders API (with auto-injected connection strings)
4. Run `npm install` and `npm run dev` for the React frontend
5. Create a Python virtual environment, install requirements, and run the worker
6. Open the Aspire Dashboard in your browser

### What You'll See

The terminal will show a **Dashboard URL** - click it. The Aspire Dashboard shows all 7 resources (postgres, redis, catalog-api, orders-api, web, fulfillment, plus installer/venv resources) with live status.

---

## What to Click and Test First

### 1. Open the Web Frontend
Click the **web** endpoint in the Aspire Dashboard (or the URL shown in the terminal). You'll see the product catalog.

### 2. Browse Products
The product list loads from the Catalog API. On first load, this is a **cache miss** - the API queries PostgreSQL and stores the result in Redis. Reload within 30 seconds and it's a **cache hit** (faster, no DB query).

### 3. Place an Order
Add products to the cart, fill in your name and email, and click "Place Order". This sends a POST request to the Orders API, which saves it to PostgreSQL with status "Pending".

### 4. Watch the Fulfillment Worker
Switch to the **Orders** page. Within ~10 seconds, the Python fulfillment worker picks up the pending order, simulates processing, and calls the Orders API to mark it as "Fulfilled". The page auto-refreshes so you can watch the status change.

### 5. Inspect the Aspire Dashboard
- **Structured Logs**: See logs from all services in one place - filter by service
- **Traces**: Click a trace to see the full distributed request flow (Browser → API → Database)
- **Resources**: See health status of all services
- **Console Logs**: See the Python worker's output in real-time

---

## What to Observe in the Aspire Dashboard

| What to Look For | Where | What It Proves |
|---|---|---|
| All services running with green status | Resources tab | One-command startup works |
| "Cache HIT" / "Cache MISS" logs from catalog-api | Structured Logs | Redis caching is working |
| Python worker logs: "Processing Order #X" | Console / Structured Logs | Non-.NET service is orchestrated |
| Distributed trace from web → orders-api → PostgreSQL | Traces tab | Cross-service tracing works |
| Health checks passing for all services | Resources tab | Automatic health monitoring |

---

## Where Aspire Helps the Most

### vs. Docker Compose + Manual Startup

| Concern | Without Aspire | With Aspire |
|---------|---------------|-------------|
| **Starting the system** | `docker-compose up`, then `dotnet run` × 2, `npm run dev`, `python main.py` in 5 terminals | `dotnet run --project src/OrderCanvas.AppHost` |
| **Connection strings** | Copy-paste PostgreSQL URLs into each service's config | Declared once in AppHost, injected automatically |
| **Service URLs** | Hardcode `http://localhost:5100` everywhere | Aspire injects correct URLs via environment variables |
| **Seeing all logs** | Tab between 5+ terminal windows | Aspire Dashboard - unified, filterable |
| **Distributed tracing** | Install Jaeger/Zipkin, configure each service | Built-in - every call is traced automatically |
| **Health checks** | Curl each service manually | Dashboard shows live health for all services |
| **Adding a new service** | Update docker-compose, add env vars, document ports | Add one line in the AppHost |

---

## Key Beginner Takeaways

1. **One AppHost defines the whole system** - services, databases, caches, and their relationships
2. **The AppHost is the control plane, not the data plane** - it's .NET, but it orchestrates any language
3. **Infrastructure is code** - `AddPostgres()`, `AddRedis()` replace Docker Compose for local dev
4. **Configuration is injected** - no more copying connection strings between config files
5. **Service discovery replaces hardcoded URLs** - services reference each other by name
6. **Observability is built in** - logs, traces, metrics, and health checks work out of the box
7. **Mixed-language orchestration is real** - .NET, TypeScript, and Python in the same dashboard
8. **The AppHost could later be migrated** - Aspire also supports a TypeScript AppHost, keeping all the same concepts while using a different orchestrator language

---

## Project Structure

```
OrderCanvas/
├── OrderCanvas.sln                           # .NET Solution
├── src/
│   ├── OrderCanvas.AppHost/                  # Aspire orchestrator
│   │   ├── Program.cs                        # THE file that defines the whole system
│   │   └── OrderCanvas.AppHost.csproj
│   ├── OrderCanvas.ServiceDefaults/          # Shared telemetry/health/discovery config
│   │   ├── Extensions.cs
│   │   └── OrderCanvas.ServiceDefaults.csproj
│   ├── OrderCanvas.CatalogApi/               # Product catalog API
│   │   ├── Program.cs
│   │   ├── Models/Product.cs
│   │   ├── Data/CatalogDbContext.cs
│   │   ├── Data/SeedData.cs
│   │   └── Endpoints/ProductEndpoints.cs
│   ├── OrderCanvas.OrdersApi/                # Order management API
│   │   ├── Program.cs
│   │   ├── Models/Order.cs, OrderItem.cs
│   │   ├── Data/OrdersDbContext.cs
│   │   ├── Data/SeedData.cs
│   │   └── Endpoints/OrderEndpoints.cs
│   ├── ordercanvas-web/                      # React + Vite frontend
│   │   ├── src/
│   │   │   ├── App.tsx
│   │   │   ├── api/client.ts
│   │   │   └── pages/CatalogPage.tsx, OrdersPage.tsx
│   │   ├── package.json
│   │   └── vite.config.ts
│   └── ordercanvas-fulfillment/              # Python worker
│       ├── main.py
│       └── requirements.txt
├── docs/
│   ├── architecture.md
│   ├── aspire-benefits.md
│   └── walkthrough.md
└── README.md
```

---

## Further Documentation

- [docs/architecture.md](docs/architecture.md) - detailed architecture, dependency graph, request flows
- [docs/aspire-benefits.md](docs/aspire-benefits.md) - concrete before-vs-after comparison
- [docs/walkthrough.md](docs/walkthrough.md) - step-by-step beginner walkthrough

---

## License

This is a learning demo. Use it however you like.
