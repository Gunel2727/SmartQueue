# SmartQueue API

A simple queue management REST API for a small service center. Customers join a queue, an operator calls the next customer, and the system keeps track of everyone's status and position.

Built with **ASP.NET Core (.NET 8)**, **Entity Framework Core** and **PostgreSQL 16**, and runs with a single `docker compose` command.

## Features

- Add a customer to the queue
- List all waiting customers (FIFO order)
- Get a customer and their position in the queue
- Call the next customer (`/next`), safe under concurrent requests
- Remove a customer from the queue

## Tech Stack

- .NET 8 / ASP.NET Core Web API (controller-based)
- Entity Framework Core 8 with Npgsql, code-first migrations
- PostgreSQL 16
- Swagger / OpenAPI
- Docker and Docker Compose

## Architecture

A single project with a simple layered structure:

```
Controller  ->  Service  ->  DbContext (EF Core)  ->  PostgreSQL
```

- **Controllers:** receive HTTP requests and return status codes. No business logic.
- **Services:** all queue rules live here (`IQueueService` / `QueueService`).
- **Data:** `AppDbContext`, entity configuration and migrations.
- **DTOs:** request/response models. Entities are never returned directly.
- **Middleware:** global exception handling that returns `ProblemDetails` (RFC 7807) JSON.

```
src/SmartQueue.Api/
├── Controllers/    QueueController
├── Services/       IQueueService, QueueService
├── Data/           AppDbContext, Migrations
├── Entities/       Customer
├── Enums/          CustomerStatus
├── DTOs/           CreateCustomerRequest, CustomerResponse, QueuePositionResponse
├── Exceptions/     NotFoundException
├── Middleware/     ExceptionHandlingMiddleware
└── Program.cs
```

I chose a layered structure instead of Clean Architecture on purpose: for a service of this size, separate Domain/Application/Infrastructure projects would add complexity without real benefit. Business logic is isolated in the service layer, so moving to a heavier architecture later would be straightforward.

## Getting Started

**Requirements:** Docker and Docker Compose.

```bash
git clone https://github.com/Gunel2727/SmartQueue.git
cd SmartQueue
docker compose up --build
```

This starts PostgreSQL and the API. Database migrations are applied automatically when the API starts.

- Swagger UI: http://localhost:8080/swagger
- API base URL: http://localhost:8080/api/queue

To stop everything: `docker compose down` (add `-v` to also delete the database volume).

> **Notes**
> - PostgreSQL is published on host port `5433`. If that port is already used on your machine, change the left side of the port mapping in `docker-compose.yml`.
> - The compose file sets `ASPNETCORE_ENVIRONMENT=Development` so that Swagger is available. The database password in `docker-compose.yml` is a demo value for local use only.

## API Endpoints

Base path: `/api/queue`

| Method | URL | Description | Success | Errors |
|--------|-----|-------------|---------|--------|
| POST | `/api/queue` | Add a new customer to the queue | `201 Created` (with `Location` header) | `400` invalid name |
| GET | `/api/queue` | List all waiting customers, oldest first | `200 OK` | - |
| GET | `/api/queue/{id}` | Get a customer and their queue position | `200 OK` | `404` not found |
| POST | `/api/queue/next` | Call the next customer | `200 OK` | `404` queue is empty |
| DELETE | `/api/queue/{id}` | Remove a customer | `204 No Content` | `404` not found |

### Customer model

| Field | Description |
|-------|-------------|
| `id` | Integer, auto-generated |
| `name` | Customer name (required, max 100 characters) |
| `createdAt` | UTC time the customer joined the queue |
| `status` | `Waiting`, `Serving` or `Completed` |

### Examples

**Add a customer**

```bash
curl -X POST http://localhost:8080/api/queue \
  -H "Content-Type: application/json" \
  -d '{"name": "Ali"}'
```

```json
{
  "id": 1,
  "name": "Ali",
  "status": "Waiting",
  "createdAt": "2026-12-08T16:00:00Z"
}
```

**List waiting customers**

```bash
curl http://localhost:8080/api/queue
```

**Get a customer and their position**

```bash
curl http://localhost:8080/api/queue/1
```

```json
{
  "id": 1,
  "name": "Ali",
  "status": "Waiting",
  "position": 1
}
```

`position` is the customer's place among waiting customers (1 = next in line). It is `null` when the customer is not `Waiting`.

**Call the next customer**

```bash
curl -X POST http://localhost:8080/api/queue/next
```

```json
{
  "id": 1,
  "name": "Ali",
  "status": "Serving",
  "createdAt": "2026-12-08T16:00:00Z"
}
```

If nobody is waiting, the API returns `404` with a `ProblemDetails` body.

**Remove a customer**

```bash
curl -X DELETE http://localhost:8080/api/queue/1
```

### Error format

All errors use the standard `ProblemDetails` JSON format:

```json
{
  "status": 404,
  "title": "Not Found",
  "detail": "Customer with id 99 was not found."
}
```

## Behavior and Design Decisions

- **Queue order:** FIFO by `createdAt`, with `id` as the tie-breaker.
- **`/next` rule:** the customer currently `Serving` (if any) becomes `Completed`, then the oldest `Waiting` customer becomes `Serving`. So at most one customer is `Serving` at any time.
- **Empty queue:** `/next` returns `404` when nobody is waiting. If a customer was being served, they are still marked `Completed`.
- **Deleting a customer:** the row is physically deleted, whatever the status (including `Serving`). Afterwards `GET /api/queue/{id}` returns `404`.
- **Validation:** an empty or too long name (over 100 characters) returns `400`.

## Database

PostgreSQL 16, accessed through EF Core (code-first). Migrations live in `src/SmartQueue.Api/Data/Migrations` and are applied automatically at startup.

**Table `Customers`**

| Column | Type | Notes |
|--------|------|-------|
| `Id` | integer | Primary key, identity |
| `Name` | varchar(100) | Required |
| `Status` | text | Stored as a readable string: `Waiting`, `Serving`, `Completed` |
| `CreatedAt` | timestamp | UTC |
| `ServedAt` | timestamp, nullable | Set when the customer starts being served |
| `CompletedAt` | timestamp, nullable | Set when the customer is completed |

**Index:** `(Status, CreatedAt, Id)`, so the oldest waiting customer and a customer's position can be found without scanning the whole table.

**Why PostgreSQL:** it is a real multi-connection database, which makes the concurrency problem below real instead of hypothetical, and it provides advisory locks that solve it cleanly.

## The `/next` Concurrency Problem

### The problem

Calling the next customer is not a single step. It reads the current `Serving` customer, completes them, reads the oldest `Waiting` customer and marks them `Serving`. If two requests run at the same time, both can read the same `Waiting` customer before either one saves, and the same customer gets called twice. Other interleavings are also possible, for example one request completing the customer the other request has just started serving.

### The solution: transaction + PostgreSQL advisory lock

Inside `QueueService.CallNextAsync`:

1. Open a database transaction.
2. Take a transaction-level advisory lock: `SELECT pg_advisory_xact_lock(1001)`.
3. Complete the current `Serving` customer.
4. Select the oldest `Waiting` customer and mark them `Serving`.
5. Commit. The lock is released automatically at commit or rollback.

A second request that arrives meanwhile blocks at step 2 until the first transaction finishes. Only then does it read the data, and it sees the committed result of the first call, so it picks the next customer. The whole read-modify-write sequence is serialized, so no customer can be called twice and there can never be two `Serving` customers.

The lock is held only for a few short queries, and `/next` is a low-frequency operator action, so serializing it has no practical cost. Other endpoints do not take this lock and are not blocked.

### Alternatives considered

- **`lock` / `SemaphoreSlim` in C#:** simplest, but it only protects a single application instance. With two API instances (or any scale-out) both could run at once, because the protection is not in the database.
- **`SELECT ... FOR UPDATE SKIP LOCKED`:** the standard PostgreSQL pattern for job queues with many parallel workers. On its own it is not enough here, because of the "complete the current `Serving` customer" step: one request could complete the customer another request has just started serving. With a single-`Serving` rule, serializing the whole operation is simpler and safer.
- **Optimistic concurrency (a version column / `xmin` + retry):** works without locks, but needs exception handling and retry logic, which adds complexity for no gain at this scale.

### How to verify

Add a few customers, then fire many `/next` calls at the same time:

```bash
for i in 1 2 3 4 5 6 7 8 9 10; do
  curl -X POST http://localhost:8080/api/queue -H "Content-Type: application/json" -d "{\"name\": \"Customer $i\"}"
done

seq 1 20 | xargs -P 20 -I{} curl -s -X POST http://localhost:8080/api/queue/next
```

Each customer id should appear as `Serving` in a response at most once, and `GET /api/queue` afterwards should show the remaining customers in their original order.