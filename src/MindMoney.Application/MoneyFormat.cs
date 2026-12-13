using System.Globalization;

namespace MindMoney.Application;

public static class MoneyFormat
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-MA");
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    public static string Dh(decimal amount, bool decimals = true)
        => amount.ToString(decimals ? "N2" : "N0", French) + " DH";

    public static string SignedDh(decimal amount)
        => (amount >= 0 ? "+" : "-") + Math.Abs(amount).ToString("N2", French) + " DH";

    public static string Percent(double ratio, bool decimals = false)
        => ratio.ToString(decimals ? "P1" : "P0", English);

    public static string ShortDate(DateOnly date)
        => date.ToString("dd MMM yyyy", English);

    public static string DayMonth(DateOnly date)
        => date.ToString("dd MMM", English);

    public static string Month(DateOnly month)
        => month.ToString("MMMM yyyy", English);

    public static string MonthShort(DateOnly month)
        => month.ToString("MMM", English);

    public static string MonthAndYear(DateOnly month)
        => month.ToString("MMM yyyy", English);

    public static string Year(int year) => year.ToString(CultureInfo.InvariantCulture);
}
