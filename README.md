# .NET 8 Microservices + Next.js (Production-Leaning)

This repository is a **distributed, microservices-based system** built with **.NET 8** and a **Next.js dashboard**. It demonstrates:

- **Strict microservice boundaries** (each service owns its own database)
- **API Gateway** routing using **YARP**
- **Event-driven communication** via **MassTransit**
  - **Production-style**: Azure Service Bus (set `ServiceBus__ConnectionString`)
  - **Local runnable default**: RabbitMQ (via Docker Compose)
- **Centralized logging** to **Seq** (Serilog)
- **Distributed tracing** to **Jaeger** (OpenTelemetry → OTLP → OTel Collector → Jaeger)
- **Resiliency** (Polly retry/circuit breaker; MassTransit retry/circuit breaker)
- **Health checks** for each service

## Repo layout

- Backend
  - `src/gateway/ApiGateway/` (YARP API Gateway)
  - `src/services/IdentityService/`
  - `src/services/ProductService/`
  - `src/services/OrderService/`
  - `src/services/NotificationService/`
  - `src/building-blocks/Contracts/` (integration message contracts only)
- Frontend
  - `src/web/dashboard/` (Next.js UI consuming the gateway)
- Local runtime
  - `docker-compose.yml`
  - `infra/otel-collector/otel-collector-config.yml`

## Prereqs

- **Docker Desktop** (required to run the full system locally)
- **.NET SDK 8**
- **Node 18** (for the dashboard)

## Quick start (local, fully distributed)

From the repo root:

```bash
dotnet build Microservices.sln -c Release
docker compose up --build
```

Then in another terminal:

```bash
cd src/web/dashboard
npm install
NEXT_PUBLIC_API_BASE_URL=http://localhost:5000 npm run dev
```

Open:

- **Dashboard**: `http://localhost:3000`
- **Gateway**: `http://localhost:5000`
- **Seq logs**: `http://localhost:5341`
- **Jaeger traces**: `http://localhost:16686`
- **RabbitMQ management**: `http://localhost:15672` (user/pass: `guest` / `guest`)

## Ports

- **API Gateway**: `5000` → container `8080`
- **Identity Service**: `5001` → container `8080`
- **Product Service**: `5002` → container `8080`
- **Order Service**: `5003` → container `8080`
- **Notification Service**: `5004` → container `8080`
- **Seq**: `5341`
- **Jaeger**: `16686`
- **OTLP**: `4317` (gRPC), `4318` (HTTP)
- **RabbitMQ**: `5672` (AMQP), `15672` (UI)
- **Postgres** (mapped to host):
  - Identity: `5433`
  - Product: `5434`
  - Order: `5435`
  - Notification: `5436`

## Gateway routing

The gateway maps route prefixes and removes them before proxying:

- `/identity/*` → Identity Service
- `/products/*` → Product Service
- `/orders/*` → Order Service
- `/notifications/*` → Notification Service

## End-to-end test flow (cURL)

### 1) Register a user (Identity → publishes `UserRegistered`)

```bash
curl -sS -X POST http://localhost:5000/identity/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"demo2@example.com","password":"Password123!"}'
```

### 2) List products (Product)

```bash
curl -sS http://localhost:5000/products/api/products
```

### 3) Create a product (Product → publishes `ProductCreated`)

```bash
curl -sS -X POST http://localhost:5000/products/api/products \
  -H "Content-Type: application/json" \
  -d '{"name":"Mouse","price":49.99}'
```

### 4) Place an order (Order → Polly-protected downstream check + publishes `OrderPlaced`)

```bash
curl -sS -X POST http://localhost:5000/orders/api/orders \
  -H "Content-Type: application/json" \
  -d '{
    "userId":"00000000-0000-0000-0000-000000000000",
    "lines":[{"productId":"00000000-0000-0000-0000-000000000000","quantity":1,"unitPrice":49.99}]
  }'
```

Use real IDs returned from earlier calls (or use the dashboard UI).

## Messaging transports

### Local (default): RabbitMQ

If `ServiceBus__ConnectionString` is **not** set, each service uses RabbitMQ:

- Host: `rabbitmq`
- Username/Password: `guest` / `guest`

### Production-style: Azure Service Bus

Set `ServiceBus__ConnectionString` for each service (env var `ServiceBus__ConnectionString`) and they will switch to Azure Service Bus.

## Health checks

Each API exposes:

- `/health/live`
- `/health/ready` (includes DB readiness via Npgsql health checks)

Through the gateway:

- `http://localhost:5000/products/health/ready`
- `http://localhost:5000/orders/health/ready`
- etc.

## Troubleshooting

- **Docker errors**: Make sure Docker Desktop is running (`docker ps` should work).
- **DB migration failures**: clear volumes and re-run:

```bash
docker compose down -v
docker compose up --build
```

- **Node/Next issues**: the dashboard is pinned to **Next 14** for Node 18 compatibility.

