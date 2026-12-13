using MindMoney.Core.Analytics;
using MindMoney.Core.Models;

namespace MindMoney.Application.Reporting;

/// <summary>
/// Builds one consistent report model for monthly and annual periods. The view model, CSV
/// and HTML exports all use this same object, so the exported numbers always match the UI.
/// </summary>
public static class FinancialReportBuilder
{
    public static FinancialReport Build(
        ReportPeriod period,
        DateOnly anchor,
        IReadOnlyList<Account> accounts,
        IReadOnlyList<Transaction> transactions,
        IReadOnlyList<Budget> budgets,
        IReadOnlyList<SavingsGoal> goals,
        DateOnly today)
    {
        if (period == ReportPeriod.Monthly)
        {
            return BuildMonthly(anchor, accounts, transactions, budgets, goals, today);
        }

        return BuildAnnual(anchor, accounts, transactions, budgets, goals, today);
    }

    private static FinancialReport BuildMonthly(
        DateOnly anchor,
        IReadOnlyList<Account> accounts,
        IReadOnlyList<Transaction> transactions,
        IReadOnlyList<Budget> budgets,
        IReadOnlyList<SavingsGoal> goals,
        DateOnly today)
    {
        var from = new DateOnly(anchor.Year, anchor.Month, 1);
        var to = from.AddMonths(1);
        var previousFrom = from.AddMonths(-1);
        var current = FinancialAnalytics.SummarizeRange(transactions, from, to);
        var previous = FinancialAnalytics.SummarizeRange(transactions, previousFrom, from);
        var trend = FinancialAnalytics.MonthlyTrend(transactions, from, 6);
        var categories = BuildCategories(transactions, from, to, previousFrom, from);
        var health = FinancialAnalytics.CalculateHealth(transactions, budgets, goals, accounts, from);
        var contributions = GoalsInPeriod(goals, from, to);

        return new FinancialReport(
            ReportPeriod.Monthly,
            $"Monthly report · {from:MMMM yyyy}",
            from.ToString("MMMM yyyy"),
            $"vs {previousFrom:MMMM yyyy}",
            from,
            to,
            current.Income,
            current.Expense,
            current.Net,
            current.SavingsRate,
            previous.Income,
            previous.Expense,
            CountInRange(transactions, from, to),
            trend.Count(p => p.Income > 0 || p.Expense > 0),
            trend,
            categories,
            health,
            FinancialAnalytics.BuildInsights(transactions, budgets, goals, accounts, from),
            FinancialAnalytics.Forecast(transactions, accounts, from),
            goals,
            contributions);
    }

    private static FinancialReport BuildAnnual(
        DateOnly anchor,
        IReadOnlyList<Account> accounts,
        IReadOnlyList<Transaction> transactions,
        IReadOnlyList<Budget> budgets,
        IReadOnlyList<SavingsGoal> goals,
        DateOnly today)
    {
        var year = anchor.Year;
        var from = new DateOnly(year, 1, 1);
        var to = new DateOnly(year + 1, 1, 1);
        var previousFrom = new DateOnly(year - 1, 1, 1);
        var previousTo = from;
        var current = FinancialAnalytics.SummarizeRange(transactions, from, to);
        var previous = FinancialAnalytics.SummarizeRange(transactions, previousFrom, previousTo);
        var healthMonth = year == today.Year ? new DateOnly(today.Year, today.Month, 1) : new DateOnly(year, 12, 1);
        var trendEnd = year == today.Year ? healthMonth : new DateOnly(year, 12, 1);
        var trendCount = year == today.Year ? today.Month : 12;
        var trend = FinancialAnalytics.MonthlyTrend(transactions, trendEnd, trendCount);
        var categories = BuildCategories(transactions, from, to, previousFrom, previousTo);
        var health = FinancialAnalytics.CalculateHealth(transactions, budgets, goals, accounts, healthMonth);
        var contributions = GoalsInPeriod(goals, from, to);

        var rangeLabel = year == today.Year
            ? $"January – {today:MMMM yyyy}"
            : $"January – December {year}";

        return new FinancialReport(
            ReportPeriod.Annual,
            $"Annual report · {year}",
            rangeLabel,
            $"vs {year - 1}",
            from,
            to,
            current.Income,
            current.Expense,
            current.Net,
            current.SavingsRate,
            previous.Income,
            previous.Expense,
            CountInRange(transactions, from, to),
            trend.Count(p => p.Income > 0 || p.Expense > 0),
            trend,
            categories,
            health,
            FinancialAnalytics.BuildInsights(transactions, budgets, goals, accounts, healthMonth),
            FinancialAnalytics.Forecast(transactions, accounts, healthMonth),
            goals,
            contributions);
    }

    private static IReadOnlyList<ReportCategoryLine> BuildCategories(
        IReadOnlyList<Transaction> transactions,
        DateOnly from,
        DateOnly to,
        DateOnly previousFrom,
        DateOnly previousTo)
    {
        var current = FinancialAnalytics.CategoryBreakdownRange(transactions, from, to)
            .ToDictionary(slice => slice.CategoryId);
        var previous = FinancialAnalytics.CategoryBreakdownRange(transactions, previousFrom, previousTo)
            .ToDictionary(slice => slice.CategoryId);

        var ids = current.Keys.Union(previous.Keys).ToList();
        var result = new List<ReportCategoryLine>(ids.Count);

        foreach (var id in ids)
        {
            current.TryGetValue(id, out var now);
            previous.TryGetValue(id, out var before);
            var amount = now?.Amount ?? 0;
            var previousAmount = before?.Amount ?? 0;
            var isNew = previousAmount <= 0 && amount > 0;
            var isUp = amount > previousAmount;
            var changeText = previousAmount <= 0
                ? (amount > 0 ? "New" : "—")
                : $"{(isUp ? "+" : "−")}{MoneyFormat.Percent(Math.Abs((double)((amount - previousAmount) / previousAmount)))}";

            result.Add(new ReportCategoryLine(
                id,
                now?.Name ?? before?.Name ?? "Unknown",
                now?.Icon ?? before?.Icon ?? "•",
                now?.Color ?? before?.Color ?? "#94A3B8",
                amount,
                now?.Share ?? 0,
                previousAmount,
                MoneyFormat.Dh(amount, false),
                now is null ? "0%" : MoneyFormat.Percent(now.Share),
                changeText,
                isUp,
                isNew));
        }

        return result
            .Where(line => line.Amount > 0 || line.PreviousAmount > 0)
            .OrderByDescending(line => line.Amount)
            .ThenBy(line => line.Name)
            .ToList();
    }

    private static IReadOnlyList<GoalContribution> GoalsInPeriod(
        IReadOnlyList<SavingsGoal> goals,
        DateOnly from,
        DateOnly to)
        => goals
            .SelectMany(goal => goal.Contributions)
            .Where(contribution => contribution.Date >= from && contribution.Date < to)
            .OrderByDescending(contribution => contribution.Date)
            .ThenByDescending(contribution => contribution.Id)
            .ToList();

    private static int CountInRange(
        IReadOnlyList<Transaction> transactions,
        DateOnly from,
        DateOnly to)
        => transactions.Count(t => t.Date >= from && t.Date < to);
}
