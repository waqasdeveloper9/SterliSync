# Spec 01: Core Foundation, Domain Math & Architecture Guardrails

**Goal:** Scaffold the `.NET 10` Modular Monolith solution, freeze `Core.Domain` pure business math, define `Core.Contracts` interfaces, configure PostgreSQL persistence (Neon-ready), and lock `NetArchTest` + `xUnit` + GitHub Actions CI so every future slice builds on verified rules.

---

## 1. Deliverables in This Slice
1. **Solution & Projects (`EbayAutomation.sln`)**:
   - `src/Core/Core.Domain`
   - `src/Core/Core.Contracts`
   - `src/Infrastructure/Infrastructure.Persistence`
   - `src/Host/Host.WebApp` *(minimal shell ready for MudBlazor + Dockerfile + `/health` endpoint)*
   - `tests/Core.UnitTests` *(xUnit)*
   - `tests/Architecture.Tests` *(NetArchTest.Rules)*
2. **CI & Deployment Readiness**:
   - `.github/workflows/ci.yml` (`dotnet restore`, `dotnet build`, `dotnet test`)
   - `Dockerfile` (multi-stage `.NET 10` SDK -> ASP.NET runtime for Render)

---

## 2. Core Domain Calculators & Rules (`Core.Domain`)

### A. `SafeStockCalculator` (Strictly NO Oversell)
- Inputs: `rawStockQty`, `reservedQty`, `safetyBuffer`, `packSize` (`>= 1`).
- Formula:
  $$\text{Available} = \max(0, \text{rawStockQty} - \text{reservedQty})$$
  $$\text{SafeEbayQty} = \max\left(0, \left\lfloor \frac{\text{Available} - \text{safetyBuffer}}{\text{packSize}} \right\rfloor\right)$$
- Guard: Throws `ArgumentOutOfRangeException` if `packSize < 1` or `safetyBuffer < 0`.

### B. `UkEbayMarginCalculator` (2026 UK Business Seller Rules)
- Inputs: `sellingPriceGbp`, `unitCostGbp`, `packSize`, `supplierShippingGbp`, `isSupplierVatIncluded`, `isSellerVatRegistered`, `categoryFvfPercent` (e.g., `11.9` or `6.9`), `adRatePercent`, `returnsBufferPercent`, `minMarginPercent`.
- Rules:
  - Adjusted Supplier Unit Cost = `!isSupplierVatIncluded && !isSellerVatRegistered ? unitCostGbp * 1.20m : unitCostGbp`
  - `TotalSupplierCost` = `(AdjustedUnitCost * packSize) + supplierShippingGbp`
  - `FixedFee` = `sellingPriceGbp <= 10.00m ? 0.30m : 0.40m`
  - `BaseEbayFee` = `(sellingPriceGbp * categoryFvfPercent / 100m) + (sellingPriceGbp * 0.0035m) + FixedFee`
  - `AdFee` = `sellingPriceGbp * adRatePercent / 100m`
  - `FeeVat` = `isSellerVatRegistered ? 0m : (BaseEbayFee + AdFee) * 0.20m`
  - `ReturnsReserve` = `sellingPriceGbp * returnsBufferPercent / 100m`
  - `NetProfitGbp` = `sellingPriceGbp - TotalSupplierCost - BaseEbayFee - AdFee - FeeVat - ReturnsReserve`
  - `NetMarginPercent` = `sellingPriceGbp > 0 ? (NetProfitGbp / sellingPriceGbp) * 100m : 0m`
  - `IsSafeToPublish` = `NetMarginPercent >= minMarginPercent`

### C. `UkTaxEstimator` (2026/27 Sole Trader England/Wales/NI)
- Inputs: `grossTurnoverGbp`, `totalAllowableExpensesGbp`, `otherTaxableIncomeGbp`.
- Rules:
  - `NetTaxableProfit` = `Max(0, grossTurnoverGbp - totalAllowableExpensesGbp)`
  - `RemainingPersonalAllowance` = `Max(0, 12570m - otherTaxableIncomeGbp)`
  - `TaxableAboveAllowance` = `Max(0, NetTaxableProfit - RemainingPersonalAllowance)`
  - Basic bracket (`<= 37700m` taxable slice, i.e., total up to `50270m`): `20%` Income Tax + `6%` Class 4 NIC = `26%`.
  - Higher bracket (`> 37700m` taxable slice): `40%` Income Tax + `2%` Class 4 NIC = `42%`.
  - Threshold Warnings: `MtdAlert` (`>= 50000m` Apr 2026), `VatAlert` (`>= 90000m`).

---

## 3. Core Contracts (`Core.Contracts`)
Define clean interfaces & DTOs (no implementation details):
- `ISupplierAdapter`: `ProviderType`, `FetchCatalogAsync`, `FetchStockUpdatesAsync`, `SubmitOrderAsync`, `FetchTrackingAsync`
- `IChannelAdapter`: `ChannelType`, `PublishListingAsync`, `UpdatePriceAndStockAsync`, `PullOrdersAsync`, `PushTrackingAsync`
- `IAuditRuleEngine`: `EvaluateAsync(TenantId, CancellationToken)`
- `ISecretProtector`: `Encrypt(string)`, `Decrypt(string)`

---

## 4. PostgreSQL Persistence (`Infrastructure.Persistence`)
- `AppDbContext` using **Npgsql** with `EnableRetryOnFailure(5, 10s, null)` for Neon serverless cold starts.
- 4 Schemas configured (`identity`, `catalog`, `orders`, `accounting`) with core V1 tables, `TenantId` query filter, `UNIQUE` idempotency constraints (`EbayOrderId`, `ExternalTransactionId`, `PayoutId`), and `xmin` optimistic concurrency on `SupplierItems`.

---

## 5. Acceptance Criteria (Done Gate)
1. `dotnet build` succeeds with zero errors/warnings on `.NET 10`.
2. `Core.UnitTests` covers all edge cases for `SafeStockCalculator`, `UkEbayMarginCalculator`, and `UkTaxEstimator` (all green).
3. `Architecture.Tests` verifies:
   - `Core.Domain` has zero dependencies on EF Core, ASP.NET, or Infrastructure.
   - `Host.WebApp` never references `Suppliers.*` or `Channels.*` internals directly outside registration/contracts.
4. `Dockerfile` builds cleanly (or verified syntax) and `/health` returns `200 OK`.
