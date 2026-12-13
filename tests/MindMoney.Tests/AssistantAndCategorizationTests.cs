using MindMoney.Core.Analytics;
using MindMoney.Core.Models;

namespace MindMoney.Tests;

public class CategorySuggestionTests
{
    private static IReadOnlyList<Category> Categories() => new List<Category>
    {
        new() { Id = 1, Name = "Salary", Type = TransactionType.Income },
        new() { Id = 2, Name = "Groceries", Type = TransactionType.Expense },
        new() { Id = 3, Name = "Dining", Type = TransactionType.Expense },
        new() { Id = 4, Name = "Utilities", Type = TransactionType.Expense },
        new() { Id = 5, Name = "Transport", Type = TransactionType.Expense }
    };

    [Theory]
    [InlineData("Weekly groceries at Marjane", TransactionType.Expense, "Groceries")]
    [InlineData("Dinner at a restaurant", TransactionType.Expense, "Dining")]
    [InlineData("Paiement électricité", TransactionType.Expense, "Utilities")]
    [InlineData("Fuel and parking", TransactionType.Expense, "Transport")]
    [InlineData("Monthly salary", TransactionType.Income, "Salary")]
    public void Suggest_matches_transparent_keyword_rules_and_reports_the_reason(
        string note,
        TransactionType type,
        string expectedCategory)
    {
        var suggestion = CategorySuggestionEngine.Suggest(note, type, Categories());

        Assert.NotNull(suggestion);
        Assert.Equal(expectedCategory, suggestion.CategoryName);
        Assert.Contains("Matched the keyword", suggestion.Reason);
        Assert.InRange(suggestion.Confidence, 0.5, 1.0);
    }

    [Fact]
    public void Suggest_returns_null_without_a_rule_or_matching_category()
    {
        Assert.Null(CategorySuggestionEngine.Suggest("unclassified mystery", TransactionType.Expense, Categories()));
        Assert.Null(CategorySuggestionEngine.Suggest("", TransactionType.Expense, Categories()));
        Assert.Null(CategorySuggestionEngine.Suggest(
            "Dinner",
            TransactionType.Expense,
            new List<Category> { new() { Id = 9, Name = "Travel", Type = TransactionType.Expense } }));
    }
}

public class FinancialAssistantTests
{
    private static FinancialSnapshot Snapshot()
    {
        var salary = new Category { Id = 1, Name = "Salary", Type = TransactionType.Income, Icon = "💼" };
        var groceries = new Category { Id = 2, Name = "Groceries", Type = TransactionType.Expense, Icon = "🛒" };
        var today = new DateOnly(2026, 1, 15);
        var month = new DateOnly(2026, 1, 1);

        var transactions = new List<Transaction>
        {
            new() { Date = new DateOnly(2026, 1, 2), Amount = 5000m, Type = TransactionType.Income, CategoryId = 1, Category = salary, AccountId = 1 },
            new() { Date = new DateOnly(2026, 1, 5), Amount = 1200m, Type = TransactionType.Expense, CategoryId = 2, Category = groceries, AccountId = 1 }
        };

        return new FinancialSnapshot(
            new List<Account> { new() { Id = 1, Name = "Main Bank", StartingBalance = 1000m } },
            transactions,
            new List<Budget> { new() { Id = 1, CategoryId = 2, Category = groceries, Month = month, Limit = 1000m } },
            new List<SavingsGoal>(),
            today);
    }

    [Fact]
    public void Answer_balance_lists_each_account_and_totals()
    {
        var answer = FinancialAssistant.Answer("What is my balance?", Snapshot());

        Assert.Contains("total balance", answer.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Main Bank", answer.Message);
        Assert.NotEmpty(answer.FollowUps);
    }

    [Fact]
    public void Answer_budgets_reports_the_exceeded_budget()
    {
        var answer = FinancialAssistant.Answer("Show my budgets", Snapshot());

        Assert.Contains("budget", answer.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Groceries", answer.Message);
        Assert.Contains("exceeded", answer.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Answer_spending_uses_the_largest_categories()
    {
        var answer = FinancialAssistant.Answer("Where did I spend the most?", Snapshot());

        Assert.Contains("Groceries", answer.Message);
        Assert.Contains("1.200", answer.Message);
    }

    [Fact]
    public void Answer_health_reports_the_documented_score_and_components()
    {
        var answer = FinancialAssistant.Answer("How is my health score?", Snapshot());

        Assert.Contains("health score", answer.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/100", answer.Message);
        Assert.Contains("Strongest component", answer.Message);
    }

    [Fact]
    public void Empty_or_unknown_questions_stay_helpful_and_local()
    {
        var empty = FinancialAssistant.Answer("", Snapshot());
        Assert.Contains("Ask me anything", empty.Message);
        Assert.NotEmpty(empty.FollowUps);

        var unknown = FinancialAssistant.Answer("Tell me a joke", Snapshot());
        Assert.Contains("current snapshot", unknown.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Help_lists_the_intents_without_claiming_external_access()
    {
        var answer = FinancialAssistant.Answer("What can you do?", Snapshot());

        Assert.Contains("balance", answer.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("budget", answer.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("locally", answer.Message, StringComparison.OrdinalIgnoreCase);
    }
}
