using Core.Domain.Calculators;

namespace Core.UnitTests;

public sealed class SafeStockCalculatorTests
{
    [Theory]
    [InlineData(48, 3, 2, 3, 14)] // (45 - 2) / 3 = 14
    [InlineData(10, 0, 2, 1, 8)]  // 8 units safe
    [InlineData(2, 0, 2, 1, 0)]   // Hits buffer -> 0
    [InlineData(4, 3, 2, 1, 0)]   // Multi-store reservation leaves 1 < buffer -> 0
    [InlineData(5, 0, 1, 3, 1)]   // 4 / 3 = 1 pack
    [InlineData(4, 0, 2, 3, 0)]   // 2 / 3 = 0 full packs
    [InlineData(0, 5, 2, 1, 0)]   // Oversold edge -> safely 0
    public void CalculateSafeEbayQuantity_RespectsBufferReservationAndPackSize(
        int raw, int reserved, int buffer, int packSize, int expected)
    {
        var result = SafeStockCalculator.CalculateSafeEbayQuantity(raw, reserved, buffer, packSize);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateSafeEbayQuantity_ThrowsOnInvalidPackSize()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SafeStockCalculator.CalculateSafeEbayQuantity(10, 0, 2, 0));
    }

    [Fact]
    public void CalculateSafeEbayQuantity_ThrowsOnNegativeBuffer()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SafeStockCalculator.CalculateSafeEbayQuantity(10, 0, -1, 1));
    }
}
