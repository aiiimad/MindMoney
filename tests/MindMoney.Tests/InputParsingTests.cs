using System.Globalization;
using MindMoney.Application;

namespace MindMoney.Tests;

public class InputParsingTests
{
    [Theory]
    [InlineData("1500", 1500)]
    [InlineData("1 500", 1500)]
    [InlineData("1 500,50", 1500.50)]
    [InlineData("1500.50", 1500.50)]
    [InlineData("1.500,50", 1500.50)]
    [InlineData("1,500.50", 1500.50)]
    [InlineData("1 234 567,89", 1234567.89)]
    [InlineData("2 000", 2000)]
    [InlineData("450 DH", 450)]
    public void TryAmount_accepts_common_formats(string input, double expected)
    {
        var success = InputParsing.TryAmount(input, out var amount);

        Assert.True(success, $"Expected '{input}' to parse.");
        Assert.Equal((decimal)expected, amount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-20")]
    [InlineData("12,34,56")]
    public void TryAmount_rejects_invalid_or_non_positive_values(string input)
    {
        var success = InputParsing.TryAmount(input, out _);

        Assert.False(success);
    }

    [Fact]
    public void TryAmount_can_allow_zero_for_partially_funded_goals()
    {
        Assert.True(InputParsing.TryAmount("0", out var amount, allowZero: true));
        Assert.Equal(0m, amount);
    }

    [Theory]
    [InlineData("2026-12-12", 2026, 12, 12)]
    [InlineData("12/12/2026", 2026, 12, 12)]
    [InlineData("01/02/2026", 2026, 2, 1)]
    [InlineData("31-01-2026", 2026, 1, 31)]
    public void TryDate_accepts_supported_date_formats(string input, int year, int month, int day)
    {
        var success = InputParsing.TryDate(input, out var date);

        Assert.True(success);
        Assert.Equal(new DateOnly(year, month, day), date);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a date")]
    [InlineData("2026-13-40")]
    public void TryDate_rejects_invalid_values(string input)
    {
        Assert.False(InputParsing.TryDate(input, out _));
    }

    [Fact]
    public void TryAmount_is_independent_of_the_current_culture()
    {
        var original = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            Assert.True(InputParsing.TryAmount("1 500,50", out var fromEnglish));
            Assert.Equal(1500.50m, fromEnglish);

            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            Assert.True(InputParsing.TryAmount("1500.50", out var fromFrench));
            Assert.Equal(1500.50m, fromFrench);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
