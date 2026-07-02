# Software Specification

## **TicketBox – High-Concurrency Concert Ticket Booking System**

**Version:** 1.0
**Project Name:** TicketBox
**Document Type:** Software Requirements Specification (SRS)

---

# 1. Overview

## 1.1 Purpose

TicketBox is a web-based concert ticket booking platform designed to handle extremely high traffic during ticket sales.

The system must support a scenario where:

* Only **500 tickets** are available.
* Approximately **5,000 concurrent users** attempt to purchase tickets when sales open.
* Users may continuously refresh the page and submit booking requests simultaneously.
* The system must prevent overselling while providing a smooth user experience.

The project focuses on designing a scalable, real-time ticket reservation system that demonstrates backend concurrency handling, real-time communication, and modern frontend architecture.

---

# 2. Objectives

The system should:

* Prevent overselling.
* Support thousands of concurrent booking requests.
* Reserve tickets for users before payment.
* Automatically release expired reservations.
* Provide real-time ticket availability updates.
* Provide an admin dashboard for monitoring ticket sales.

---

# 3. Functional Requirements

---

# 3.1 Public User Features

## 3.1.1 Event Landing Page

Display:

* Concert information
* Ticket categories
* Ticket prices
* Remaining ticket quantity
* Sale start time
* Booking status

The remaining ticket quantity should update in real time without refreshing the page.

---

## 3.1.2 Join Ticket Sale

When ticket sales begin:

User can:

* Select ticket type
* Select quantity (maximum configurable)
* Click **Reserve Tickets**

The system shall:

* Validate ticket availability
* Lock requested tickets
* Start a 5-minute reservation

If successful:

* User is redirected to checkout

If failed:

* Display "Tickets Sold Out" or "Insufficient Tickets".

---

## 3.1.3 Ticket Reservation (Hold)

When reservation succeeds:

The system:

* Marks tickets as **Reserved**
* Associates reservation with user/session
* Starts a **5-minute countdown**

During reservation:

Other users cannot reserve the same tickets.

Countdown should be synchronized between:

* Backend
* Frontend

---

## 3.1.4 Reservation Expiration

If payment is not completed within 5 minutes:

The system shall automatically:

* Release reserved tickets
* Return them to inventory
* Broadcast updated inventory to all connected users

---

## 3.1.5 Payment Simulation

A simple payment API is required.

Payment success:

* Validate reservation still exists
* Mark reservation as completed
* Convert tickets to Sold
* Broadcast updated ticket counts

Payment failure:

Reservation remains active until timeout.

---

## 3.1.6 Booking Confirmation

Display:

* Booking ID
* Purchased ticket details
* Total amount
* Purchase timestamp

---

# 3.2 Admin Features

---

## Dashboard

Display:

### Ticket Statistics

* Total tickets
* Remaining tickets
* Reserved tickets
* Sold tickets

### Revenue

Display:

* Total revenue
* Revenue by ticket type

### Active Reservations

Display:

* Reservation ID
* User
* Ticket type
* Quantity
* Expiration countdown

Updates should occur in real time.

---

# 4. Non-Functional Requirements

## Performance

System should support:

* 5,000 concurrent users
* High request bursts during ticket opening

Target:

* Reserve request response < 500ms (excluding network latency)
* Dashboard updates < 1 second

---

## Scalability

Architecture should support:

* Horizontal API scaling
* Stateless API servers
* Multiple frontend instances

---

## Reliability

The system must never:

* Oversell tickets
* Lose reservations
* Produce inconsistent inventory

---

## Availability

Target uptime:

99.9%

---

## Security

* JWT Authentication
* HTTPS
* Rate limiting
* Request validation
* SQL Injection protection
* XSS protection
* CSRF protection where applicable

---

# 5. Business Rules

---

## Ticket States

Each ticket inventory belongs to one of the following states:

| State     | Description            |
| --------- | ---------------------- |
| Available | Can be reserved        |
| Reserved  | Temporarily locked     |
| Sold      | Successfully purchased |

---

## Reservation Rules

* Reservation duration = 5 minutes
* Reservation cannot be extended
* Expired reservations are automatically released
* Sold tickets cannot return to inventory

---

## Purchase Rules

Payment succeeds only when:

* Reservation exists
* Reservation belongs to current user
* Reservation has not expired

Otherwise:

Return error.

---

# 6. Data Model

---

## TicketType

| Field             | Type    |
| ----------------- | ------- |
| Id                | Guid    |
| Name              | string  |
| Price             | decimal |
| TotalQuantity     | int     |
| RemainingQuantity | int     |

---

## Reservation

| Field        | Type                           |
| ------------ | ------------------------------ |
| Id           | Guid                           |
| UserId       | Guid                           |
| TicketTypeId | Guid                           |
| Quantity     | int                            |
| Status       | Reserved / Completed / Expired |
| ReservedAt   | DateTime                       |
| ExpiredAt    | DateTime                       |

---

## Order

| Field         | Type             |
| ------------- | ---------------- |
| Id            | Guid             |
| ReservationId | Guid             |
| PaymentStatus | Success / Failed |
| TotalAmount   | decimal          |
| PurchasedAt   | DateTime         |

---

# 7. Backend Specification

---

## Architecture

Follow **Clean Architecture**.

```
API
│
├── Controllers
├── Middleware
├── Authentication
├── WebSocket Hub
└── Dependency Injection

Core
│
├── Entities
├── Value Objects
├── Interfaces
├── Specifications
├── Domain Services
└── Business Rules

Infrastructure
│
├── Entity Framework Core
├── SQL Server
├── Repository
├── Background Services
├── Seed Data
└── WebSocket Implementation
```

---

## REST APIs

### Event

```
GET /api/events
```

Returns:

* event information
* ticket availability

---

### Reserve Tickets

```
POST /api/reservations
```

Request

```
{
    ticketTypeId,
    quantity
}
```

Response

```
{
    reservationId,
    expiresAt
}
```

---

### Get Reservation

```
GET /api/reservations/{id}
```

---

### Cancel Reservation

```
DELETE /api/reservations/{id}
```

---

### Payment

```
POST /api/payments
```

Request

```
{
    reservationId
}
```

---

### Admin Dashboard

```
GET /api/admin/dashboard
```

---

# 8. Reservation Workflow

```
User

↓

Select Tickets

↓

Reserve API

↓

Validate Inventory

↓

Lock Inventory

↓

Create Reservation

↓

Return Reservation

↓

Start 5-minute Timer

↓

Payment?

 ├── Yes
 │      ↓
 │   Mark Sold
 │      ↓
 │ Broadcast Update
 │
 └── No
        ↓
 Reservation Expires
        ↓
 Release Inventory
        ↓
 Broadcast Update
```

---

# 9. Concurrency Strategy

Because many users may reserve tickets simultaneously, the backend must guarantee consistency.

Recommended strategies include:

* Database transaction for reservation creation
* Optimistic concurrency control using EF Core concurrency tokens
* Atomic inventory updates to prevent race conditions
* Idempotent payment requests to avoid duplicate purchases
* Distributed locking (optional for future scaling)
* Retry policies for transient database conflicts

The system must ensure:

* No negative inventory
* No duplicate ticket allocation
* No overselling under concurrent requests

---

# 10. Real-Time Communication

WebSocket is used to broadcast ticket inventory updates.

Events include:

```
TicketInventoryUpdated
```

Payload:

```
{
    ticketTypeId,
    remainingQuantity
}
```

---

```
ReservationExpired
```

Payload:

```
{
    reservationId
}
```

---

```
TicketSold
```

Payload:

```
{
    ticketTypeId,
    soldQuantity
}
```

Frontend subscribes to these events to update UI without page refresh.

---

# 11. Frontend Specification

## Technology Stack

* Angular
* Angular Material
* NgRx Store
* RxJS
* TypeScript
* WebSocket Client
* Shared Component Library

---

## Pages

### Home

Features:

* Event banner
* Ticket list
* Remaining ticket count (real-time)
* Buy button

---

### Ticket Booking

Features:

* Ticket selector
* Quantity selector
* Countdown timer (5 minutes)
* Reservation summary
* Payment button

---

### Booking Success

Display:

* Booking information
* Purchased tickets
* Amount paid

---

### Admin Dashboard

Widgets:

* Total tickets
* Remaining tickets
* Reserved tickets
* Sold tickets
* Revenue chart
* Active reservations
* Live updates

---

# 12. NgRx State Management

Feature stores:

```
EventState

ReservationState

PaymentState

AdminDashboardState

WebSocketState
```

Selectors:

* Remaining tickets
* Reservation countdown
* Booking status
* Revenue
* Dashboard statistics

Effects:

* Load event
* Reserve ticket
* Payment
* Connect WebSocket
* Receive inventory updates

---

# 13. Shared UI Library

Reusable components:

* Ticket Card
* Countdown Timer
* Loading Spinner
* Confirmation Dialog
* Statistics Card
* Data Table
* Notification Snackbar

---

# 14. Background Services

Hosted services:

### Reservation Cleanup Worker

Runs periodically (e.g., every 30 seconds) to:

* Find expired reservations
* Release tickets
* Update inventory
* Broadcast inventory changes

---

# 15. Database

Database:

SQL Server

ORM:

Entity Framework Core

Tables:

* TicketTypes
* Reservations
* Orders
* Users (optional for future authentication support)

### Local Environment (Docker)

SQL Server must run in a Docker container for local development so the database
is reproducible and requires no manual installation.

Requirements:

* A `docker-compose.yml` at the repository root defines a `sqlserver` service using
  the official `mcr.microsoft.com/mssql/server:2022-latest` image (Developer edition).
* The container exposes port **1433** and persists data in a named Docker volume so
  seeded data survives container restarts.
* The `sa` password is supplied via the `MSSQL_SA_PASSWORD` environment variable
  (see `.env.example`) and must match the API's `DefaultConnection` connection string.
* A container healthcheck reports readiness only once SQL Server accepts connections.
* Developers start the database with `docker compose up -d sqlserver`.

---

# 16. Seed Data

Initialize:

Event

```
Concert
```

Ticket Types

| Type     |         Price | Quantity |
| -------- | ------------: | -------: |
| VIP      | 2,000,000 VND |      100 |
| Premium  | 1,200,000 VND |      150 |
| Standard |   700,000 VND |      250 |

Total:

500 tickets

---

# 17. Technical Requirements

## Frontend

* Angular standalone components
* Lazy-loaded feature modules where appropriate
* OnPush change detection
* Reactive Forms
* Strong typing
* Responsive UI
* Material Design
* WebSocket auto-reconnect
* Limit in-memory history for real-time updates (e.g., retain only the latest 100 events/points to avoid excessive memory usage)

## Backend

* .NET 10
* ASP.NET Core Web API
* Entity Framework Core
* SQL Server
* WebSocket
* Dependency Injection
* Repository Pattern
* Specification Pattern
* Background Hosted Services
* Clean Architecture
* Optimistic concurrency control
* Structured logging
* Global exception handling

## Infrastructure / DevOps

* Docker & Docker Compose
* SQL Server runs as a Docker container for local development

---

# 18. Acceptance Criteria

The implementation will be considered successful when:

* The system supports at least **5,000 concurrent users** attempting to reserve tickets.
* No more than **500 tickets** can ever be sold.
* Ticket reservations are held exclusively for **5 minutes** and automatically released upon expiration.
* Ticket availability updates are reflected across all connected clients in near real time.
* Payment completion permanently marks tickets as sold and prevents further reservation.
* The Admin Dashboard displays live statistics for sold, reserved, and remaining tickets, as well as total revenue and active reservations.
* The Angular frontend uses **NgRx** for state management, **OnPush** change detection for performance optimization, and a shared component library for reusable UI elements.
* The backend follows the specified **Clean Architecture** with clear separation between API, Core, and Infrastructure layers, using **Entity Framework Core**, **SQL Server**, and **WebSocket** for persistence and real-time communication.
