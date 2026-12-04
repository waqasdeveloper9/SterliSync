namespace Core.Domain.Calculators;

public sealed record TaxEstimationInput(
    decimal GrossTurnoverGbp,
    decimal TotalAllowableExpensesGbp,
    decimal OtherTaxableIncomeGbp,
    decimal MtdThresholdGbp = 50000m,
    decimal VatThresholdGbp = 90000m);

public sealed record TaxEstimationResult(
    decimal GrossTurnoverGbp,
    decimal NetTaxableProfitGbp,
    decimal RemainingPersonalAllowanceGbp,
    decimal TaxableProfitOverAllowanceGbp,
    decimal EstimatedIncomeTaxGbp,
    decimal EstimatedClass4NicGbp,
    decimal TotalEstimatedTaxDueGbp,
    bool MtdThresholdReached,
    bool VatThresholdReached);

/// <summary>
/// Pure 2026/27 UK Sole Trader (England/Wales/NI) tax and compliance estimator.
/// Note: Bookkeeping preparation estimate only — not regulated tax advice.
/// </summary>
public static class UkTaxEstimator
{
    private const decimal PersonalAllowanceGbp = 12570m;
    private const decimal BasicBandWidthGbp = 37700m; // £12,571 to £50,270

    public static TaxEstimationResult Estimate(TaxEstimationInput input)
    {
        var gross = Math.Max(0m, input.GrossTurnoverGbp);
        var netProfit = Math.Max(0m, gross - Math.Max(0m, input.TotalAllowableExpensesGbp));
        var otherIncome = Math.Max(0m, input.OtherTaxableIncomeGbp);

        var remainingAllowance = Math.Max(0m, PersonalAllowanceGbp - otherIncome);
        var taxableAboveAllowance = Math.Max(0m, netProfit - remainingAllowance);

        // Basic vs Higher band split based on total income position
        var basicBandRemaining = Math.Max(0m, BasicBandWidthGbp - Math.Max(0m, otherIncome - PersonalAllowanceGbp));
        var basicSlice = Math.Min(taxableAboveAllowance, basicBandRemaining);
        var higherSlice = Math.Max(0m, taxableAboveAllowance - basicSlice);

        var incomeTax = Math.Round((basicSlice * 0.20m) + (higherSlice * 0.40m), 2, MidpointRounding.AwayFromZero);
        var class4Nic = Math.Round((basicSlice * 0.06m) + (higherSlice * 0.02m), 2, MidpointRounding.AwayFromZero);

        return new TaxEstimationResult(
            Math.Round(gross, 2, MidpointRounding.AwayFromZero),
            Math.Round(netProfit, 2, MidpointRounding.AwayFromZero),
            Math.Round(remainingAllowance, 2, MidpointRounding.AwayFromZero),
            Math.Round(taxableAboveAllowance, 2, MidpointRounding.AwayFromZero),
            incomeTax,
            class4Nic,
            incomeTax + class4Nic,
            gross >= input.MtdThresholdGbp,
            gross >= input.VatThresholdGbp);
    }
}
