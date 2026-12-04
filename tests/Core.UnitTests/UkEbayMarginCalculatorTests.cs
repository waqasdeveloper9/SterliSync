using Core.Domain.Calculators;

namespace Core.UnitTests;

public sealed class UkEbayMarginCalculatorTests
{
    [Fact]
    public void Calculate_NonVatRegistered_TwentyPoundGeneralDiyItem_ComputesExactFeesAndVat()
    {
        // Buy £10 all-in, Sell £20, Home/DIY 11.9%, 0% ads, 0% returns
        var result = UkEbayMarginCalculator.Calculate(new MarginCalculationInput(
            SellingPriceGbp: 20.00m,
            UnitCostGbp: 10.00m,
            PackSize: 1,
            SupplierShippingGbp: 0.00m,
            IsSupplierVatIncluded: true,
            IsSellerVatRegistered: false,
            CategoryFvfPercent: 11.9m,
            AdRatePercent: 0m,
            ReturnsBufferPercent: 0m,
            MinMarginPercent: 15m));

        Assert.Equal(0.40m, result.FixedEbayFeeGbp); // > £10 uses £0.40
        // 20 * 0.119 (2.38) + 20 * 0.0035 (0.07) + 0.40 = 2.85
        Assert.Equal(2.85m, result.BaseEbayFeeGbp);
        // 20% VAT on £2.85 = £0.57
        Assert.Equal(0.57m, result.EbayFeeVatGbp);
        Assert.Equal(6.58m, result.NetProfitGbp);
        Assert.Equal(32.90m, result.NetMarginPercent);
        Assert.True(result.IsSafeToPublish);
    }

    [Fact]
    public void Calculate_ExVatSupplierAndNonVatSeller_Adds20PercentToUnitCost()
    {
        var result = UkEbayMarginCalculator.Calculate(new MarginCalculationInput(
            SellingPriceGbp: 25.99m,
            UnitCostGbp: 3.90m, // Ex-VAT -> £4.68
            PackSize: 3,
            SupplierShippingGbp: 3.20m,
            IsSupplierVatIncluded: false,
            IsSellerVatRegistered: false,
            CategoryFvfPercent: 11.9m,
            AdRatePercent: 2.0m,
            ReturnsBufferPercent: 2.0m,
            MinMarginPercent: 15m));

        Assert.Equal(4.68m, result.AdjustedUnitCostGbp);
        Assert.Equal(17.24m, result.TotalSupplierCostGbp); // (4.68 * 3) + 3.20
        Assert.True(result.NetProfitGbp > 0m);
    }

    [Fact]
    public void Calculate_TenPoundOrder_UsesThirtyPenceFixedFee()
    {
        var result = UkEbayMarginCalculator.Calculate(new MarginCalculationInput(
            SellingPriceGbp: 10.00m,
            UnitCostGbp: 4.00m,
            PackSize: 1,
            SupplierShippingGbp: 0m,
            IsSupplierVatIncluded: true,
            IsSellerVatRegistered: false,
            CategoryFvfPercent: 11.9m,
            AdRatePercent: 0m,
            ReturnsBufferPercent: 0m,
            MinMarginPercent: 15m));

        Assert.Equal(0.30m, result.FixedEbayFeeGbp);
    }

    [Fact]
    public void Calculate_MarginBelowMinimum_BlocksPublish()
    {
        var result = UkEbayMarginCalculator.Calculate(new MarginCalculationInput(
            SellingPriceGbp: 15.00m,
            UnitCostGbp: 11.00m,
            PackSize: 1,
            SupplierShippingGbp: 2.50m,
            IsSupplierVatIncluded: true,
            IsSellerVatRegistered: false,
            CategoryFvfPercent: 11.9m,
            AdRatePercent: 0m,
            ReturnsBufferPercent: 0m,
            MinMarginPercent: 15m));

        Assert.False(result.IsSafeToPublish);
    }
}
