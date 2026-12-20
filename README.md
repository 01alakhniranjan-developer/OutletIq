# OutletIQ

**A multi-outlet retail and POS sales platform with AI-powered insights.**

> **Status:** Planned / In progress. This repository is at its starting point. Nothing described below is built or live yet; this README documents the planned scope and design.

---

## Overview

OutletIQ is a full-stack platform for retail businesses that run many outlets from one head office. Each outlet runs point-of-sale billing that keeps working when the internet drops, and syncs its sales to the head office safely, with no duplicate and no lost bills. The head office gets consolidated stock, day-close and sales reporting, plus an AI assistant that answers business questions in plain language.

The project is designed around real problems from multi-outlet retail: unreliable outlet connectivity, cash reconciliation at day end, stock accuracy across locations, and fast reporting for managers.

---

## Planned Features

### Master data
- Outlets, items and categories
- Outlet-wise pricing
- GST configuration per item

### POS billing
- Unique bill numbers per outlet
- Payment modes: cash, UPI and card
- Void and return flows with a full audit trail

### Offline-first sync
- Outlets keep billing while offline
- Sync from outlets to head office when the connection returns
- Idempotent sync, so a retried upload never creates a duplicate bill and no bill is lost

### Inventory
- Automatic stock decrement on every sale
- Stock-in entries
- Low-stock alerts

### Day close
- End-of-day close per outlet
- Cash reconciliation against recorded sales

### Head-office reporting
- Consolidated sales, stock and day-close reports
- Report results cached in Redis for fast dashboards

### Security and roles
- JWT authentication
- Role-based authorization for Cashier, Outlet Manager, Area Manager and Admin
- Audit trail for sensitive actions

### AI assistant
- Natural-language questions converted to SQL
- Read-only queries, scoped to the outlets the user is allowed to see
- Answers returned with charts

---

## Architecture

OutletIQ follows **Clean Architecture** on the backend, keeping business rules independent of frameworks and infrastructure.

```
                 ┌──────────────────────────┐
                 │   Angular Web App (UI)   │
                 └────────────┬─────────────┘
                              │ HTTPS / JWT
                 ┌────────────▼─────────────┐
                 │   ASP.NET Core Web API   │
                 │  (Presentation layer)    │
                 ├──────────────────────────┤
                 │   Application layer      │
                 │  (use cases, validation) │
                 ├──────────────────────────┤
                 │   Domain layer           │
                 │  (entities, rules)       │
                 ├──────────────────────────┤
                 │   Infrastructure layer   │
                 │  (EF Core, Dapper, Redis,│
                 │   AI provider)           │
                 └──────┬───────────┬───────┘
                        │           │
               ┌────────▼───┐  ┌────▼─────┐
               │ PostgreSQL │  │  Redis   │
               └────────────┘  └──────────┘

   Outlet POS clients ──(offline queue + idempotent sync)──► Web API
```

- **Domain:** entities and business rules (bills, stock, outlets, day close)
- **Application:** use cases, DTOs, validation and interfaces
- **Infrastructure:** data access (EF Core for writes, Dapper for reporting queries), Redis caching, AI integration
- **API:** controllers, authentication, authorization and middleware

---

## Tech Stack

| Area | Technology |
|------|------------|
| Backend | ASP.NET Core Web API (.NET) |
| Data access | Entity Framework Core, Dapper |
| Database | PostgreSQL |
| Caching | Redis |
| Frontend | Angular (signals, RxJS) |
| Auth | JWT, role-based authorization |
| Testing | xUnit (backend), Jasmine (frontend) |
| Containers | Docker, Docker Compose |
| CI/CD | GitHub Actions |
| Cloud | Microsoft Azure |

---

## Planned Folder Structure

```
OutletIQ/
├── src/
│   ├── backend/
│   │   ├── OutletIQ.Domain/
│   │   ├── OutletIQ.Application/
│   │   ├── OutletIQ.Infrastructure/
│   │   └── OutletIQ.Api/
│   └── frontend/
│       └── outletiq-web/          # Angular app
├── tests/
│   ├── OutletIQ.UnitTests/
│   └── OutletIQ.IntegrationTests/
├── docker/
│   └── docker-compose.yml
├── .github/
│   └── workflows/                 # CI/CD pipelines
├── docs/
└── README.md
```

---

## Roadmap

| Phase | Scope | Status |
|-------|-------|--------|
| 1 | Solution setup, Clean Architecture skeleton, Docker Compose (PostgreSQL, Redis) | Planned |
| 2 | Auth: JWT, roles and permissions | Planned |
| 3 | Master data: outlets, items, pricing, GST | Planned |
| 4 | POS billing, payment modes, void/return with audit | Planned |
| 5 | Offline-first sync with idempotency | Planned |
| 6 | Inventory, stock-in and low-stock alerts | Planned |
| 7 | Day close and cash reconciliation | Planned |
| 8 | Head-office reports with Redis caching | Planned |
| 9 | AI assistant: natural language to SQL with charts | Planned |
| 10 | Tests, GitHub Actions CI/CD and Azure deployment | Planned |

---

## Getting Started

**Coming soon.** Setup and run instructions will be added once the first phase is in place.

---

## Author

**Alakh Niranjan**
Full-stack developer (.NET, Angular, PostgreSQL)
GitHub: [@01alakhniranjan-developer](https://github.com/01alakhniranjan-developer)
