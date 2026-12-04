namespace Core.Domain.Calculators;

/// <summary>
/// Pure anti-oversell quantity calculation supporting multi-store reservations and multi-pack bundles.
/// </summary>
public static class SafeStockCalculator
{
    public static int CalculateSafeEbayQuantity(
        int rawStockQty,
        int reservedQty,
        int safetyBuffer,
        int packSize)
    {
        if (packSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(packSize), "Pack size must be at least 1.");
        }

        if (safetyBuffer < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(safetyBuffer), "Safety buffer cannot be negative.");
        }

        if (reservedQty < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(reservedQty), "Reserved quantity cannot be negative.");
        }

        var available = Math.Max(0, rawStockQty - reservedQty);
        var sellableUnits = available - safetyBuffer;

        if (sellableUnits <= 0)
        {
            return 0;
        }

        return sellableUnits / packSize;
    }
}
