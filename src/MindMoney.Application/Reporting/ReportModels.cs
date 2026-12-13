using MindMoney.Core.Analytics;
using MindMoney.Core.Models;

namespace MindMoney.Application.Reporting;

public enum ReportPeriod
{
    Monthly = 0,
    Annual = 1
}

public enum ReportFormat
{
    Csv = 0,
    Html = 1
}

public sealed record ReportCategoryLine(
    int CategoryId,
    string Name,
    string Icon,
    string Color,
    decimal Amount,
    double Share,
    decimal PreviousAmount,
    string AmountText,
    string ShareText,
    string ChangeText,
    bool IsUp,
    bool IsNew);

public sealed record FinancialReport(
    ReportPeriod Period,
    string Title,
    string RangeLabel,
    string ComparisonLabel,
    DateOnly From,
    DateOnly ToExclusive,
    decimal Income,
    decimal Expense,
    decimal Net,
    double SavingsRate,
    decimal PreviousIncome,
    decimal PreviousExpense,
    int TransactionCount,
    int MonthsWithData,
    IReadOnlyList<MonthlyPoint> Trend,
    IReadOnlyList<ReportCategoryLine> Categories,
    HealthBreakdown Health,
    IReadOnlyList<Insight> Insights,
    ForecastResult Forecast,
    IReadOnlyList<SavingsGoal> Goals,
    IReadOnlyList<GoalContribution> Contributions)
{
    public string PeriodLabel => Period == ReportPeriod.Monthly ? "Monthly report" : "Annual report";
    public string IncomeText => MoneyFormat.Dh(Income, false);
    public string ExpenseText => MoneyFormat.Dh(Expense, false);
    public string NetText => MoneyFormat.SignedDh(Net);
    public string SavingsRateText => Income <= 0 ? "—" : MoneyFormat.Percent(SavingsRate);
    public string PreviousIncomeText => MoneyFormat.Dh(PreviousIncome, false);
    public string PreviousExpenseText => MoneyFormat.Dh(PreviousExpense, false);
    public string TransactionCountText => $"{TransactionCount:N0} transaction{(TransactionCount == 1 ? string.Empty : "s")}";
    public string ForecastSummary =>
        $"Next period forecast: income {MoneyFormat.Dh(Forecast.ExpectedIncome, false)}, " +
        $"expenses {MoneyFormat.Dh(Forecast.ExpectedExpense, false)}, net {MoneyFormat.SignedDh(Forecast.ExpectedNet)}.";
}
