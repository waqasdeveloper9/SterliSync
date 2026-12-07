# SterliSync — Interview Study & Architecture Revision Guide

> Living study material covering every engineering decision in **SterliSync** so you can explain, defend, and ace `.NET` Mid/Senior interviews.

---

## Spec 01: Core Foundation, Persistence & Boundary Guardrails

### 1. Modular Monolith vs Microservices
- **What we built:** One deployable `.NET 10` solution (`EbayAutomation.slnx`) split into isolated projects (`Core.Domain`, `Core.Contracts`, `Infrastructure.Persistence`, `Host.WebApp`) with 4 separate PostgreSQL schemas (`identity`, `catalog`, `orders`, `accounting`).
- **Why not Microservices?** Microservices require network calls, distributed transactions, message brokers, and higher hosting costs (`£30–£100+/mo`). A **Modular Monolith** runs on one `£0–£5/mo` Linux container while preserving strict module boundaries so any module can later be extracted into a microservice if scale requires it.

### 2. Clean Architecture + Hexagonal (Ports & Adapters)
- **Dependency Rule:** Dependencies point **inward** only.
  - `Core.Domain` has **zero** NuGet packages and **zero** references to EF Core, Npgsql, or ASP.NET.
  - `Core.Contracts` defines **Ports** (`ISupplierAdapter`, `IChannelAdapter`, `IAuditRuleEngine`, `ISecretProtector`, `ITenantContext`).
  - `Infrastructure.Persistence` and future `Suppliers.*` / `Channels.*` are **Adapters** implementing those ports.
- **Automated Enforcement (`NetArchTest.Rules`):** [ArchitectureBoundaryTests.cs](file:///e:/Projects/Ebay-Uk%20Store/tests/Architecture.Tests/ArchitectureBoundaryTests.cs) fails the CI build automatically if any developer accidentally adds an EF Core or ASP.NET dependency inside `Core.Domain`.

### 3. Multi-Tenancy via EF Core Global Query Filters
- **What we built:** Every tenant-owned entity inherits `TenantEntity` (`ITenantScoped` with `Guid TenantId`). [AppDbContext.cs](file:///e:/Projects/Ebay-Uk%20Store/src/Infrastructure/Infrastructure.Persistence/AppDbContext.cs) injects `ITenantContext` and registers `HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId)`.
- **Why Industry Standard:** Prevents accidental cross-tenant data leaks even if a developer forgets `.Where(x => x.TenantId == ...)` in a query. (`_tenantContext` is evaluated dynamically per DbContext instance, not cached once in `OnModelCreating`!).

### 4. Optimistic Concurrency (`xmin` `RowVersion`) & Idempotency
- **Oversell Race Condition:** If two eBay stores sell the last unit of `SupplierItem` at the exact same millisecond, pessimistic table locks slow down the DB. Instead, `SupplierItem.RowVersion` uses PostgreSQL's native **`xmin` system column** (`IsRowVersion()`). If two transactions read the same row and try to increment `ReservedQty` simultaneously, the second `SaveChangesAsync()` throws `DbUpdateConcurrencyException`, forcing a safe retry with fresh stock!
- **Idempotency:** Unique composite indexes on `(ChannelConnectionId, EbayOrderId)`, `(TenantId, ExternalTransactionId)`, and `(ChannelConnectionId, PayoutId)` guarantee that overlap-window syncs or Hangfire retries **never** insert duplicate orders or double-count tax income.

### 5. Financial Precision & Append-Only Accounting
- **Money Types:** All GBP columns use `decimal` in C# and `HasPrecision(18, 2)` in PostgreSQL (never `double`/`float`, which suffer binary rounding errors like `0.1 + 0.2 = 0.30000000000000004`), with `MidpointRounding.AwayFromZero`.
- **Append-Only Ledger:** `FinancialLedgerEntry` rows are immutable. Corrections or refunds insert new `Adjustment` / `Refund` rows rather than running `UPDATE`/`DELETE`—essential for HMRC financial audits.

### 6. Security, Supply-Chain Hygiene & Cloud Resilience
- **At-Rest Secret Encryption:** [DataProtectionSecretProtector.cs](file:///e:/Projects/Ebay-Uk%20Store/src/Infrastructure/Infrastructure.Persistence/Security/DataProtectionSecretProtector.cs) encrypts OAuth tokens & supplier keys using `IDataProtectionProvider` (with purpose string isolation).
- **Cloud Cold-Start Resilience:** [DependencyInjection.cs](file:///e:/Projects/Ebay-Uk%20Store/src/Infrastructure/Infrastructure.Persistence/DependencyInjection.cs) converts Neon/Render `postgresql://` URIs and configures `EnableRetryOnFailure(5, 10s)` for transient cloud wake-ups.
- **Compiler & CVE Hygiene:** [Directory.Build.props](file:///e:/Projects/Ebay-Uk%20Store/Directory.Build.props) enables `TreatWarningsAsErrors` + NuGet vulnerability auditing (which caught a vulnerable transitive `DataProtection` package in `Spec 01` before deployment).
