# TicketBox — Backend

ASP.NET Core Web API with Clean Architecture: **Api** → **Core** → **Infrastructure**.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Docker (SQL Server for local development)

## Setup

From the **repository root**:

```bash
cp .env.example .env
docker compose up -d sqlserver
```

Apply migrations (creates DB + seeds 500 tickets):

```bash
dotnet tool restore
dotnet ef database update \
  --project backend/src/TicketBox.Infrastructure \
  --startup-project backend/src/TicketBox.Api
```

## Run the API

```bash
cd backend/src/TicketBox.Api
dotnet watch --launch-profile http
```

- API: http://localhost:5101
- Swagger: http://localhost:5101/swagger
- SignalR hub: `/hubs/inventory`

Hot reload is enabled with `dotnet watch`.

## Build

```bash
cd backend
dotnet build TicketBox.slnx
```

## Tests

```bash
dotnet test backend/TicketBox.slnx
```

| Filter | What it runs |
| ------ | ------------ |
| *(none)* | All 52 tests |
| `Category=Integration` | API booking-flow test (in-memory DB) |
| `Category=HighConcurrency` | 5,000-user burst + expiration + E2E validation (SQL Server) |

Tests under `tests/TicketBox.UnitTests/` use **xUnit**. SQL-dependent tests skip if `localhost:1433` is unreachable.

### Code coverage

Coverlet is configured in the test project. Coverage targets `TicketBox.Core` and `TicketBox.Infrastructure` business logic.

```bash
dotnet test backend/TicketBox.slnx --collect:"XPlat Code Coverage"
```

Reports are written under `TestResults/` (the repo root `coverage/` folder is gitignored).

## Project structure

```
backend/
├── src/
│   ├── TicketBox.Api/              Controllers, SignalR, middleware
│   ├── TicketBox.Core/             Entities, interfaces, domain exceptions
│   └── TicketBox.Infrastructure/   EF Core, repositories, services, workers
└── tests/TicketBox.UnitTests/
```

## Configuration

Edit `src/TicketBox.Api/appsettings.json`:

- `ConnectionStrings:DefaultConnection` — SQL Server (default matches Docker compose)
- `Reservation:HoldMinutes` — exclusive hold window (default **5**)
- `Reservation:CleanupIntervalSeconds` — expired-hold sweep interval (default **30**)
- `Event` — concert title, venue, sale start time

For integration tests only (not production):

- `Testing:UseInMemoryDatabase` — use EF in-memory provider
- `Testing:DisableBackgroundWorkers` — skip reservation cleanup worker

## EF Core migrations

Add a migration after entity changes:

```bash
dotnet ef migrations add <Name> \
  --project backend/src/TicketBox.Infrastructure \
  --startup-project backend/src/TicketBox.Api
```

Apply:

```bash
dotnet ef database update \
  --project backend/src/TicketBox.Infrastructure \
  --startup-project backend/src/TicketBox.Api
```

See the [root README](../README.md) for the full stack quick start.
