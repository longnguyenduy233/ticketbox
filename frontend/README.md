# TicketBox — Frontend

Angular 21 SPA with **NgRx**, **zoneless change detection**, **OnPush** components, and a **shared-ui** component library.

## Prerequisites

- [Node.js 24.x](https://nodejs.org/) (required by Angular 21)
- Backend API running at http://localhost:5101 (see [root README](../README.md))

Using nvm:

```bash
nvm install 24
nvm use 24
```

## Setup

```bash
cd frontend
npm install
```

## Run dev server

```bash
npm start
```

Open **http://localhost:4200/**.

The dev server uses `proxy.conf.json` to forward:

- `/api/*` → backend REST API
- `/hubs/*` → SignalR WebSocket hub

Both target **http://localhost:5101**. Start the backend before booking or admin features will fail.

## Build

Production bundle:

```bash
npm run build
```

Output: `dist/ticketbox-web/`

## Tests

```bash
npm test
```

Watch mode (default). For a single CI-style run:

```bash
npx ng test --watch=false
```

**67** app tests + **10** shared-ui library tests (Vitest via Angular CLI).

## Project structure

```
frontend/
├── src/app/
│   ├── core/           Models, HTTP services, interceptors
│   ├── state/          NgRx features (event, reservation, payment, admin, realtime)
│   └── features/       home, booking, admin (lazy-loaded routes)
└── projects/shared-ui/ Reusable components (ticket card, countdown, statistics card)
```

## Routes

| Path | Feature |
| ---- | ------- |
| `/` | Home — event info and ticket cards |
| `/booking` | Ticket selection and reservation |
| `/booking/:id` | Checkout with countdown timer |
| `/booking/success/:id` | Order confirmation |
| `/admin` | Live dashboard (stats, revenue, active holds) |

## Configuration

| File | Purpose |
| ---- | ------- |
| `src/environments/environment.ts` | `apiBaseUrl`, `inventoryHubUrl` (relative paths; proxied in dev) |
| `proxy.conf.json` | Dev proxy target (default port **5101**) |

## Real-time updates

SignalR connects at app startup (`RealtimeService`). Inventory changes on the home page and admin dashboard refresh automatically without a page reload.

See the [root README](../README.md) for Docker, migrations, and backend setup.
