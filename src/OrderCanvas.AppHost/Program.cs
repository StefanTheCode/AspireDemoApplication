// -----------------------------------------------------------------------
// OrderCanvas.AppHost - Program.cs
// -----------------------------------------------------------------------
// THIS IS THE HEART OF THE ASPIRE APPLICATION.
//
// This single file defines the entire distributed system:
//   - Infrastructure (PostgreSQL, Redis)
//   - Backend services (.NET APIs)
//   - Frontend (React + Vite, TypeScript)
//   - Background worker (Python)
//
// Every resource, dependency, and connection is declared here.
// When you run this project, Aspire:
//   1. Starts containers for PostgreSQL and Redis
//   2. Launches both .NET API services
//   3. Starts the Vite dev server for the React frontend
//   4. Runs the Python fulfillment worker
//   5. Wires connection strings, URLs, and environment variables automatically
//   6. Opens the Aspire Dashboard with logs, traces, metrics, and health for ALL services
//
// WITHOUT ASPIRE, you would need:
//   - A docker-compose.yml for PostgreSQL and Redis
//   - Manual connection strings copied into each service's appsettings.json
//   - Separate terminals for each service
//   - Hardcoded localhost:PORT URLs everywhere
//   - No unified dashboard for observability
// -----------------------------------------------------------------------

var builder = DistributedApplication.CreateBuilder(args);

// ======================================================================
// INFRASTRUCTURE RESOURCES
// ======================================================================
// Aspire models infrastructure as code. These lines create containerized
// PostgreSQL and Redis instances automatically - no docker-compose needed.

// PostgreSQL server with two databases: one for the Catalog, one for Orders.
// Aspire will inject the correct connection string into each service automatically.
var postgres = builder.AddPostgres("postgres");
var catalogDb = postgres.AddDatabase("catalogdb");
var ordersDb = postgres.AddDatabase("ordersdb");

// Redis for caching product lookups in the Catalog API.
// Aspire injects the Redis connection string into services that reference it.
var redis = builder.AddRedis("redis");

// ======================================================================
// .NET BACKEND SERVICES
// ======================================================================
// AddProject registers a .NET project as a resource.
// WithReference passes database/cache connections as environment variables.
// WaitFor ensures infrastructure is ready before the service starts.
// WithHttpHealthCheck tells the dashboard how to monitor this service.

// Catalog API - serves product data, uses PostgreSQL + Redis cache
var catalogApi = builder.AddProject<Projects.OrderCanvas_CatalogApi>("catalog-api")
    .WithReference(catalogDb)       // Injects PostgreSQL connection for catalog data
    .WithReference(redis)           // Injects Redis connection for caching
    .WaitFor(catalogDb)             // Don't start until the database is ready
    .WaitFor(redis)                 // Don't start until Redis is ready
    .WithHttpHealthCheck("/health");

// Orders API - creates and retrieves orders, uses its own PostgreSQL database
var ordersApi = builder.AddProject<Projects.OrderCanvas_OrdersApi>("orders-api")
    .WithReference(ordersDb)        // Injects PostgreSQL connection for order data
    .WaitFor(ordersDb)              // Don't start until the database is ready
    .WithHttpHealthCheck("/health");

// ======================================================================
// TYPESCRIPT FRONTEND (React + Vite)
// ======================================================================
// AddViteApp registers a Vite-based JavaScript/TypeScript project.
// Aspire runs 'npm install' and 'npm run dev' automatically.
// WithReference injects the API URLs as environment variables so
// the frontend knows where to send requests - no hardcoded localhost.
// WithExternalHttpEndpoints marks this as browser-accessible.

var frontend = builder.AddViteApp("web", "../ordercanvas-web")
    .WithReference(catalogApi)       // Injects CATALOG API url as env var
    .WithReference(ordersApi)        // Injects ORDERS API url as env var
    .WaitFor(catalogApi)             // Don't start until the API is healthy
    .WaitFor(ordersApi)
    .WithExternalHttpEndpoints();    // This is what users open in their browser

// ======================================================================
// PYTHON FULFILLMENT WORKER
// ======================================================================
// AddPythonApp registers a Python script as a resource.
// This proves that Aspire orchestrates ANY language, not just .NET.
// The Python worker polls the Orders API to process pending orders.
// Its logs and health are visible in the same Aspire Dashboard.

builder.AddPythonApp("fulfillment", "../ordercanvas-fulfillment", "main.py")
    .WithReference(ordersApi)        // Injects ORDERS API url so Python can call it
    .WaitFor(ordersApi);             // Don't start until Orders API is ready

// ======================================================================
// BUILD AND RUN
// ======================================================================
// This single line builds the dependency graph and starts everything.
// One command. One dashboard. All services. All languages.

builder.Build().Run();
