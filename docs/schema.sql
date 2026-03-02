-- ============================================================
-- Payments API — Database Schema (PostgreSQL)
-- ============================================================
-- SQLite is used for local development via EF Core Migrations.
-- This script documents the production-target schema with all
-- constraints, indexes, and rationale.
-- ============================================================

CREATE TABLE "Payments" (
    -- Surrogate primary key: UUID avoids sequential ID enumeration
    "Id"                      UUID            NOT NULL DEFAULT gen_random_uuid(),

    -- Idempotency key supplied by the client.
    -- UNIQUE constraint is the hard database-level guard — even if two concurrent
    -- requests slip past the service-layer pre-check, only one INSERT will succeed.
    "ReferenceId"             VARCHAR(128)    NOT NULL,

    -- Financial amount stored with 4 decimal places to support currencies like KWD.
    -- NUMERIC is preferred over FLOAT to avoid IEEE 754 rounding errors.
    "Amount"                  NUMERIC(18, 4)  NOT NULL
        CONSTRAINT "CK_Payments_Amount_Positive" CHECK ("Amount" > 0),

    -- ISO 4217 code, always stored uppercase
    "Currency"                CHAR(3)         NOT NULL,

    -- Enum stored as text for DB readability; application code validates values.
    "Status"                  VARCHAR(20)     NOT NULL
        CONSTRAINT "CK_Payments_Status_Valid"
            CHECK ("Status" IN ('Pending','Processing','Completed','Failed','Rejected')),

    -- Nullable — only populated on failure/rejection
    "FailureReason"           VARCHAR(512),

    -- Nullable — only populated on successful processor charge
    "ProcessorTransactionId"  VARCHAR(256),

    -- The authenticated user who initiated the payment (from JWT sub claim)
    "CreatedByUserId"         VARCHAR(128)    NOT NULL,

    -- Immutable on insert; never updated
    "CreatedAt"               TIMESTAMPTZ     NOT NULL DEFAULT NOW(),

    -- Updated on every state transition
    "UpdatedAt"               TIMESTAMPTZ     NOT NULL DEFAULT NOW(),

    CONSTRAINT "PK_Payments" PRIMARY KEY ("Id")
);

-- ─── Idempotency Enforcement ──────────────────────────────────────────────────
-- This unique index is the single source of truth for idempotency.
-- Even with concurrent requests the DB serialises the INSERT.
CREATE UNIQUE INDEX "UQ_Payments_ReferenceId"
    ON "Payments" ("ReferenceId");

-- ─── Query Support Indexes ────────────────────────────────────────────────────

-- Support per-user payment history: GET /users/{userId}/payments
CREATE INDEX "IX_Payments_CreatedByUserId"
    ON "Payments" ("CreatedByUserId");

-- Support operational dashboards filtering by status
CREATE INDEX "IX_Payments_Status"
    ON "Payments" ("Status");

-- Support time-range queries (audit, reconciliation)
CREATE INDEX "IX_Payments_CreatedAt"
    ON "Payments" ("CreatedAt" DESC);

-- ─── Audit / Soft-Delete Extension (Optional) ────────────────────────────────
-- For regulated environments, consider an append-only audit table:
--
-- CREATE TABLE "PaymentAuditLog" (
--     "Id"          BIGSERIAL       PRIMARY KEY,
--     "PaymentId"   UUID            NOT NULL REFERENCES "Payments"("Id"),
--     "OldStatus"   VARCHAR(20),
--     "NewStatus"   VARCHAR(20)     NOT NULL,
--     "ChangedAt"   TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
--     "ChangedBy"   VARCHAR(128)    NOT NULL
-- );
