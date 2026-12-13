using MindMoney.Core.Models;

namespace MindMoney.Core.Analytics;

public sealed record MonthSummary(DateOnly Month, decimal Income, decimal Expense)
{
    public decimal Net => Income - Expense;
    public double SavingsRate => Income <= 0 ? 0 : (double)(Net / Income);
}

public sealed record MonthlyPoint(DateOnly Month, decimal Income, decimal Expense)
{
    public decimal Net => Income - Expense;
}

public sealed record CategorySlice(
    int CategoryId,
    string Name,
    string Icon,
    string Color,
    decimal Amount,
    double Share);

public sealed record BudgetUsage(
    int BudgetId,
    int CategoryId,
    string CategoryName,
    string Icon,
    string Color,
    decimal Limit,
    decimal Spent,
    decimal PreviousSpent = 0)
{
    public decimal Remaining => Limit - Spent;
    public double Ratio => Limit <= 0 ? 0 : (double)(Spent / Limit);
    public bool IsOver => Spent > Limit;
    public decimal Change => Spent - PreviousSpent;
    public bool IsTrendingUp => Change > 0;
}

public sealed record Insight(string Title, string Message, InsightKind Kind);

public sealed record HealthComponent(
    string Key,
    string Label,
    int Score,
    int Max,
    string Explanation)
{
    public double Percent => Max <= 0 ? 0 : Math.Clamp(Score / (double)Max * 100, 0, 100);
}

public sealed record HealthBreakdown(
    int Score,
    IReadOnlyList<HealthComponent> Components,
    string Summary)
{
    public string Label => Score switch
    {
        >= 80 => "Excellent",
        >= 65 => "Strong",
        >= 50 => "Stable",
        >= 35 => "Needs attention",
        _ => "At risk"
    };

    public HealthComponent Savings => Find("savings");
    public HealthComponent ExpenseControl => Find("expense");
    public HealthComponent Budgets => Find("budgets");
    public HealthComponent Consistency => Find("consistency");
    public HealthComponent Goals => Find("goals");
    public HealthComponent Buffer => Find("buffer");

    private HealthComponent Find(string key)
        => Components.FirstOrDefault(c => c.Key == key)
           ?? new HealthComponent(key, key, 0, 0, string.Empty);
}

public enum ForecastConfidence
{
    Low = 0,
    Medium = 1,
    High = 2
}

public sealed record ForecastResult(
    decimal ExpectedIncome,
    decimal ExpectedExpense,
    decimal ExpectedNet,
    decimal ProjectedBalance,
    decimal PotentialShortfall,
    int MonthsUsed,
    ForecastConfidence Confidence,
    string Note)
{
    public bool HasHistory => MonthsUsed > 0;
}

public enum AnomalySeverity
{
    Info = 0,
    Warning = 1
}

public sealed record Anomaly(
    string Title,
    string Message,
    AnomalySeverity Severity,
    DateOnly Date,
    decimal Amount,
    string CategoryName);

public sealed record RecurringObligation(
    string Name,
    string CategoryName,
    string Icon,
    decimal Amount,
    DateOnly NextDue,
    int Occurrences);

public sealed record SimulationInput(
    int? CategoryId,
    decimal CategoryReductionPercent,
    decimal AdditionalMonthlySavings,
    decimal OneTimePurchase,
    decimal RecurringExpenseIncrease,
    int HorizonMonths = 6);

public sealed record SimulationResult(
    decimal BaselineMonthlyIncome,
    decimal BaselineMonthlyExpense,
    decimal ScenarioMonthlyExpense,
    decimal BaselineMonthlySavings,
    decimal ScenarioMonthlySavings,
    decimal ProjectedCash,
    decimal AdditionalSavedOverHorizon,
    decimal SavingsRate,
    decimal PotentialShortfall,
    int MonthsToGoal,
    string? NextGoalName,
    decimal EmergencyBufferMonths,
    int MonthsOfHistory);
