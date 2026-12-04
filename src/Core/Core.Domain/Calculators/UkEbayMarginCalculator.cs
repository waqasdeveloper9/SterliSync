namespace Core.Domain.Calculators;

public sealed record MarginCalculationInput(
    decimal SellingPriceGbp,
    decimal UnitCostGbp,
    int PackSize,
    decimal SupplierShippingGbp,
    bool IsSupplierVatIncluded,
    bool IsSellerVatRegistered,
    decimal CategoryFvfPercent,
    decimal AdRatePercent,
    decimal ReturnsBufferPercent,
    decimal MinMarginPercent);

public sealed record MarginCalculationResult(
    decimal SellingPriceGbp,
    decimal AdjustedUnitCostGbp,
    decimal TotalSupplierCostGbp,
    decimal FixedEbayFeeGbp,
    decimal BaseEbayFeeGbp,
    decimal AdFeeGbp,
    decimal EbayFeeVatGbp,
    decimal ReturnsReserveGbp,
    decimal NetProfitGbp,
    decimal NetMarginPercent,
    bool IsSafeToPublish);

/// <summary>
/// Pure 2026 UK eBay Business Seller fee, VAT, and net profit calculator.
/// </summary>
public static class UkEbayMarginCalculator
{
    private const decimal RegulatoryOperatingFeeRate = 0.0035m; // 0.35%
    private const decimal UkStandardVatRate = 0.20m;

    public static MarginCalculationResult Calculate(MarginCalculationInput input)
    {
        if (input.PackSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(input), "PackSize must be at least 1.");
        }

        if (input.SellingPriceGbp < 0 || input.UnitCostGbp < 0 || input.SupplierShippingGbp < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(input), "Monetary inputs cannot be negative.");
        }

        var adjustedUnitCost = !input.IsSupplierVatIncluded && !input.IsSellerVatRegistered
            ? RoundMoney(input.UnitCostGbp * (1m + UkStandardVatRate))
            : RoundMoney(input.UnitCostGbp);

        var totalSupplierCost = RoundMoney((adjustedUnitCost * input.PackSize) + input.SupplierShippingGbp);

        if (input.SellingPriceGbp == 0m)
        {
            return new MarginCalculationResult(
                0m, adjustedUnitCost, totalSupplierCost, 0m, 0m, 0m, 0m, 0m,
                -totalSupplierCost, 0m, false);
        }

        // eBay UK 2026 fixed fee: £0.30 up to £10, £0.40 over £10
        var fixedFee = input.SellingPriceGbp <= 10.00m ? 0.30m : 0.40m;
        var fvfFee = input.SellingPriceGbp * (input.CategoryFvfPercent / 100m);
        var regFee = input.SellingPriceGbp * RegulatoryOperatingFeeRate;
        var baseEbayFee = RoundMoney(fvfFee + regFee + fixedFee);

        var adFee = RoundMoney(input.SellingPriceGbp * (input.AdRatePercent / 100m));
        var feeVat = input.IsSellerVatRegistered
            ? 0m
            : RoundMoney((baseEbayFee + adFee) * UkStandardVatRate);

        var returnsReserve = RoundMoney(input.SellingPriceGbp * (input.ReturnsBufferPercent / 100m));

        var netProfit = RoundMoney(
            input.SellingPriceGbp - totalSupplierCost - baseEbayFee - adFee - feeVat - returnsReserve);

        var netMarginPercent = Math.Round((netProfit / input.SellingPriceGbp) * 100m, 2, MidpointRounding.AwayFromZero);
        var isSafe = netMarginPercent >= input.MinMarginPercent;

        return new MarginCalculationResult(
            RoundMoney(input.SellingPriceGbp),
            adjustedUnitCost,
            totalSupplierCost,
            fixedFee,
            baseEbayFee,
            adFee,
            feeVat,
            returnsReserve,
            netProfit,
            netMarginPercent,
            isSafe);
    }

    private static decimal RoundMoney(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
