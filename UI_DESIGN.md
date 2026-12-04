# SterliSync — UI Design Spec (`UI_DESIGN.md`)

**Stack:** Blazor Web App (.NET 10) + **MudBlazor**  
**Core Rule:** **Thin UI Only.** Razor components contain zero business, fee, margin, stock, or tax formulas. They bind strictly to Backend Application Services & DTOs.

---

## 1. Visual Theme & Shell Layout
- **Brand Palette:**
  - Primary: `#1E3A8A` (Deep Navy) | Accent: `#2563EB`
  - Profit/Healthy: `#16A34A` | Warning (MTD/Low Margin): `#D97706` | Critical (Kill-Switch/Audit): `#DC2626`
- **Global Shell (`MainLayout.razor`):**
  - **Left Persistent `MudDrawer`:**
    - **Client / Tenant Switcher** (`MudSelect` for multi-client / agency management)
    - 6 core navigation links (`Overview`, `Connections & Rules`, `Supplier Catalog`, `Product Mapper`, `Orders Queue`, `Audit & Tax Pack`)
    - Role indicator (`Owner` vs `TechLead` — hides sensitive bank/revoke/tax-export controls from `TechLead`)
  - **Top `MudAppBar`:**
    - Active eBay Store filter dropdown (`All Stores` or specific store)
    - Global Sync Health / Kill-Switch alert pill (links to `/connections`)
    - Unresolved Audit Issues counter chip (links to `/accounting`)
    - Light/Dark toggle

---

## 2. The 6 Core Screens

### Screen 1: `Overview` (`/`)
- **Top KPI Row (3 `MudCard`s):** Gross Sales (£), Allowable Expenses (COGS + eBay Fees + Overheads), True Taxable Net Profit (£ and %).
- **HMRC Compliance Panel:**
  - `MudProgressLinear` for **MTD Turnover** (`£50k / £30k / £20k` threshold based on tax year)
  - `MudProgressLinear` for **UK VAT Registration** (`£90,000` rolling 12-month sales)
  - Remaining Personal Allowance & Estimated Tax Due chip
- **Critical System Alerts & Action Required (`MudAlert` list):** Displays Stale-Feed Kill-Switch alerts, Audit Issues, and orders waiting for dispatch.

### Screen 2: `Connections & Rules` (`/connections`) *(3 Sub-Tabs)*
- **Tab 1 — `Channels & Suppliers`:**
  - **eBay UK Stores:** Store card with OAuth status, Token expiry, `Location`, `Business Policies`, `Digital Signature` readiness badges, `[Sync Now]`, `[Sync Logs]` modal, and `[+ Connect eBay Store]`.
  - **Supplier Sources (Multi-Store):** Shopify / CJ / CSV cards showing `DispatchMode`, `VAT Included/Ex-VAT` flag, Last Sync time, **Circuit Breaker / 2-Hr Kill-Switch status**, error reason, and **`[Reset Circuit & Re-Sync]`** button.
- **Tab 2 — `Carrier Mapper & Auto-Responder`:**
  - `CarrierMappings` table (`Supplier String` $\rightarrow$ `eBay Carrier Code` e.g. `Royal Mail`, `Evri`, `DPD`) + `[+ Add Rule]`.
  - Per-store **Auto Buyer Responder** toggle, editable polite dispatch message template (`{BuyerName}`, `{Carrier}`, `{TrackingNumber}`), and recent `BuyerMessagesLog` preview.
- **Tab 3 — `Team & Activity Log`:**
  - `Owner` invites/manages `TechLead` memberships + read-only `SecurityAuditLogs` feed.

### Screen 3: `Supplier Catalog` (`/catalog`) *(Staging Only — Never Auto-Published)*
- Filterable `MudDataGrid` showing: Supplier Source, SKU / EAN, Title, **Stock Breakdown (`Raw | Reserved | Available`)**, VAT-adjusted Unit Cost, and Mapping Status.
- Row selection + **`[Map Selected to eBay]`** button.

### Screen 4: `Product Mapper & Price Calculator` (`/mapper`) *(2 Sub-Tabs + Migration Modal)*
- **Header Action:** **`[Migrate Existing eBay Listings]`** modal (pulls manual eBay listings via `GetMyeBaySelling` and converts via `bulk_migrate_listing`).
- **Tab 1 — `Mapping & Profit Builder` (`MudGrid` Split Panel):**
  - **Left Panel:** Target eBay Store, Auto-Prefixed Unique SKU, Pack Size, Safety Buffer, Selling Price, Unit Cost, Supplier Shipping, Category FVF % (`6.9%` / `11.9%`), **Promoted Ads %**, **Returns Buffer %**, **Min Margin % Guard**, Taxonomy Item Specifics, Business Policy Profile.
  - **Right Panel (Backend Profit Breakdown Card):** Shows `Safe eBay Qty` (`Floor((Raw - Reserved - Buffer) / PackSize)`), Supplier Cost + Shipping, eBay Base Fees, Ads + Returns Buffer, `20% Fee VAT` *(£0 if VAT-registered)*, **True Net Profit (£ & %)**, and **`[Publish to eBay UK]`** (blocked if margin < Min Margin %).
- **Tab 2 — `Active Mapped Listings`:** Searchable table of live mappings with `[Edit]` and quick `[Pause (0 Qty)]` action.

### Screen 5: `Orders Queue` (`/orders`)
- Tabbed `MudTable`: `All` | `Needs Action` | `In CSV Batch` | `Synced ✓`.
- Shows eBay Order ID, `Store -> Supplier`, Item & Pack, Paid / COGS / Net, Dispatch Status, **`SupplierInvoiceRef`** (for MC011/HMRC), and Tracking #.
- Actions: `[Export CSV Batch]` + **`[Mark Paid & Attach Invoice/Tracking]` Modal** (`Actual Cost Paid`, `Supplier Invoice Ref #`, `eBay Carrier`, `Tracking Number`).

### Screen 6: `Audit Inbox & UK Tax Pack` (`/accounting`) *(3 Sub-Tabs)*
- **Permanent Legal Disclaimer `MudAlert` at Top:** *"Bookkeeping & tax preparation estimates only — not regulated UK tax or financial advice. All ledger entries are append-only."*
- **Tab 1 — `Self-Audit Inbox`:** Flagged anomalies (`MISSING_COGS`, `PAYOUT_MISMATCH`, `FEE_SPIKE`, `LOW_MARGIN`, `UNMATCHED_REFUND`) with **1-Click Valid Correction Buttons** (`Attach SKU Cost`, `Pull Missing Reg Fee`, `Raise Price`, `Dismiss`).
- **Tab 2 — `Bank Payouts Reconciliation`:** Table of `PayoutBatches` comparing Bank Deposit vs Summed Ledger Transactions (`Reconciled ✓` vs `Mismatch ⚠`).
- **Tab 3 — `UK Tax Pack & Overhead Expenses`:**
  - Editable **`UkTaxProfiles`** panel (`Other PAYE Income £`, `UK VAT Registered`, `Scottish Taxpayer`) showing live `Remaining Personal Allowance`, `Taxable Over Allowance`, and `Est. Income Tax + 6% Class 4 NI`.
  - Editable **`OverheadExpenses`** table (VPS, Software, Accountant) with `[+ Add Expense]` / delete.
  - **`[Export SA103 Tax CSV]`** button.

---

## 3. Phase 0 MVP UI Rules (Deployable Portfolio Demo)
- **Instant Visitor Demo Mode:** When launched on the public Render URL, visitors can click **`[Load Live Demo Data]`** (or auto-enter Demo Tenant) so all KPIs, Catalog (`Raw | Reserved | Available`), Product Mapper calculator, Orders, and Tax summary work immediately without requiring private eBay credentials.
- **Sandbox Live Mode Toggle:** Authenticated user/tester can connect real **eBay Sandbox** + **Shopify Partner Dev Store** keys to run live end-to-end sync in the same UI.
- **Phase 0 Screens Priority:** Build `Overview`, `Connections`, `Catalog`, `Product Mapper`, `Orders Queue`, and a compact `Tax & Profit Summary` first; expand `Carrier Mapper`, `Migration Modal`, and full `Audit Inbox` in Phase 1.
