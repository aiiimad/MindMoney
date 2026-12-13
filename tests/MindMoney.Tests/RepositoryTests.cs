using Microsoft.EntityFrameworkCore;
using MindMoney.Core.Models;
using MindMoney.Infrastructure.Data;
using MindMoney.Infrastructure.Repositories;
using MindMoney.Infrastructure.Security;

namespace MindMoney.Tests;

public class RepositoryTests
{
    private static async Task<(TestDatabase Database, UserSession Session, FinanceRepository Repository, User User)>
        CreateAsync(bool includeDemoData = false)
    {
        var database = new TestDatabase();
        await database.InitializeAsync();
        var user = await database.CreateUserAsync();

        await using (var db = database.CreateContext())
        {
            await DbInitializer.SeedNewUserAsync(db, user.Id, includeDemoData);
        }

        var session = new UserSession();
        session.SignIn(user);
        return (database, session, new FinanceRepository(database.Factory, session), user);
    }

    [Fact]
    public async Task Every_query_requires_a_signed_in_user()
    {
        await using var database = new TestDatabase();
        await database.InitializeAsync();
        var repository = new FinanceRepository(database.Factory, new UserSession());

        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.GetAccountsAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.GetTransactionsAsync());
    }

    [Fact]
    public async Task Accounts_with_transactions_or_the_last_account_cannot_be_deleted()
    {
        var (database, _, repository, _) = await CreateAsync();
        await using var scope = database;

        var first = (await repository.GetAccountsAsync()).Single();
        var second = await repository.SaveAccountAsync(new Account
        {
            Name = "Second",
            Type = AccountType.Savings,
            StartingBalance = 50m
        });

        var expense = (await repository.GetCategoriesAsync()).First(c => c.Type == TransactionType.Expense);
        await repository.SaveTransactionAsync(new Transaction
        {
            Date = DateOnly.FromDateTime(DateTime.Today),
            Amount = 20m,
            Type = TransactionType.Expense,
            CategoryId = expense.Id,
            AccountId = second.Id
        });

        var blocked = await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.DeleteAccountAsync(second.Id));
        Assert.Contains("transactions", blocked.Message, StringComparison.OrdinalIgnoreCase);

        await repository.DeleteAccountAsync(first.Id);
        var last = await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.DeleteAccountAsync(second.Id));
        Assert.Contains("at least one", last.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Transactions_validate_amount_type_category_and_account()
    {
        var (database, _, repository, _) = await CreateAsync();
        await using var scope = database;

        var account = (await repository.GetAccountsAsync()).Single();
        var categories = await repository.GetCategoriesAsync();
        var income = categories.First(c => c.Type == TransactionType.Income);
        var expense = categories.First(c => c.Type == TransactionType.Expense);

        var wrongType = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repository.SaveTransactionAsync(new Transaction
            {
                Date = DateOnly.FromDateTime(DateTime.Today),
                Amount = 10m,
                Type = TransactionType.Expense,
                CategoryId = income.Id,
                AccountId = account.Id
            }));
        Assert.Contains("not available", wrongType.Message);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repository.SaveTransactionAsync(new Transaction
            {
                Date = DateOnly.FromDateTime(DateTime.Today),
                Amount = 0m,
                Type = TransactionType.Expense,
                CategoryId = expense.Id,
                AccountId = account.Id
            }));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repository.SaveTransactionAsync(new Transaction
            {
                Date = DateOnly.FromDateTime(DateTime.Today),
                Amount = 10m,
                Type = TransactionType.Expense,
                CategoryId = expense.Id,
                AccountId = 9999
            }));

        await repository.SaveTransactionAsync(new Transaction
        {
            Date = new DateOnly(2026, 1, 15),
            Amount = 42.5m,
            Type = TransactionType.Expense,
            CategoryId = expense.Id,
            AccountId = account.Id,
            Note = "  valid note  "
        });

        var saved = Assert.Single(await repository.GetTransactionsAsync());
        Assert.Equal("valid note", saved.Note);
        Assert.NotNull(saved.Category);
        Assert.NotNull(saved.Account);
    }

    [Fact]
    public async Task Budgets_upsert_by_category_and_month_and_query_by_range()
    {
        var (database, _, repository, _) = await CreateAsync();
        await using var scope = database;

        var categories = await repository.GetCategoriesAsync();
        var groceries = categories.First(c => c.Name == "Groceries" && c.Type == TransactionType.Expense);
        var dining = categories.First(c => c.Name == "Dining" && c.Type == TransactionType.Expense);
        var january = new DateOnly(2026, 1, 1);
        var february = new DateOnly(2026, 2, 1);

        await repository.SaveBudgetAsync(new Budget { CategoryId = groceries.Id, Month = january, Limit = 500m });
        await repository.SaveBudgetAsync(new Budget { CategoryId = groceries.Id, Month = january, Limit = 650m });
        await repository.SaveBudgetAsync(new Budget { CategoryId = dining.Id, Month = february, Limit = 300m });

        var januaryBudgets = await repository.GetBudgetsAsync(january);
        var budget = Assert.Single(januaryBudgets);
        Assert.Equal(650m, budget.Limit);
        Assert.Equal(2, (await repository.GetBudgetsAsync(january, february)).Count);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repository.SaveBudgetAsync(new Budget { CategoryId = groceries.Id, Month = january, Limit = 0m }));
    }

    [Fact]
    public async Task Goal_contributions_are_the_ledger_and_keep_the_cached_total_in_sync()
    {
        var (database, _, repository, _) = await CreateAsync();
        await using var scope = database;

        var goal = await repository.SaveGoalAsync(new SavingsGoal
        {
            Name = "Laptop",
            TargetAmount = 1000m,
            Deadline = new DateOnly(2026, 12, 31),
            Icon = "💻"
        });

        await repository.AddContributionAsync(new GoalContribution
        {
            GoalId = goal.Id,
            Amount = 100m,
            Date = new DateOnly(2026, 1, 5),
            Note = "January"
        });
        await repository.AddContributionAsync(new GoalContribution
        {
            GoalId = goal.Id,
            Amount = 50.25m,
            Date = new DateOnly(2026, 2, 5),
            Note = "February"
        });

        var savedGoal = Assert.Single(await repository.GetGoalsAsync());
        Assert.Equal(150.25m, savedGoal.SavedAmount);
        Assert.Equal(2, (await repository.GetGoalContributionsAsync(goal.Id)).Count);

        var ledger = await repository.GetGoalContributionsAsync(goal.Id);
        await repository.DeleteContributionAsync(ledger[0].Id);

        var afterDelete = Assert.Single(await repository.GetGoalsAsync());
        Assert.Equal(100m, afterDelete.SavedAmount);
        Assert.Single(await repository.GetGoalContributionsAsync(goal.Id));

        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.AddContributionAsync(new GoalContribution
        {
            GoalId = goal.Id,
            Amount = 0m,
            Date = new DateOnly(2026, 3, 1)
        }));
    }

    [Fact]
    public async Task Resetting_demo_data_rebuilds_the_profile_without_deleting_the_user()
    {
        var (database, _, repository, user) = await CreateAsync();
        await using var scope = database;

        await repository.ResetDemoDataAsync(includeDemoData: true);

        Assert.Equal(3, (await repository.GetAccountsAsync()).Count);
        Assert.Equal(12, (await repository.GetCategoriesAsync()).Count);
        Assert.True((await repository.GetTransactionsAsync()).Count > 30);
        Assert.Equal(3, (await repository.GetGoalsAsync()).Count);
        Assert.True((await repository.GetBudgetsAsync(new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1))).Count > 0);

        await using var db = database.CreateContext();
        Assert.True(await db.Users.AnyAsync(u => u.Id == user.Id));
    }
}
