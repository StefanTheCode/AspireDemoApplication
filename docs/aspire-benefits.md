# OrderCanvas - Aspire Benefits: Before vs. After

This document provides a concrete comparison of building and running a distributed application **without Aspire** versus **with Aspire**.

---

## 1. Startup Complexity

### Without Aspire

You need **5+ terminals** and a Docker Compose file:

```bash
# Terminal 1: Start infrastructure
docker-compose up -d   # Requires a docker-compose.yml you wrote manually

# Terminal 2: Catalog API
cd src/OrderCanvas.CatalogApi
dotnet run

# Terminal 3: Orders API
cd src/OrderCanvas.OrdersApi
dotnet run

# Terminal 4: Frontend
cd src/ordercanvas-web
npm install && npm run dev

# Terminal 5: Python worker
cd src/ordercanvas-fulfillment
python -m venv .venv
.venv/Scripts/activate   # or source .venv/bin/activate on Mac/Linux
pip install -r requirements.txt
python main.py
```

You also need `docker-compose.yml`:

```yaml
# You wrote this by hand and keep it in sync with your app
version: '3.8'
services:
  postgres:
    image: postgres:17
    environment:
      POSTGRES_PASSWORD: mysecretpassword
    ports:
      - "5432:5432"
    volumes:
      - pgdata:/var/lib/postgresql/data

  redis:
    image: redis:7
    ports:
      - "6379:6379"

volumes:
  pgdata:
```

**Problems:**
- You forgot to start Redis? Your Catalog API crashes.
- Port 5432 already in use? You debug for 10 minutes.
- Forgot to create the databases? Another error to track down.
- New developer joins the team? They do all of this from scratch.

### With Aspire

```bash
# That's it. Everything starts. One terminal.
dotnet run --project src/OrderCanvas.AppHost
```

**What happens:**
- PostgreSQL and Redis containers start automatically
- Databases are created
- Both .NET APIs launch with correct connection strings
- `npm install` + `npm run dev` runs for the frontend
- Python venv is created, dependencies installed, worker starts
- Aspire Dashboard opens with live status for everything

---

## 2. Service Wiring (Connection Strings & URLs)

### Without Aspire

Each service needs manual configuration:

**`src/OrderCanvas.CatalogApi/appsettings.json`:**
```json
{
  "ConnectionStrings": {
    "catalogdb": "Host=localhost;Port=5432;Database=catalogdb;Username=postgres;Password=mysecretpassword"
  },
  "Redis": {
    "ConnectionString": "localhost:6379"
  }
}
```

**`src/OrderCanvas.OrdersApi/appsettings.json`:**
```json
{
  "ConnectionStrings": {
    "ordersdb": "Host=localhost;Port=5432;Database=ordersdb;Username=postgres;Password=mysecretpassword"
  }
}
```

**`src/ordercanvas-web/.env`:**
```env
VITE_CATALOG_API_URL=http://localhost:5100
VITE_ORDERS_API_URL=http://localhost:5200
```

**`src/ordercanvas-fulfillment/.env`:**
```env
ORDERS_API_URL=http://localhost:5200
```

**Problems:**
- Change the PostgreSQL password? Update it in 3 places.
- Change a port? Update it in every service that references it.
- Different passwords on CI vs. local? More config files.
- Forgot to create `ordersdb`? Silent failure.

### With Aspire

Everything is declared once in `Program.cs`:

```csharp
var postgres = builder.AddPostgres("postgres");
var catalogDb = postgres.AddDatabase("catalogdb");
var ordersDb = postgres.AddDatabase("ordersdb");
var redis = builder.AddRedis("redis");

builder.AddProject<Projects.OrderCanvas_CatalogApi>("catalog-api")
    .WithReference(catalogDb)   // Connection string injected automatically
    .WithReference(redis);      // Redis connection injected automatically

builder.AddProject<Projects.OrderCanvas_OrdersApi>("orders-api")
    .WithReference(ordersDb);   // Connection string injected automatically
```

**Zero config files. Zero hardcoded strings. Zero manual port management.**

Services use the connection name (e.g., `"catalogdb"`) and Aspire resolves the actual connection string at runtime - including auto-generated passwords.

---

## 3. Local Debugging

### Without Aspire

When something breaks:

1. Check which terminal has the error → tab through 5 windows
2. Check if the database is running → `docker ps`
3. Check if the connection string is correct → open config file
4. Check if the port matches → compare config across services
5. Check if the order of startup was right → did you start the DB before the API?

**Correlating a request across services:**
- Look at timestamps in Terminal 2 (Catalog API)
- Look at timestamps in Terminal 3 (Orders API)
- Look at timestamps in Terminal 5 (Python worker)
- Try to mentally correlate them
- Give up and add more logging

### With Aspire

1. Open the **Aspire Dashboard** (it's already open)
2. Click **Structured Logs** → filter by service → see the error
3. Click **Traces** → see the full distributed request path
4. Click a span → see exactly which service, which endpoint, which duration
5. Check **Resources** → see if a dependency is down (red status)

**One place. All services. Full correlation.**

---

## 4. Observability

### Without Aspire

To get logs, traces, and metrics across services, you need:

1. **Install OpenTelemetry** in each .NET service (multiple NuGet packages)
2. **Configure exporters** (decide on Jaeger? Zipkin? OTLP?)
3. **Run a collector** (another container in docker-compose)
4. **Run a UI** (Jaeger UI? Grafana? another container)
5. **Configure Python** (install opentelemetry-python, configure exporters)
6. **Configure the frontend** (install browser tracing SDK)

This adds ~20 lines of setup code per service, 2 more containers, and significant configuration.

### With Aspire

```csharp
// In each .NET service - one line:
builder.AddServiceDefaults();
```

That's it. `AddServiceDefaults()` configures:
- OpenTelemetry logging with structured messages
- Metrics (ASP.NET Core, HTTP client, runtime)
- Distributed tracing (ASP.NET Core, HTTP client)
- OTLP exporter (automatically pointed at the Aspire Dashboard)

For Python, Aspire automatically sets `OTEL_EXPORTER_OTLP_ENDPOINT` and `OTEL_PYTHON_LOGGING_AUTO_INSTRUMENTATION_ENABLED=true` - no Python-side configuration needed.

The **Aspire Dashboard** is built in. No extra containers. No extra config.

---

## 5. Mixed-Language / Mixed-Runtime Orchestration

### Without Aspire

Docker Compose can run any container, but:
- You write Dockerfiles for every service (even for local dev)
- No unified health checks
- No correlated logging across languages
- No service discovery - you hardcode URLs
- Adding a new service = edit docker-compose.yml + add env vars + document ports

### With Aspire

```csharp
// .NET service
builder.AddProject<Projects.OrderCanvas_CatalogApi>("catalog-api");

// TypeScript frontend
builder.AddViteApp("web", "../ordercanvas-web");

// Python worker
builder.AddPythonApp("fulfillment", "../ordercanvas-fulfillment", "main.py");
```

All three appear in the same dashboard. All get environment variables injected. All have health monitoring. All can reference each other with `WithReference()`.

**No Dockerfiles needed for local development. No manual port management. One graph, one dashboard, any language.**

---

## Summary Table

| Concern | Without Aspire | With Aspire |
|---------|---------------|-------------|
| Start the whole system | 5+ terminals, manual order | `dotnet run` (one command) |
| Connection strings | Copied into each service's config | Declared once, injected automatically |
| Service URLs | Hardcoded `localhost:PORT` | Aspire injects via environment variables |
| Port conflicts | Debug manually | Aspire assigns ports automatically |
| Database creation | Manual SQL or scripts | `AddDatabase()` handles it |
| See all logs | Tab between terminals | Aspire Dashboard (unified) |
| Distributed traces | Install Jaeger + configure manually | Built-in, zero config |
| Health monitoring | `curl localhost:port/health` per service | Dashboard shows all services |
| Add a new service | Edit docker-compose, add env vars, document | One line in AppHost |
| Python + .NET + TypeScript | Separate tooling for each | Single orchestration graph |
| Onboard a new developer | Long README, multiple setup steps | `dotnet run` and you're done |
