# SterliSync — Master Rules & Architecture Blueprint

## 0. Agent Communication Rules
1. **Concise & Direct**: Short, structured answers. Zero fluff or generic lectures.
2. **100% Facts Only**: State only verified technical facts, current UK laws, and real platform rules. Never guess API capabilities or fee rates.
3. **Spec Before Code**: Never scaffold or generate large code blocks without an approved written spec for that vertical slice.

---

## 1. Business, Legal & Operating Model
- **UK Store Ownership**: Dependent Visa Partner (full UK business rights) registered as **HMRC Sole Trader (UTR)** with dedicated UK business bank & eBay UK Business Account. *(Never under Skilled Worker / Health & Care Worker visa).*
- **Tech Lead Setup (From Pakistan)**: Never share master eBay login across countries. Operate via **eBay Team Access (MUAA)** / **UK Linux VPS** + **eBay OAuth 2.0** hosted on a UK server.
- **Sourcing Rule**: Genuine UK B2B wholesale / trade / Shopify B2B dropshipping with **Blind Dispatch** (plain packaging, no supplier invoice) and valid VAT/trade invoices on file. Strictly NO retail arbitrage (Amazon/Argos).
- **2026 UK Fee & Tax Reality**:
  - **eBay UK Business Fees**: Category FVF (e.g., `11.9%` Home/DIY general; `6.9%` DIY Tools) + `0.35%` Regulatory Operating Fee + `£0.40` fixed (>£10) + **20% VAT on eBay fees** (~17.1% total on a £20 general DIY item).
  - **2026/27 Sole Trader Tax**: `£0–£12,570` = 0%; `£12,571–£50,270` = 20% Income Tax + 6% Class 4 NIC (`26%`). Compulsory Class 2 abolished.
  - **MTD for Income Tax (Gross Sales Thresholds)**: `>£50,000` (from 6 April 2026), `>£30,000` (April 2027), `>£20,000` (April 2028). Mandatory UK VAT registration at `£90,000` rolling turnover.

---

## 2. Engineering Rules — Part A: BACKEND (.NET 10 Modular Monolith)

### A1. Architecture & Extensibility
1. **Modular Monolith + Ports & Adapters**: Strictly separate `Core.Domain`, `Core.Contracts`, `Suppliers.*`, `Channels.*`, `Accounting.*`, and `Host.*`.
2. **Plugin Isolation**: Adding a new supplier or marketplace means implementing `ISupplierAdapter` or `IChannelAdapter` only — zero edits to existing modules.
3. **Multi-Tenant & Many-to-Many Connections**: Never hardcode 1-to-1 stores. One `Tenant` can connect multiple `SupplierConnections` (multiple Shopify stores, CJ, CSV feeds) and multiple `ChannelConnections` (multiple eBay stores).
4. **Schema Isolation (PostgreSQL + EF Core)**: Separate schemas (`identity`, `catalog`, `orders`, `accounting`).
5. **Budget-First Hosting**: Must run cleanly as a single process on Ubuntu Linux (`£0–£5/mo` VPS or Oracle Free London), using **Hangfire + PostgreSQL** (no paid Redis/RabbitMQ needed).

### A2. Supplier & eBay Channel Integration Rules
6. **Shopify GraphQL Mandatory**: Use **Shopify GraphQL Admin API** only (legacy REST product/variant endpoints are banned for new apps). Use store-level Custom App tokens for MVP; Public App requires PCD Level 2 approval + HMAC-verified GDPR webhooks.
7. **eBay 3-Step Publish Flow**: `PUT inventory_item/{sku}` -> `POST offer` -> `POST offer/{id}/publish`. Existing manual eBay listings must be converted via `bulk_migrate_listing` (requires SKU + Business Policies).
8. **Unique Prefixed SKUs**: Never collide SKUs across multiple Shopify/wholesaler stores; map `(ChannelConnectionId, EbaySku) <-> (SupplierConnectionId, SupplierVariantId)`.
9. **eBay UK Compliance**: Handle OAuth2 (`2hr` Access Token / `18mo` Refresh Token), Digital Signatures on `Finances API`, and implement the mandatory **eBay Marketplace Account Deletion Webhook**.

### A3. Resilience, Anti-Oversell & Self-Auditing
10. **Network Loss Recovery**: Store `LastSuccessfulSyncUtc` per connection; always fetch with a **15-minute overlap window**. Enforce `UNIQUE` DB constraints on `EbayOrderId`, `TransactionId`, and `PayoutId` so retries never duplicate orders or tax rows.
11. **Resilience Policies**: Use Polly (`429` exponential backoff + Circuit Breaker) and Hangfire automatic retries. Only push eBay inventory updates when stock/price actually changed.
12. **Strictly NO Oversell (4 Guardrails)**:
    - Formula: `SafeQty = Max(0, Floor((SupplierQty - SafetyBuffer) / PackSize))`
    - **Stale-Feed Kill Switch**: If a supplier feed fails for `> 2 hours`, freeze/zero risky listings until reconnected.
    - **Local Stock Reservation**: Deduct pending un-dispatched orders immediately across all linked stores.
    - **Pre-Dispatch Live Check**: Re-verify live supplier stock & price right before submitting an order.
13. **Append-Only Self-Auditing Ledger (`IAuditRuleEngine`)**:
    - Never `UPDATE` or `DELETE` posted financial rows; record adjustments/refunds as new rows.
    - Same rules run on **Live Entry** and **Nightly Audit**: Payout vs Bank Sum, Expected Fee/VAT check, Missing COGS check, Margin sanity check, Refund sync check.
    - Inconsistencies go to `AuditIssues` with **1-Click Valid Correction Actions** (human-approved, never silent corruption).
14. **Security**: Encrypt all OAuth tokens & API keys at rest (ASP.NET Data Protection / AES-256). Never store user eBay passwords.

---

## 3. Engineering Rules — Part B: FRONTEND (Admin & Client UI)

1. **Thin UI Rule (Zero Business Math in Frontend)**: Never calculate margins, fees, pack math, or UK tax slabs in UI components. Display pre-computed values from `Core.Domain` / Backend APIs only.
2. **Staging Before Publishing**: Supplier products MUST land in a **Supplier Catalog / Drafts** screen inside our app — NEVER auto-dump raw supplier catalogs straight onto eBay.
3. **6-Screen MVP Scope Only**:
   - `1. Overview` (Orders, True Net Profit, MTD & £90k VAT progress bars)
   - `2. Connections` (OAuth "Connect eBay" + Multi-Store Supplier Connections)
   - `3. Supplier Catalog` (Browse/filter imported Shopify/CJ/CSV items)
   - `4. Product Mapper & Price Calculator` (Pack Size, Buffer, Category Specifics, Business Policies, live Margin % preview showing eBay 17.1% fee breakdown)
   - `5. Orders Queue` (Paid orders, routing to exact supplier, tracking status)
   - `6. Audit Inbox & Tax Pack` (Flagged payment/COGS issues with 1-Click Fix buttons + Quarterly/Annual HMRC CSV export)
4. **Transparent Fee & Margin Preview**: Before clicking "Publish to eBay", user must clearly see Supplier Cost + Shipping + eBay Fees (incl. 20% fee VAT) + Net Profit (£ and %).
5. **Clear Sync & Health Indicators**: Every connection must display last sync timestamp, connection status (Healthy / Retrying / Circuit Open), and stale-feed warnings.
6. **Legal & Tax Disclaimer**: Tax screens must visibly display: *"Bookkeeping & tax preparation estimates only — not regulated tax advice."*

---

## 4. Spec-Driven AI Development Rules (Execution Discipline)
1. **Mandatory Pre-Read**: Before writing or editing any code, the AI must read `AGENT_RULES.md`, `ARCHITECTURE.md`, and `UI_DESIGN.md` and verify the change matches all schemas, module boundaries, and thin-UI rules.
2. **One Spec Per Feature Slice**: Before writing any code for a module, create a short `specs/<NN>-<module>.md` defining Entities, Endpoints, Rules, and Acceptance Criteria.
3. **Slice-by-Slice Verification**: AI writes code for ONE vertical slice at a time -> runs `dotnet build` & `dotnet test` (including `Architecture.Tests` and `Core.UnitTests`) -> user approves -> move to next slice.
4. **Contract First**: Freeze `Core.Contracts` & DB schema before writing adapter or UI code.
5. **Unit-Tested Core Math**: Every margin, multi-pack, safety-buffer, tax-slab, and audit-rule calculation must have passing xUnit tests before UI integration.
