using Core.Domain.Calculators;

namespace Core.UnitTests;

public sealed class UkTaxEstimatorTests
{
    [Fact]
    public void Estimate_ProfitUnderPersonalAllowance_ReturnsZeroTax()
    {
        var result = UkTaxEstimator.Estimate(new TaxEstimationInput(
            GrossTurnoverGbp: 30000m,
            TotalAllowableExpensesGbp: 20000m,
            OtherTaxableIncomeGbp: 0m));

        Assert.Equal(10000m, result.NetTaxableProfitGbp);
        Assert.Equal(12570m, result.RemainingPersonalAllowanceGbp);
        Assert.Equal(0m, result.TaxableProfitOverAllowanceGbp);
        Assert.Equal(0m, result.TotalEstimatedTaxDueGbp);
        Assert.False(result.MtdThresholdReached);
    }

    [Fact]
    public void Estimate_TwentyThousandProfit_Computes20PercentTaxPlus6PercentClass4Nic()
    {
        var result = UkTaxEstimator.Estimate(new TaxEstimationInput(
            GrossTurnoverGbp: 55000m,
            TotalAllowableExpensesGbp: 35000m,
            OtherTaxableIncomeGbp: 0m));

        // 20000 - 12570 = 7430 taxable
        // Income Tax 20% = 1486.00; Class 4 NI 6% = 445.80; Total = 1931.80
        Assert.Equal(7430m, result.TaxableProfitOverAllowanceGbp);
        Assert.Equal(1486.00m, result.EstimatedIncomeTaxGbp);
        Assert.Equal(445.80m, result.EstimatedClass4NicGbp);
        Assert.Equal(1931.80m, result.TotalEstimatedTaxDueGbp);
        Assert.True(result.MtdThresholdReached); // >= £50k
        Assert.False(result.VatThresholdReached); // < £90k
    }

    [Fact]
    public void Estimate_PartnerWithOtherPayeIncome_ReducesRemainingAllowance()
    {
        var result = UkTaxEstimator.Estimate(new TaxEstimationInput(
            GrossTurnoverGbp: 25000m,
            TotalAllowableExpensesGbp: 15000m, // 10,000 profit
            OtherTaxableIncomeGbp: 5570m));   // Leaves £7,000 allowance

        Assert.Equal(7000m, result.RemainingPersonalAllowanceGbp);
        Assert.Equal(3000m, result.TaxableProfitOverAllowanceGbp);
        Assert.Equal(780.00m, result.TotalEstimatedTaxDueGbp); // 3000 * 26%
    }
}
