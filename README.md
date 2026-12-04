# SterliSync

[![CI Build & Test](https://github.com/waqasdeveloper9/SterliSync/actions/workflows/ci.yml/badge.svg)](https://github.com/waqasdeveloper9/SterliSync/actions/workflows/ci.yml)

**Automated B2B Wholesale Inventory Sync & UK Sole Trader Tax Hub for eBay UK & Shopify.**

Built with **.NET 10 (LTS)**, **Modular Monolith + Clean Architecture**, **PostgreSQL (EF Core)**, **MudBlazor**, and **NetArchTest** boundary enforcement.

---

## Core Engineering Highlights

- **Modular Monolith + Ports & Adapters:** Strict decoupling between `Core.Domain`, `Core.Contracts`, `Infrastructure.Persistence`, isolated supplier/channel adapters, and `Host.WebApp`.
- **Multi-Tenant & Multi-Store Isolation:** Global EF Core query filters by `TenantId`, role separation (`Owner` vs `TechLead`), and AES-256 secret protection (`ASP.NET Core Data Protection`).
- **Strictly Zero-Oversell Guardrails:** `SafeStockCalculator` enforces shared multi-store reservations (`xmin` optimistic concurrency), safety buffers, and multi-pack math (`Floor((Available - Buffer) / PackSize)`).
- **2026 UK Seller & HMRC Math:**
  - `UkEbayMarginCalculator`: Models category FVF (`11.9%` / `6.9%`), `0.35%` regulatory operating fee, `£0.30/£0.40` fixed tier, `20%` VAT on eBay fees, Promoted Ads %, and supplier Ex-VAT/Inc-VAT adjustments.
  - `UkTaxEstimator`: 2026/27 UK Sole Trader Personal Allowance (`£12,570`), Basic/Higher Income Tax + Class 4 NIC, and MTD (`£50k`/`£30k`/`£20k`) + VAT (`£90k`) thresholds.
- **Automated Test Gates:** `Core.UnitTests` (xUnit) + `Architecture.Tests` (`NetArchTest.Rules`) enforced on every push via GitHub Actions.

---

## Solution Layout

```text
EbayAutomation.slnx
├── src/
│   ├── Core/Core.Domain                  # Pure entities, calculators, domain enums
│   ├── Core/Core.Contracts               # ISupplierAdapter, IChannelAdapter, IAuditRuleEngine
│   ├── Infrastructure/Infrastructure.Persistence  # 4-schema PostgreSQL DbContext & encryption
│   └── Host/Host.WebApp                  # ASP.NET Core host, health probe, Dockerfile
└── tests/
    ├── Core.UnitTests                    # Pure domain math & UK tax tests
    └── Architecture.Tests                # NetArchTest dependency & boundary enforcement
```

---

## Quick Start (Local)

```bash
dotnet restore
dotnet build
dotnet test
```

See [ARCHITECTURE.md](ARCHITECTURE.md), [UI_DESIGN.md](UI_DESIGN.md), and [specs/01-core-foundation.md](specs/01-core-foundation.md) for the full design.
