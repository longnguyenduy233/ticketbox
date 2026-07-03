Below is a practical implementation roadmap for **TicketBox**. The tasks are ordered from **easy → hard**, allowing you to deliver a working system incrementally while keeping each phase independently testable.

---

# Phase 1 — Project Setup ✅

## Backend

* [x] Create Clean Architecture solution

  * API
  * Core
  * Infrastructure
  * Unit Tests

### Acceptance Criteria

* Solution builds successfully.
* All projects reference each other correctly.
* Dependency Injection is configured.
* Swagger loads successfully.

---

* [x] Setup Docker for SQL Server

### Acceptance Criteria

* `docker-compose.yml` defines a SQL Server 2022 service.
* `docker compose up -d sqlserver` starts the container.
* Data persists across restarts via a named volume.
* Container healthcheck reports healthy once SQL Server accepts connections.
* The `sa` password matches the API `DefaultConnection` connection string.

---

* [x] Configure Entity Framework Core

### Acceptance Criteria

* SQL Server connection works (against the Docker container).
* Database migrations can be created.
* Database can be updated using migrations.

---

* [x] Configure Global Exception Middleware

### Acceptance Criteria

* All unhandled exceptions return a consistent error response.
* Stack trace is hidden in Production.

---

* [x] Configure Logging

### Acceptance Criteria

* API requests are logged.
* Errors are logged.
* Log output includes timestamps.

---

# Frontend

* [x] Create Angular workspace

### Acceptance Criteria

* Angular application runs successfully.
* Angular Material is installed.
* Routing works.

---

* [x] Setup Shared Library

### Acceptance Criteria

* Shared UI module exists.
* Common Material modules are exported.
* Reusable components can be imported.

---

* [x] Configure NgRx

### Acceptance Criteria

* Store is initialized.
* Effects are configured.
* DevTools work.

---

* [x] Enable OnPush Change Detection

### Acceptance Criteria

* New components use `ChangeDetectionStrategy.OnPush`.
* Application builds without errors.

---

# Phase 2 — Database Design ✅

---

* [x] Create TicketType Entity

### Acceptance Criteria

Fields:

* Id
* Name
* Price
* TotalQuantity
* RemainingQuantity

Migration succeeds.

---

* [x] Create Reservation Entity

### Acceptance Criteria

Fields:

* Id
* UserId
* TicketTypeId
* Quantity
* Status
* ReservedAt
* ExpiresAt

Relationships are configured.

---

* [x] Create Order Entity

### Acceptance Criteria

Fields:

* Id
* ReservationId
* TotalAmount
* PaymentStatus
* PurchasedAt

Migration succeeds.

---

* [x] Seed Database

### Acceptance Criteria

Database contains

* VIP (100)
* Premium (150)
* Standard (250)

Total inventory = 500.

---

# Phase 3 — Repository Layer ✅

---

* [x] Generic Repository

### Acceptance Criteria

Supports:

* Get
* GetById
* Add
* Update
* Delete

---

* [x] Specification Pattern

### Acceptance Criteria

Supports:

* Filtering
* Includes
* Sorting
* Paging

---

# Phase 4 — Event API ✅

---

* [x] Get Event API

```http
GET /api/events
```

### Acceptance Criteria

Returns:

* Event information
* Ticket types
* Remaining tickets

Returns HTTP 200.

---

# Phase 5 — Home Page ✅

---

* [x] Event Page

### Acceptance Criteria

Displays

* Event title
* Ticket cards
* Remaining inventory
* Buy button

Responsive layout.

---

* [x] Event NgRx Store

### Acceptance Criteria

Store loads event data.

Selectors work.

Loading state works.

---

# Phase 6 — Reservation (Core Feature) ✅

This is the heart of the project.

---

* [x] Reserve Ticket API

```http
POST /api/reservations
```

### Acceptance Criteria

If inventory exists

* Reservation created
* Inventory reduced
* Reservation expires after 5 minutes

Returns ReservationId.

---

* [x] Prevent Overselling

### Acceptance Criteria

Two concurrent users cannot reserve the same ticket.

Remaining quantity never becomes negative.

---

* [x] Optimistic Concurrency

### Acceptance Criteria

Concurrent updates are detected.

Conflicts return proper error responses.

---

* [x] Reservation Service

### Acceptance Criteria

Business rules:

* Validate inventory
* Create reservation
* Reduce inventory
* Save transaction

---

# Phase 7 — Booking Page ✅

---

* [x] Ticket Selection Screen

### Acceptance Criteria

User can

* Select ticket type
* Select quantity

Validation works.

---

* [x] Reservation Summary

### Acceptance Criteria

Displays

* Ticket type
* Quantity
* Total price

---

# Phase 8 — Countdown Timer ✅

---

* [x] Countdown Component

### Acceptance Criteria

Starts from 5 minutes.

Updates every second.

Shows expiration.

---

* [x] Reservation Expired UI

### Acceptance Criteria

Countdown reaches zero.

User sees

> Reservation expired.

Buy button becomes disabled.

---

# Phase 9 — Background Worker ✅

---

* [x] Reservation Cleanup Worker

Runs every 30 seconds.

### Acceptance Criteria

Expired reservations are found.

Inventory restored.

Reservation status becomes Expired.

---

* [x] Release Inventory

### Acceptance Criteria

RemainingQuantity increases correctly.

No duplicate releases occur.

---

# Phase 10 — Payment ✅

---

* [x] Payment API

```http
POST /api/payments
```

### Acceptance Criteria

Payment succeeds only if

* Reservation exists
* Reservation not expired

Order created.

Reservation becomes Completed.

---

* [x] Idempotent Payment

### Acceptance Criteria

Calling Payment API twice

does not create duplicate orders.

---

* [x] Booking Success Page

### Acceptance Criteria

Displays

* Booking ID
* Ticket
* Price
* Purchase time

---

# Phase 11 — WebSocket ✅

---

* [x] Configure WebSocket Server

### Acceptance Criteria

Clients can connect.

Automatic reconnect works.

---

* [x] Broadcast Inventory Updates

### Acceptance Criteria

After

* reservation
* expiration
* payment

all connected clients receive updates.

---

* [x] Frontend WebSocket Service

### Acceptance Criteria

Updates NgRx Store automatically.

No page refresh required.

---

# Phase 12 — Admin Dashboard ✅

---

* [x] Dashboard API

### Acceptance Criteria

Returns

* Sold tickets
* Reserved tickets
* Remaining tickets
* Revenue

---

* [x] Dashboard UI

### Acceptance Criteria

Displays

* Statistics cards
* Revenue
* Active reservations

---

* [x] Active Reservation Table

### Acceptance Criteria

Displays

* Reservation ID
* Quantity
* Expiration
* Status

Updates in real time.

---

# Phase 13 — Performance Optimization ✅

---

* [x] Limit Real-Time History

### Acceptance Criteria

Frontend stores only the latest **100** WebSocket events.

Older events are discarded.

Memory usage remains stable during prolonged sessions.

---

* [x] OnPush Optimization

### Acceptance Criteria

All presentation components use OnPush.

No unnecessary change detection cycles occur.

---

* [x] Lazy Loading

### Acceptance Criteria

Feature routes are lazy loaded.

Initial bundle size is reduced.

---

# Phase 14 — Error Handling ✅

---

* [x] API Error Handling

### Acceptance Criteria

User-friendly messages displayed for

* Sold out
* Reservation expired
* Payment failed

---

* [x] Loading Indicators

### Acceptance Criteria

Buttons display loading state.

Duplicate submissions are prevented.

---

# Phase 15 — Testing ✅

---

* [x] Backend Unit Tests

### Acceptance Criteria

Tests cover

* Reservation service
* Payment service
* Inventory logic

Coverage ≥ 80% for business logic.

---

* [x] Frontend Unit Tests

### Acceptance Criteria

Tests cover

* Countdown component
* NgRx reducers
* Effects
* Selectors

---

* [x] Integration Tests

### Acceptance Criteria

Verify complete booking flow:

1. Load event
2. Reserve tickets
3. Payment
4. Inventory updated
5. Dashboard updated

---

# Phase 16 — High-Concurrency Testing (Final) ✅

---

* [x] Concurrent Reservation Test

### Acceptance Criteria

Simulate **5,000 concurrent users** attempting to reserve tickets.

Results:

* No overselling.
* Remaining inventory never drops below zero.
* Total sold + reserved + available = **500** at all times.

---

* [x] Reservation Expiration Test

### Acceptance Criteria

After 5 minutes:

* Expired reservations are released automatically.
* Inventory is restored correctly.
* All connected clients receive the update in real time.

---

* [x] End-to-End Validation

### Acceptance Criteria

The system satisfies all core business requirements:

* Maximum **500 tickets** can be sold.
* Users receive a **5-minute exclusive reservation**.
* Real-time inventory updates work across all clients.
* Admin dashboard reflects live sales, reservations, revenue, and remaining inventory.
* The application remains stable and responsive under the target load.
