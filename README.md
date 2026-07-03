# Name: Nguyen Duy Long

# TicketBox

High-concurrency concert ticket booking system — **500 tickets**, **5-minute holds**, real-time inventory, and an admin dashboard.


| Layer    | Stack                                               |
| -------- | --------------------------------------------------- |
| Backend  | .NET 10, ASP.NET Core, EF Core, SQL Server, SignalR |
| Frontend | Angular 21, NgRx, Angular Material, zoneless OnPush |


---

## Prerequisites


| Tool                                              | Version / notes                   |
| ------------------------------------------------- | --------------------------------- |
| [.NET SDK](https://dotnet.microsoft.com/download) | **10.x**                          |
| [Node.js](https://nodejs.org/)                    | **24.x** (Angular 21 requirement) |
| [Docker](https://www.docker.com/)                 | For local SQL Server              |
| Git                                               | Clone this repository             |


Optional: [nvm](https://github.com/nvm-sh/nvm) to switch Node versions (`nvm use 24`).

---



## Quick start

Run these from the **repository root**.

### 1. Start SQL Server (Docker)

```bash
cp .env.example .env
docker compose up -d sqlserver
```

Wait until the container is healthy (`docker compose ps`). The default `sa` password in `.env.example` matches the API connection string.

### 2. Apply database migrations

```bash
dotnet tool restore
dotnet ef database update \
  --project backend/src/TicketBox.Infrastructure \
  --startup-project backend/src/TicketBox.Api
```

This creates the database and seeds **500 tickets** (VIP 100 + Premium 150 + Standard 250).

### 3. Start the backend API

```bash
cd backend/src/TicketBox.Api
dotnet watch --launch-profile http
```


| URL                                                                  | Purpose                             |
| -------------------------------------------------------------------- | ----------------------------------- |
| [http://localhost:5101/swagger](http://localhost:5101/swagger)       | API docs (Development)              |
| [http://localhost:5101/api/events](http://localhost:5101/api/events) | Event + inventory                   |
| ws://localhost:5101/hubs/inventory                                   | SignalR (via frontend proxy in dev) |




### 4. Start the frontend

In a **second terminal**:

```bash
cd frontend
npm install
npm start
```

Open **[http://localhost:4200/](http://localhost:4200/)**. The dev server proxies `/api` and `/hubs` to the backend (`proxy.conf.json` → port **5101**).


| Route      | Purpose                    |
| ---------- | -------------------------- |
| `/`        | Home — live ticket cards   |
| `/booking` | Select tickets and reserve |
| `/admin`   | Admin dashboard            |


---



## Running tests



### Backend (52 tests)

From the repo root:

```bash
dotnet test backend/TicketBox.slnx
```

SQL Server must be running for concurrency / high-concurrency tests; those tests **skip** if Docker SQL is unavailable.

```bash
# Integration + API flow only
dotnet test backend/TicketBox.slnx --filter "Category=Integration"

# 5,000 concurrent users (needs SQL Server, ~20–30s)
dotnet test backend/TicketBox.slnx --filter "Category=HighConcurrency"
```

See [backend/README.md](backend/README.md) for more detail.

### Frontend (67 app + 10 library tests)

Requires Node 24+:

```bash
cd frontend
npm test
```

Single run (CI-style):

```bash
npx ng test --watch=false
```

See [frontend/README.md](frontend/README.md) for more detail.

---



## Project layout

```
ticketbox/
├── backend/
│   ├── src/
│   │   ├── TicketBox.Api/          # HTTP API + SignalR hub
│   │   ├── TicketBox.Core/         # Domain, interfaces, contracts
│   │   └── TicketBox.Infrastructure/  # EF Core, services, workers
│   └── tests/TicketBox.UnitTests/
├── frontend/
│   ├── src/app/                    # Features, NgRx state, services
│   └── projects/shared-ui/         # Reusable UI components
├── docs /spec.md                   # Product specification
├── docs /todo.md                   # Implementation roadmap
└── docker-compose.yml              # SQL Server for local dev
```

---



## Configuration


| Setting                  | Location                                                                             |
| ------------------------ | ------------------------------------------------------------------------------------ |
| SQL connection           | `backend/src/TicketBox.Api/appsettings.json` → `ConnectionStrings:DefaultConnection` |
| Docker SA password       | `.env` → `MSSQL_SA_PASSWORD` (must match connection string)                          |
| Reservation hold (5 min) | `appsettings.json` → `Reservation:HoldMinutes`                                       |
| Frontend API proxy       | `frontend/proxy.conf.json`                                                           |


---



## Troubleshooting

**Frontend can't reach the API** — Ensure the backend is on `http://localhost:5101` and you started the frontend with `npm start` (proxy enabled).

**Database connection failed** — Run `docker compose ps` and confirm SQL Server is healthy. Password in `.env` must match `appsettings.json`.

**Angular CLI / Node errors** — Use Node 24: `nvm install 24 && nvm use 24`.

**Migrations fail** — Run `dotnet tool restore` from `backend/` first.

---



## Documentation

- [docs /spec.md](docs%20/spec.md) — requirements and architecture
- [docs /todo.md](docs%20/todo.md) — phased implementation checklist (all phases complete)

