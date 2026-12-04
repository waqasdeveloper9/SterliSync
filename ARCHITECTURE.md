# SterliSync — System Architecture (`ARCHITECTURE.md`)

**Goal:** Build a scalable, multi-tenant `.NET 10` SaaS & automation platform connecting **multiple Supplier Sources** (Shopify, CJdropshipping, UK Trade Wholesaler CSVs, future Avasam) to **multiple eBay UK Stores**, with strict anti-oversell protection and self-auditing UK Sole Trader tax bookkeeping.

---

## 1. Core Design Style: Modular Monolith
- **Single Deployable Process:** Runs on one low-cost Ubuntu Linux VPS (`£0–£5/mo`) using **ASP.NET Core + Hangfire + PostgreSQL**.
- **Strict Module Isolation:** Business modules never access each other's internal classes or database tables directly. They communicate only through **`Core.Contracts`** interfaces and domain events.
- **Easy Expansion:** Adding a new supplier (e.g., Avasam) or marketplace (e.g., Amazon UK) only requires adding a new adapter class implementing `ISupplierAdapter` or `IChannelAdapter`. Existing modules stay untouched.

---

## 2. Solution & Project Layout (.NET 10 LTS)

```text
EbayAutomation.sln
├── src/
│   ├── Core/
│   │   ├── Core.Domain/              # Pure Entities, Money/Tax/Margin/Stock Calculators, Domain Events
│   │   └── Core.Contracts/           # Interfaces: ISupplierAdapter, IChannelAdapter, IAuditRuleEngine
│   ├── Infrastructure/
│   │   └── Infrastructure.Persistence/ # PostgreSQL + EF Core (4 isolated schemas), AES-256 Token Encryption
│   ├── Modules/
│   │   ├── Suppliers.Abstractions/   # Shared HTTP resilience, CSV helpers, Carrier mapper
│   │   ├── Suppliers.CJ/             # CJdropshipping REST API + Free Sandbox Adapter
│   │   ├── Suppliers.Shopify/        # Shopify GraphQL Admin API + HMAC Webhooks Adapter
│   │   ├── Suppliers.CsvFeed/        # UK Trade Wholesaler CSV / URL / SFTP Feed Adapter
│   │   ├── Channels.EbayUk/          # eBay OAuth2, Digital Signatures, Inventory/Fulfillment/Finances, Deletion Webhook
│   │   └── Accounting.UkTax/         # Append-only Ledger, Payout Reconciliation, Self-Audit Engine, SA103/MTD Reports
│   └── Host/
│       └── Host.WebApp/              # Blazor Web App + MudBlazor UI + Hangfire Server & Dashboard
└── tests/
    ├── Core.UnitTests/               # Pure xUnit tests for Margin, Multi-Pack, Tax Slabs, Audit Rules
    ├── Architecture.Tests/           # NetArchTest rules enforcing module boundaries at build time
    └── Integration.Tests/            # DB idempotency, concurrency locks, and Sandbox adapter tests
```

---

## 3. Multi-Tenancy, Security & Team Roles
- **Tenant Isolation (`TenantId`):** Every business table includes `TenantId` enforced via EF Core Global Query Filters. Customer A can never see Customer B's data.
- **Role Separation per Tenant:**
  - **`Owner` (UK Store Holder):** Full access (OAuth connect, UK Tax Profile, Bank/Payout view, Billing, Invite Team).
  - **`TechLead / Operator` (Remote Tech Support):** Manages listings, supplier mappings, sync health, orders, and audit fixes without seeing sensitive personal/bank credentials.
- **Secret Storage:** All eBay OAuth Refresh Tokens and Supplier API tokens are encrypted at rest using **ASP.NET Core Data Protection (AES-256)**. User eBay passwords are never stored.

---

## 4. PostgreSQL Database Design (4 Isolated Schemas)

### Schema 1: `identity`
- `Tenants` (`Id`, `Name`, `PlanTier`, `CreatedUtc`)
- `Users` (`Id`, `Email`, `PasswordHash`, `FullName`)
- `TenantMemberships` (`TenantId`, `UserId`, `Role`: `Owner | TechLead`)
- `SecurityAuditLogs` (`TenantId`, `ActorUserId`, `Action`, `TimestampUtc`)

### Schema 2: `catalog` *(Many-to-Many Connections & Anti-Oversell)*
- `SupplierConnections` (`Id`, `TenantId`, `ProviderType`: `CJ | Shopify | CsvFeed`, `DisplayName`, `EncryptedCredentials`, `DispatchMode`: `ApiAutoWallet | CsvBatchExport | SemiManual1Click`, `IsVatIncluded`, `DefaultShippingCost`, `IsActive`)
- `ChannelConnections` (`Id`, `TenantId`, `ChannelType`: `EbayUk`, `StoreName`, `MarketplaceId`, `EncryptedOAuthTokens`, `IsActive`)
- `EbayBusinessProfiles` (`ChannelConnectionId`, `MerchantLocationKey`, `UkPostcode`, `FulfillmentPolicyId`, `ReturnPolicyId`, `PaymentPolicyId`)
- `SupplierItems` (`Id`, `TenantId`, `SupplierConnectionId`, `ExternalVariantId`, `SupplierSku`, `BarcodeEan`, `Title`, `WholesalePrice`, `RawStockQty`, `ReservedQty`, `RowVersion/xmin` *(optimistic concurrency)*, `UpdatedUtc`)
- `ProductListings` (`Id`, `TenantId`, `ChannelConnectionId`, `EbaySku` *(unique prefixed)*, `SupplierItemId`, `PackSize`, `SafetyBuffer`, `EbayCategoryId`, `CategoryFvfPercent`, `MinMarginPercent`, `AdRatePercent`, `TargetPrice`, `OfferId`, `EbayListingId`, `SyncStatus`)
- `CarrierMappings` (`SupplierNamePattern`, `EbayCarrierCode` e.g. `Royal Mail`, `Evri`, `DPD`, `Yodel`)

### Schema 3: `orders` *(Idempotent Order & Sync State)*
- `EbayOrders` (`Id`, `TenantId`, `ChannelConnectionId`, `EbayOrderId` *(UNIQUE per channel)*, `OrderStatus`, `BuyerUsername`, `TotalPaid`, `OrderedUtc`)
- `SupplierDispatches` (`Id`, `TenantId`, `EbayOrderId`, `SupplierConnectionId`, `DispatchMode`, `SupplierOrderRef`, `ActualCost`, `SupplierInvoiceRef`, `TrackingNumber`, `CarrierCode`, `TrackingPushedToEbayUtc`, `Status`)
- `BuyerMessagesLog` (`Id`, `TenantId`, `EbayOrderId`, `MessageType`, `SentUtc`)
- `SyncCursors` (`Id`, `ConnectionId`, `SyncType`, `LastSuccessfulSyncUtc`, `ConsecutiveFailures`, `CircuitState`: `Closed | Open`, `NextRetryUtc`)

### Schema 4: `accounting` *(Append-Only UK Tax & Self-Audit)*
- `UkTaxProfiles` (`TenantId`, `TaxYear`, `IsVatRegistered`, `IsScottishTaxpayer`, `OtherTaxableIncome`, `MtdThresholdGbp`)
- `FinancialLedgerEntries` (`Id`, `TenantId`, `ChannelConnectionId`, `ExternalTransactionId` *(UNIQUE)*, `EbayOrderId`, `EntryType`: `Sale | Fee | FeeVat | RegulatoryFee | AdFee | Refund | Cogs | Adjustment`, `AmountGbp`, `BookedUtc`) *(Append-Only: never UPDATE/DELETE)*
- `PayoutBatches` (`Id`, `TenantId`, `ChannelConnectionId`, `PayoutId` *(UNIQUE)*, `PayoutAmountGbp`, `PayoutDateUtc`, `IsReconciled`)
- `OverheadExpenses` (`Id`, `TenantId`, `Category`: `Vps | Software | Accountant | Other`, `Description`, `AmountGbp`, `ExpenseDate`, `ReceiptRef`)
- `AuditIssues` (`Id`, `TenantId`, `RuleCode`, `Severity`: `Critical | Warning`, `ReferenceId`, `Description`, `SuggestedActionType`, `SuggestedPayloadJson`, `Status`: `Open | ApprovedFixed | Dismissed`)
- `SystemAlerts` (`Id`, `TenantId`, `AlertType`, `Message`, `IsRead`, `CreatedUtc`)

---

## 5. Core Domain Math & Business Guardrails (`Core.Domain`)

1. **No-Oversell Stock Formula:**
   $$\text{SafeEbayQty} = \max\left(0, \left\lfloor \frac{(\text{RawStockQty} - \text{ReservedQty}) - \text{SafetyBuffer}}{\text{PackSize}} \right\rfloor\right)$$
   - When multiple eBay stores map to the same `SupplierItemId`, orders update `ReservedQty` atomically using PostgreSQL `xmin` concurrency and trigger immediate stock sync across all linked eBay stores.
2. **True UK eBay Margin Calculator:**
   - Resolves supplier cost (adds 20% VAT if `IsVatIncluded == false` and seller is not VAT-registered) + supplier shipping.
   - Deducts eBay fees: Category FVF (`6.9%` / `11.9%` / etc.) + `0.35%` Regulatory Fee + Fixed Fee (`£0.30` if `<= £10`, `£0.40` if `> £10`) + **20% VAT on eBay fees** (if not VAT-registered) + optional Ad % + Returns Buffer %.
   - Blocks auto-listing or flags an alert if Net Margin % drops below `MinMarginPercent`.
3. **2026/27 UK Sole Trader Tax Estimator:**
   - Gross Sales vs MTD thresholds (`£50k` Apr 2026, `£30k` Apr 2027, `£20k` Apr 2028) & `£90k` VAT threshold.
   - Annual Net Profit = Gross Sales − Refunds − COGS − eBay Fees − Overhead Expenses.
   - Applies remaining Personal Allowance (`£12,570` minus `OtherTaxableIncome`), then calculates `20%` Income Tax + `6%` Class 4 NIC (`£12,571–£50,270`) and higher bands (`40% + 2%` above `£50,270`).

---

## 6. External Integration & Resilience Rules

1. **eBay UK (`Channels.EbayUk`):**
   - OAuth2 (`2hr` access token, `18mo` refresh token refreshed automatically on expiry/401).
   - 3-Step Publish (`PUT inventory_item` $\rightarrow$ `POST offer` $\rightarrow$ `POST publish`) + `bulk_migrate_listing` for existing seller listings + `Taxonomy API` for category specifics.
   - `Finances API` (`getTransactions`, `getPayouts`) signed with UK **Cryptographic Digital Signatures**.
   - Mandatory **Marketplace Account Deletion Webhook** endpoint.
   - Auto Buyer Responder via eBay Messages/Post-Order APIs (sends polite dispatch & tracking updates).
2. **Shopify Suppliers (`Suppliers.Shopify`):**
   - **GraphQL Admin API only** (no deprecated REST product endpoints).
   - `HMAC-SHA256` verification on all webhooks (`inventory_levels/update`, `fulfillments/create`, plus GDPR webhooks if public).
3. **Network Recovery & Fault Tolerance:**
   - **15-Minute Overlap Cursor:** On reconnect, query from `LastSuccessfulSyncUtc - 15m`; `UNIQUE` DB keys drop duplicates safely.
   - **Polly + Hangfire:** Per-connection job queues with exponential backoff on HTTP `429` and Circuit Breaker after repeated timeouts.
   - **2-Hour Stale-Feed Kill Switch:** If a supplier feed fails for `> 2 hours`, freeze/zero risky listings on eBay and raise a `Critical` `SystemAlert`.

---

## 7. Self-Auditing Engine (`IAuditRuleEngine`)
Runs identically on **Live Transaction Ingestion** and **Nightly Scheduled Audit**:
1. `PAYOUT_MISMATCH`: Checks `Sum(Transactions in Payout) == PayoutAmountGbp` $\rightarrow$ Action: re-fetch missing fees/adjustments from Finances API.
2. `FEE_SPIKE`: Checks actual eBay deduction against expected category fee + VAT $\rightarrow$ Action: alert + recalculate listing price.
3. `MISSING_COGS`: Sale older than 24h without linked `SupplierDispatch` cost $\rightarrow$ Action: attach default SKU cost or manual receipt.
4. `LOW_MARGIN`: Net profit dropped below `MinMarginPercent` $\rightarrow$ Action: 1-click raise eBay price or set Qty to `0`.
5. `UNMATCHED_REFUND`: eBay `Refund` entry without corresponding supplier credit note $\rightarrow$ Action: log pending supplier refund check.

All approved fixes write **new append-only adjustment rows** to `FinancialLedgerEntries`—preserving complete audit history.

---

## 8. 3-Layer Testing Gate (Required Before Any Slice Is Done)
1. **`Core.UnitTests` (xUnit):** 100% pass on stock buffer math, fee/VAT math, tax bands, and all 5 audit rules.
2. **`Architecture.Tests` (NetArchTest):** Enforces that UI never touches Persistence/Suppliers directly and modules stay decoupled.
3. **`Integration.Tests`:** Verifies PostgreSQL concurrency (`ReservedQty` race condition), idempotent order/transaction inserts, and Sandbox API clients.

---

## 9. Phase 0: 7–10 Day Deployable Portfolio MVP (£0 Cloud Stack)
To produce a live, clickable URL immediately for freelance clients and `.NET` job applications while keeping full V1/V2 extensibility:
- **Free Cloud Hosting:** **Render** (Docker Web Service) + **Neon** (Free Serverless PostgreSQL).
- **Cold-Start Resilience:** EF Core `UseNpgsql` must enable `EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: 10s)` to handle Neon/Render wake-ups cleanly.
- **CI Pipeline:** `.github/workflows/ci.yml` runs `dotnet build` + `dotnet test` automatically on every push.
- **Included in Phase 0:** `Core.Domain` + `Core.Contracts`, `Infrastructure.Persistence`, `Channels.EbayUk` (Sandbox OAuth + Inventory/Fulfillment), `Suppliers.Shopify` (Dev Store GraphQL + HMAC webhook), `Suppliers.CsvFeed`, Hangfire + Polly retries, `Core.UnitTests` + `Architecture.Tests`, and MudBlazor UI with **1-Click Demo Seed Mode** (`DemoSeedService`) so visitors can explore live data immediately.
- **Deferred to Phase 1/2 (Post-Validation):** Full multi-tenant SaaS billing, `bulk_migrate_listing`, UK Digital Signatures live Finances API sync, and full MTD submissions.
