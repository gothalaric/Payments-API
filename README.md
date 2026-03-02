# Payments API

A payments processing service built with ASP.NET Core 8.

---

## Setup

1. Set your JWT secret in `appsettings.Development.json`:



"Jwt": { "Secret": "your-secret-min-32-characters-long" }


2. Run migrations:

Add-Migration InitialCreate -Context PaymentsDbContext
Update-Database


3. Run the project and open Swagger:

https://localhost:{PORT}/swagger


---

## Endpoints

Method:

POST /api/v1/users/register -- Create Account
POST /api/v1/users/login -- Get token
POST /api/v1/payments -- Create Payment -- with Auth
GET /api/v1/payments/{id} -- Get Payment -- with Auth


---

## How to Test

**1. Register**

POST /api/v1/users/register
{ "username": "john", "email": "john@email.com", "password": "Pass1234!" }


**2. Login → copy the token**

POST /api/v1/users/login
{ "username": "john", "password": "Pass1234!" }


**3. Create Payment** *(Bearer token required)*

POST /api/v1/payments
{ "referenceId": "order-001", "amount": 149.99, "currency": "USD" }


---

## Architecture

API Layer  -- Controllers, Middleware, Auth
Core Layer  -- Business Logic, Entities, Interfaces  
Infrastructure -- Database (EF Core), Repositories


## Key Features

- JWT authentication on all payment endpoints
- Idempotency — same `referenceId` never charges twice
- BCrypt password hashing
- Consistent error responses with trace ID
- SQL Server with EF Core migrations

---

## Assumptions

1.  Authentication  — tokens are issued by the `/users/login` endpoint. A real production system would use a dedicated identity provider (Auth0, Azure AD B2C).
2.  Synchronous processing  — payments complete within the HTTP request. High-volume production systems would use a message queue instead.
3.  Single region  — no distributed locking needed. The database unique index handles concurrent duplicate requests.
4.  No refunds or partial captures  — out of scope for this implementation.
5.  Amount precision  — stored as `NUMERIC(18,4)` to support all ISO 4217 currencies including those with 3 decimal places (e.g. KWD).
6.  JWT secret  — must be supplied via environment variable or User Secrets, never hardcoded.

---

## Architecture Decisions


1. 3-layer architecture (API / Core / Infrastructure) -- Core has zero external dependencies — fully testable in isolation
2. JWT stored in environment variable -- Secretss never committed to source control
3. NUMERIC(18,4) for amount -- Avoids floating point rounding errors in financial calculations
4. uniqueidentifier for IDs -- not sequentials --prevents ID enumerations attacks
5. Interfaces between layers -- Allowas swapping implementations without changing business logic
---

## Trade-offs

1. EF Core -- Fast to develop with. Raw SQL or Dapper would give more control over query plans at high scale.
2. Simulated payment processor -- No real gateway dependency for this demo. Production would use a real adapter (Stripe, Adyen) with Polly retry and circuit breaker.
3. Idempotency: 2 layers -- Service pre-check gives friendly errors. DB unique index catches race conditions. Small added complexity is worth the safety.
4. JWT local validation -- Simple and stateless but tokens cannot be revoked until expiry. Mitigated by short expiry and tight clock skew.