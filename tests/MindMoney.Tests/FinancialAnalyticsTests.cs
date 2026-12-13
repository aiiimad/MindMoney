using MindMoney.Core.Analytics;
using MindMoney.Core.Models;

namespace MindMoney.Tests;

public class FinancialAnalyticsTests
{
    private static readonly DateOnly January = new(2026, 1, 1);
    private static readonly DateOnly February = new(2026, 2, 1);
    private static readonly DateOnly March = new(2026, 3, 1);

    private static Category Category(int id, string name, TransactionType type = TransactionType.Expense)
        => new() { Id = id, Name = name, Type = type, Icon = "•", Color = "#5B8CFF" };

    private static Transaction Entry(
        decimal amount,
        DateOnly date,
        Category category,
        TransactionType? type = null,
        string note = "")
        => new()
        {
            Amount = amount,
            Date = date,
            Type = type ?? category.Type,
            CategoryId = category.Id,
            Category = category,
            Note = note
        };

    [Fact]
    public void Summarize_only_counts_the_requested_month()
    {
        var rent = Category(1, "Rent");
        var salary = Category(2, "Salary", TransactionType.Income);
        var transactions = new[]
        {
            Entry(5000, new DateOnly(2026, 1, 5), salary),
            Entry(1200, new DateOnly(2026, 1, 10), rent),
            Entry(800, new DateOnly(2025, 12, 31), rent),
            Entry(4000, new DateOnly(2026, 2, 1), salary)
        };

        var summary = FinancialAnalytics.Summarize(transactions, January);

        Assert.Equal(new DateOnly(2026, 1, 1), summary.Month);
        Assert.Equal(5000m, summary.Income);
        Assert.Equal(1200m, summary.Expense);
        Assert.Equal(3800m, summary.Net);
        Assert.Equal(0.76, summary.SavingsRate, 2);
    }

    [Fact]
    public void MonthlyTrend_returns_oldest_first_and_pads_empty_months()
    {
        var rent = Category(1, "Rent");
        var salary = Category(2, "Salary", TransactionType.Income);
        var transactions = new[]
        {
            Entry(5000, new DateOnly(2026, 1, 3), salary),
            Entry(1200, new DateOnly(2026, 1, 10), rent),
            Entry(1300, new DateOnly(2026, 3, 10), rent)
        };

        var points = FinancialAnalytics.MonthlyTrend(transactions, March, 4);

        Assert.Equal(4, points.Count);
        Assert.Equal(new DateOnly(2025, 12, 1), points[0].Month);
        Assert.Equal(0m, points[0].Expense);
        Assert.Equal(new DateOnly(2026, 1, 1), points[1].Month);
        Assert.Equal(5000m, points[1].Income);
        Assert.Equal(new DateOnly(2026, 2, 1), points[2].Month);
        Assert.Equal(0m, points[2].Income);
        Assert.Equal(new DateOnly(2026, 3, 1), points[3].Month);
        Assert.Equal(1300m, points[3].Expense);
    }

    [Fact]
    public void CategoryBreakdown_groups_by_category_and_orders_by_amount()
    {
        var groceries = Category(1, "Groceries");
        var dining = Category(2, "Dining");
        var transactions = new[]
        {
            Entry(300, new DateOnly(2026, 1, 4), groceries),
            Entry(100, new DateOnly(2026, 1, 8), groceries),
            Entry(100, new DateOnly(2026, 1, 9), dining),
            Entry(900, new DateOnly(2025, 12, 9), dining)
        };

        var slices = FinancialAnalytics.CategoryBreakdown(transactions, January);

        Assert.Equal(2, slices.Count);
        Assert.Equal("Groceries", slices[0].Name);
        Assert.Equal(400m, slices[0].Amount);
        Assert.Equal(0.8, slices[0].Share, 3);
        Assert.Equal("Dining", slices[1].Name);
        Assert.Equal(0.2, slices[1].Share, 3);
    }

    [Fact]
    public void CategoryBreakdown_can_switch_to_income()
    {
        var salary = Category(2, "Salary", TransactionType.Income);
        var transactions = new[]
        {
            Entry(5000, new DateOnly(2026, 1, 3), salary),
            Entry(700, new DateOnly(2026, 1, 30), Category(1, "Rent"))
        };

        var slices = FinancialAnalytics.CategoryBreakdown(transactions, January, TransactionType.Income);

        var slice = Assert.Single(slices);
        Assert.Equal("Salary", slice.Name);
        Assert.Equal(1d, slice.Share, 3);
    }

    [Fact]
    public void BuildBudgetUsages_matches_spending_and_flags_over_budget()
    {
        var groceries = Category(1, "Groceries");
        var dining = Category(2, "Dining");
        var budgets = new[]
        {
            new Budget { Id = 10, CategoryId = 1, Category = groceries, Month = January, Limit = 500m },
            new Budget { Id = 11, CategoryId = 2, Category = dining, Month = January, Limit = 100m },
            new Budget { Id = 12, CategoryId = 1, Category = groceries, Month = February, Limit = 900m }
        };
        var transactions = new[]
        {
            Entry(300, new DateOnly(2026, 1, 4), groceries),
            Entry(250, new DateOnly(2026, 1, 15), groceries),
            Entry(50, new DateOnly(2026, 1, 18), dining),
            Entry(500, new DateOnly(2026, 2, 2), groceries)
        };

        var usages = FinancialAnalytics.BuildBudgetUsages(budgets, transactions, January);

        Assert.Equal(2, usages.Count);

        var groceriesUsage = Assert.Single(usages, u => u.CategoryId == 1);
        Assert.Equal(500m, groceriesUsage.Limit);
        Assert.Equal(550m, groceriesUsage.Spent);
        Assert.Equal(-50m, groceriesUsage.Remaining);
        Assert.True(groceriesUsage.IsOver);
        Assert.Equal(1.1, groceriesUsage.Ratio, 3);

        var diningUsage = Assert.Single(usages, u => u.CategoryId == 2);
        Assert.False(diningUsage.IsOver);
        Assert.Equal(50m, diningUsage.Spent);
    }

    [Fact]
    public void TotalBalance_combines_starting_balances_and_signed_transactions()
    {
        var accounts = new[]
        {
            new Account { Id = 1, StartingBalance = 1000m },
            new Account { Id = 2, StartingBalance = 500m }
        };
        var salary = Category(3, "Salary", TransactionType.Income);
        var rent = Category(4, "Rent");
        var transactions = new[]
        {
            Entry(300, new DateOnly(2026, 1, 5), salary),
            Entry(200, new DateOnly(2026, 1, 6), rent)
        };

        var balance = FinancialAnalytics.TotalBalance(accounts, transactions);

        Assert.Equal(1600m, balance);
    }

    [Fact]
    public void Forecast_uses_the_weighted_average_of_the_previous_months()
    {
        var rent = Category(1, "Rent");
        var transactions = new[]
        {
            Entry(2000, new DateOnly(2025, 11, 10), rent),
            Entry(1000, new DateOnly(2025, 12, 10), rent),
            Entry(500, new DateOnly(2026, 1, 10), rent)
        };

        var forecast = FinancialAnalytics.ForecastExpense(transactions, February);

        Assert.Equal(950m, forecast);
    }

    [Fact]
    public void Forecast_falls_back_to_the_current_month_without_history()
    {
        var rent = Category(1, "Rent");
        var transactions = new[]
        {
            Entry(700, new DateOnly(2026, 1, 10), rent)
        };

        var result = FinancialAnalytics.Forecast(transactions, Array.Empty<Account>(), January);

        Assert.Equal(700m, result.ExpectedExpense);
        Assert.Equal(0, result.MonthsUsed);
        Assert.Equal(ForecastConfidence.Low, result.Confidence);
        Assert.Contains("current month", result.Note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CalculateHealth_scores_a_strong_month_near_the_top_with_visible_components()
    {
        var rent = Category(1, "Rent");
        var salary = Category(2, "Salary", TransactionType.Income);
        var transactions = new[]
        {
            Entry(10000, new DateOnly(2026, 1, 3), salary),
            Entry(2000, new DateOnly(2026, 1, 10), rent)
        };
        var budgets = new[]
        {
            new Budget { CategoryId = 1, Category = rent, Month = January, Limit = 3000m }
        };
        var goals = new[]
        {
            new SavingsGoal { Name = "Trip", TargetAmount = 1000m, SavedAmount = 800m }
        };
        var accounts = new[] { new Account { StartingBalance = 0m } };

        var health = FinancialAnalytics.CalculateHealth(transactions, budgets, goals, accounts, January);

        Assert.Equal(30, health.Savings.Score);
        Assert.Equal(12, health.ExpenseControl.Score);
        Assert.Equal(20, health.Budgets.Score);
        Assert.Equal(5, health.Consistency.Score);
        Assert.Equal(8, health.Goals.Score);
        Assert.Equal(15, health.Buffer.Score);
        Assert.Equal(90, health.Score);
        Assert.Equal("Excellent", health.Label);
        Assert.Equal(6, health.Components.Count);
    }

    [Fact]
    public void CalculateHealth_returns_a_low_neutral_score_with_no_data()
    {
        var health = FinancialAnalytics.CalculateHealth(
            Array.Empty<Transaction>(),
            Array.Empty<Budget>(),
            Array.Empty<SavingsGoal>(),
            Array.Empty<Account>(),
            January);

        Assert.Equal(27, health.Score);
        Assert.Equal("At risk", health.Label);
        Assert.Equal(0, health.Savings.Score);
        Assert.Equal(10, health.Budgets.Score);
        Assert.Equal(7, health.Buffer.Score);
    }

    [Fact]
    public void BuildInsights_warns_when_a_budget_is_exceeded_and_always_explains_the_forecast()
    {
        var dining = Category(1, "Dining");
        var salary = Category(2, "Salary", TransactionType.Income);
        var transactions = new[]
        {
            Entry(5000, new DateOnly(2026, 1, 3), salary),
            Entry(900, new DateOnly(2026, 1, 10), dining)
        };
        var budgets = new[]
        {
            new Budget { CategoryId = 1, Category = dining, Month = January, Limit = 500m }
        };

        var insights = FinancialAnalytics.BuildInsights(
            transactions,
            budgets,
            Array.Empty<SavingsGoal>(),
            Array.Empty<Account>(),
            January);

        Assert.Contains(insights, i =>
            i.Kind == InsightKind.Warning &&
            i.Title.Contains("exceeded", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(insights, i => i.Title.Contains("forecast", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void BuildInsights_asks_for_income_when_the_month_is_empty()
    {
        var insights = FinancialAnalytics.BuildInsights(
            Array.Empty<Transaction>(),
            Array.Empty<Budget>(),
            Array.Empty<SavingsGoal>(),
            Array.Empty<Account>(),
            January);

        Assert.Contains(insights, i =>
            i.Kind == InsightKind.Info &&
            i.Title.Contains("income", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(insights, i => i.Title.Contains("Forecast", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void BuildInsights_celebrates_a_goal_that_is_almost_funded()
    {
        var salary = Category(1, "Salary", TransactionType.Income);
        var transactions = new[]
        {
            Entry(5000, new DateOnly(2026, 1, 3), salary)
        };
        var goals = new[]
        {
            new SavingsGoal { Name = "Laptop", TargetAmount = 1000m, SavedAmount = 900m }
        };

        var insights = FinancialAnalytics.BuildInsights(
            transactions,
            Array.Empty<Budget>(),
            goals,
            Array.Empty<Account>(),
            January);

        Assert.Contains(insights, i =>
            i.Kind == InsightKind.Positive &&
            i.Title.Contains("Goal", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void DetectAnomalies_requires_three_previous_months_before_reporting()
    {
        var groceries = Category(1, "Groceries");
        var tooLittleHistory = new[]
        {
            Entry(100, new DateOnly(2025, 12, 10), groceries),
            Entry(100, new DateOnly(2026, 1, 10), groceries),
            Entry(1000, new DateOnly(2026, 2, 10), groceries)
        };

        Assert.Empty(FinancialAnalytics.DetectAnomalies(tooLittleHistory, February));

        var withHistory = new[]
        {
            Entry(100, new DateOnly(2025, 11, 10), groceries),
            Entry(100, new DateOnly(2025, 12, 10), groceries),
            Entry(100, new DateOnly(2026, 1, 10), groceries),
            Entry(1000, new DateOnly(2026, 2, 10), groceries)
        };

        var anomalies = FinancialAnalytics.DetectAnomalies(withHistory, February);

        var anomaly = Assert.Single(anomalies);
        Assert.Equal(AnomalySeverity.Warning, anomaly.Severity);
        Assert.Contains("Groceries", anomaly.Title, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DetectRecurringObligations_finds_monthly_repeated_notes_and_the_next_due_date()
    {
        var rent = Category(1, "Rent");
        var transactions = new[]
        {
            Entry(4500, new DateOnly(2025, 11, 1), rent, note: "Rent"),
            Entry(4500, new DateOnly(2025, 12, 1), rent, note: "Rent"),
            Entry(4500, new DateOnly(2026, 1, 1), rent, note: "Rent")
        };

        var obligations = FinancialAnalytics.DetectRecurringObligations(transactions, new DateOnly(2026, 2, 15));

        var obligation = Assert.Single(obligations);
        Assert.Equal("Rent", obligation.Name);
        Assert.Equal(4500m, obligation.Amount);
        Assert.Equal(new DateOnly(2026, 3, 1), obligation.NextDue);
        Assert.Equal(3, obligation.Occurrences);
    }

    [Fact]
    public void Simulate_explains_the_effect_of_cutting_a_category_and_buying_something_once()
    {
        var rent = Category(1, "Rent");
        var salary = Category(2, "Salary", TransactionType.Income);
        var transactions = new[]
        {
            Entry(5000, new DateOnly(2025, 11, 1), salary),
            Entry(1000, new DateOnly(2025, 11, 3), rent),
            Entry(5000, new DateOnly(2025, 12, 1), salary),
            Entry(1000, new DateOnly(2025, 12, 3), rent),
            Entry(5000, new DateOnly(2026, 1, 1), salary),
            Entry(1000, new DateOnly(2026, 1, 3), rent)
        };
        var accounts = new[] { new Account { StartingBalance = 10000m } };

        var result = FinancialAnalytics.Simulate(
            accounts,
            transactions,
            Array.Empty<SavingsGoal>(),
            January,
            new SimulationInput(
                CategoryId: rent.Id,
                CategoryReductionPercent: 50m,
                AdditionalMonthlySavings: 100m,
                OneTimePurchase: 2000m,
                RecurringExpenseIncrease: 0m,
                HorizonMonths: 6));

        Assert.Equal(5000m, result.BaselineMonthlyIncome);
        Assert.Equal(1000m, result.BaselineMonthlyExpense);
        Assert.Equal(500m, result.ScenarioMonthlyExpense);
        Assert.Equal(4500m, result.ScenarioMonthlySavings);
        Assert.Equal(600m, result.AdditionalSavedOverHorizon);
        Assert.Equal(47000m, result.ProjectedCash);
        Assert.Equal(0m, result.PotentialShortfall);
        Assert.Equal(3, result.MonthsOfHistory);
    }

    [Fact]
    public void SavingsGoal_reports_completion_once_the_target_is_reached()
    {
        var goal = new SavingsGoal { TargetAmount = 1000m, SavedAmount = 1000m };

        Assert.True(goal.IsCompleted);
        Assert.Equal(1, goal.Progress);
        goal.SavedAmount = 999m;
        Assert.False(goal.IsCompleted);
    }
}
