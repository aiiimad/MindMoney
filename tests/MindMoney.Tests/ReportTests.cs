using MindMoney.Application.Reporting;
using MindMoney.Core.Models;

namespace MindMoney.Tests;

public class ReportTests
{
    private readonly Category _salary = new() { Id = 1, Name = "Salary", Type = TransactionType.Income, Icon = "💼", Color = "#059669" };
    private readonly Category _groceries = new() { Id = 2, Name = "Groceries", Type = TransactionType.Expense, Icon = "🛒", Color = "#10B981" };

    private List<Transaction> Transactions() => new()
    {
        new()
        {
            Id = 1,
            Date = new DateOnly(2025, 12, 5),
            Amount = 4000m,
            Type = TransactionType.Income,
            CategoryId = 1,
            Category = _salary,
            AccountId = 1
        },
        new()
        {
            Id = 2,
            Date = new DateOnly(2025, 12, 12),
            Amount = 500m,
            Type = TransactionType.Expense,
            CategoryId = 2,
            Category = _groceries,
            AccountId = 1
        },
        new()
        {
            Id = 3,
            Date = new DateOnly(2026, 1, 2),
            Amount = 5000m,
            Type = TransactionType.Income,
            CategoryId = 1,
            Category = _salary,
            AccountId = 1
        },
        new()
        {
            Id = 4,
            Date = new DateOnly(2026, 1, 10),
            Amount = 1000m,
            Type = TransactionType.Expense,
            CategoryId = 2,
            Category = _groceries,
            AccountId = 1
        }
    };

    private static List<SavingsGoal> Goals() => new()
    {
        new()
        {
            Id = 7,
            Name = "Trip",
            TargetAmount = 5000m,
            SavedAmount = 750m,
            Icon = "✈️",
            Color = "#0EA5E9",
            Contributions = new List<GoalContribution>
            {
                new() { Id = 1, GoalId = 7, Amount = 500m, Date = new DateOnly(2026, 1, 9), Note = "January" },
                new() { Id = 2, GoalId = 7, Amount = 250m, Date = new DateOnly(2025, 12, 9), Note = "December" }
            }
        }
    };

    private FinancialReport BuildMonthly()
        => FinancialReportBuilder.Build(
            ReportPeriod.Monthly,
            new DateOnly(2026, 1, 1),
            new List<Account> { new() { Id = 1, Name = "Bank", StartingBalance = 1000m } },
            Transactions(),
            new List<Budget>
            {
                new() { Id = 1, CategoryId = 2, Category = _groceries, Month = new DateOnly(2026, 1, 1), Limit = 1500m }
            },
            Goals(),
            new DateOnly(2026, 1, 15));

    [Fact]
    public void Monthly_report_aggregates_the_period_compares_with_the_previous_month_and_lists_contributions()
    {
        var report = BuildMonthly();

        Assert.Equal(ReportPeriod.Monthly, report.Period);
        Assert.Equal("Monthly report · January 2026", report.Title);
        Assert.Equal("January 2026", report.RangeLabel);
        Assert.Equal("vs December 2025", report.ComparisonLabel);
        Assert.Equal(5000m, report.Income);
        Assert.Equal(1000m, report.Expense);
        Assert.Equal(4000m, report.Net);
        Assert.Equal(4000m, report.PreviousIncome);
        Assert.Equal(500m, report.PreviousExpense);
        Assert.Equal(2, report.TransactionCount);
        Assert.NotNull(report.Health);
        Assert.NotEmpty(report.Insights);
        Assert.NotEmpty(report.Forecast.Note);

        var category = Assert.Single(report.Categories, c => c.CategoryId == 2);
        Assert.Equal(1000m, category.Amount);
        Assert.Equal(500m, category.PreviousAmount);
        Assert.True(category.IsUp);
        Assert.False(category.IsNew);

        var contribution = Assert.Single(report.Contributions);
        Assert.Equal(7, contribution.GoalId);
        Assert.Equal(500m, contribution.Amount);
    }

    [Fact]
    public void Annual_report_uses_the_whole_year_and_the_previous_year_for_comparison()
    {
        var report = FinancialReportBuilder.Build(
            ReportPeriod.Annual,
            new DateOnly(2026, 6, 1),
            new List<Account> { new() { Id = 1, Name = "Bank", StartingBalance = 1000m } },
            Transactions(),
            Array.Empty<Budget>(),
            Goals(),
            new DateOnly(2026, 6, 15));

        Assert.Equal(ReportPeriod.Annual, report.Period);
        Assert.Equal("Annual report · 2026", report.Title);
        Assert.Equal("January – June 2026", report.RangeLabel);
        Assert.Equal(5000m, report.Income);
        Assert.Equal(1000m, report.Expense);
        Assert.Equal(4000m, report.PreviousIncome);
        Assert.Equal(2, report.TransactionCount);
        Assert.Equal(1, report.MonthsWithData);
        Assert.Single(report.Contributions);
    }

    [Fact]
    public void Exports_use_the_same_numbers_and_are_self_contained()
    {
        var report = BuildMonthly();

        var csv = ReportExporter.ToCsv(report);
        Assert.Contains("MindMoney report", csv);
        Assert.Contains("Monthly report · January 2026", csv);
        Assert.Contains("Groceries", csv);
        Assert.Contains("5000.00", csv);

        var html = ReportExporter.ToHtml(report);
        Assert.Contains("<!DOCTYPE html>", html);
        Assert.Contains("Monthly report", html);
        Assert.Contains("January 2026", html);
        Assert.Contains("Groceries", html);
        Assert.Contains("Generated locally by MindMoney", html);
    }

    [Fact]
    public void Transactions_export_has_a_header_and_signed_amounts()
    {
        var csv = ReportExporter.TransactionsCsv(Transactions());

        Assert.Contains("\"Date\",\"Type\",\"Category\",\"Account\",\"Note\",\"Amount\",\"Signed amount\"", csv);
        Assert.Contains("Income", csv);
        Assert.Contains("Expense", csv);
        Assert.Contains("-1000.00", csv);
        Assert.Contains("5000.00", csv);
    }
}
