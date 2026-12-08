# SmartQueue API

A lightweight, thread-safe Queue Management RESTful Web API built with **ASP.NET Core (.NET 8)**, **Entity Framework Core**, and **PostgreSQL 16**.

## Features & Architecture

- **Layered Architecture:** Clean separation across `Controllers`, `Services`, `Data`, `Entities`, `DTOs`, `Exceptions`, and `Middleware`.
- **Concurrency Control:** Uses PostgreSQL transaction-level advisory locks (`pg_advisory_xact_lock`) inside explicit database transactions in `CallNextAsync` to prevent race conditions when multiple operators call `/api/queue/next` simultaneously.
- **Standardized Error Handling:** Custom `NotFoundException` and global `ExceptionHandlingMiddleware` returning RFC 7807 `ProblemDetails` responses (`400`, `404`, `500`).
- **Automatic Migrations:** Applies pending EF Core migrations automatically on application startup.

## Tech Stack

- .NET 8 / ASP.NET Core Web API
- Entity Framework Core 8 (Npgsql)
- PostgreSQL 16
- Swagger / OpenAPI
- Docker & Docker Compose

## Getting Started (Docker)

1. Clone the repository:
   ```bash
   git clone <your-repo-url>
   cd SmartQueue