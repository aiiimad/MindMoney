using Microsoft.EntityFrameworkCore;
using MindMoney.Core.Models;

namespace MindMoney.Infrastructure.Data;

/// <summary>
/// Creates the schema, seeds new users, claims pre-authentication data and resets only the
/// signed-in user's finance data. The account itself is never deleted by a reset.
/// </summary>
public static class DbInitializer
{
    private static readonly (string Name, TransactionType Type, string Icon, string Color)[] CategorySeeds =
    {
        ("Salary", TransactionType.Income, "💼", "#059669"),
        ("Freelance", TransactionType.Income, "💻", "#0EA5E9"),
        ("Rent", TransactionType.Expense, "🏠", "#8B5CF6"),
        ("Groceries", TransactionType.Expense, "🛒", "#10B981"),
        ("Dining", TransactionType.Expense, "🍽️", "#F59E0B"),
        ("Transport", TransactionType.Expense, "🚗", "#38BDF8"),
        ("Utilities", TransactionType.Expense, "💡", "#EAB308"),
        ("Shopping", TransactionType.Expense, "🛍️", "#EC4899"),
        ("Entertainment", TransactionType.Expense, "🎬", "#A855F7"),
        ("Health", TransactionType.Expense, "💊", "#F43F5E"),
        ("Education", TransactionType.Expense, "📚", "#3B82F6"),
        ("Other", TransactionType.Expense, "📦", "#94A3B8")
    };

    public static async Task InitializeAsync(
        FinanceDbContext db,
        string databasePath,
        CancellationToken ct = default)
    {
        await DatabaseMigrator.EnsureUpToDateAsync(db, databasePath, ct);
    }

    public static async Task<bool> AnyLegacyDataAsync(FinanceDbContext db, CancellationToken ct = default)
    {
        return await db.Accounts.AnyAsync(a => a.UserId == 0, ct)
               || await db.Categories.AnyAsync(c => c.UserId == 0, ct)
               || await db.Transactions.AnyAsync(t => t.UserId == 0, ct)
               || await db.Budgets.AnyAsync(b => b.UserId == 0, ct)
               || await db.Goals.AnyAsync(g => g.UserId == 0, ct)
               || await db.GoalContributions.AnyAsync(c => c.UserId == 0, ct);
    }

    public static async Task<bool> ClaimLegacyDataAsync(
        FinanceDbContext db,
        int userId,
        CancellationToken ct = default)
    {
        var hasLegacyData = await AnyLegacyDataAsync(db, ct);
        if (!hasLegacyData)
        {
            return false;
        }

        await db.Accounts.Where(x => x.UserId == 0)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UserId, userId), ct);
        await db.Categories.Where(x => x.UserId == 0)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UserId, userId), ct);
        await db.Transactions.Where(x => x.UserId == 0)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UserId, userId), ct);
        await db.Budgets.Where(x => x.UserId == 0)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UserId, userId), ct);
        await db.Goals.Where(x => x.UserId == 0)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UserId, userId), ct);
        await db.GoalContributions.Where(x => x.UserId == 0)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UserId, userId), ct);

        return true;
    }

    public static async Task SeedNewUserAsync(
        FinanceDbContext db,
        int userId,
        bool includeDemoData,
        CancellationToken ct = default)
    {
        var categories = CategorySeeds
            .Select(c => new Category
            {
                UserId = userId,
                Name = c.Name,
                Type = c.Type,
                Icon = c.Icon,
                Color = c.Color,
                IsSystem = true
            })
            .ToList();

        db.Categories.AddRange(categories);

        var accounts = includeDemoData
            ? new List<Account>
            {
                new() { UserId = userId, Name = "Main Bank", Type = AccountType.Bank, StartingBalance = 18000m, Color = "#059669" },
                new() { UserId = userId, Name = "Cash", Type = AccountType.Cash, StartingBalance = 1200m, Color = "#F59E0B" },
                new() { UserId = userId, Name = "Savings", Type = AccountType.Savings, StartingBalance = 30000m, Color = "#0EA5E9" }
            }
            : new List<Account>
            {
                new() { UserId = userId, Name = "Main Account", Type = AccountType.Bank, StartingBalance = 0m, Color = "#059669" }
            };

        db.Accounts.AddRange(accounts);
        await db.SaveChangesAsync(ct);

        if (!includeDemoData)
        {
            return;
        }

        var categoryIds = categories.ToDictionary(c => c.Name, c => c.Id);
        var accountIds = accounts.ToDictionary(a => a.Name, a => a.Id);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        var transactions = new List<Transaction>();

        void Add(DateOnly date, decimal amount, TransactionType type, string category, string account, string note)
        {
            if (date > today)
            {
                return;
            }

            transactions.Add(new Transaction
            {
                UserId = userId,
                Date = date,
                Amount = amount,
                Type = type,
                CategoryId = categoryIds[category],
                AccountId = accountIds[account],
                Note = note
            });
        }

        for (var offset = 5; offset >= 0; offset--)
        {
            var month = thisMonth.AddMonths(-offset);
            var random = new Random(2026 + offset + userId);
            var lastDay = DateTime.DaysInMonth(month.Year, month.Month);

            DateOnly Day(int day) => new(month.Year, month.Month, Math.Min(day, lastDay));
            int Amount(int min, int max) => random.Next(min, max + 1);

            Add(Day(1), 14000m, TransactionType.Income, "Salary", "Main Bank", "Monthly salary");

            if (offset is 2 or 4)
            {
                Add(Day(10), Amount(1800, 3200), TransactionType.Income, "Freelance", "Main Bank", "Freelance project");
            }

            Add(Day(3), 4500m, TransactionType.Expense, "Rent", "Main Bank", "Rent payment");
            Add(Day(5), Amount(420, 680), TransactionType.Expense, "Utilities", "Main Bank", "Electricity & internet");

            Add(Day(6), Amount(450, 750), TransactionType.Expense, "Groceries", "Main Bank", "Weekly groceries");
            Add(Day(13), Amount(400, 700), TransactionType.Expense, "Groceries", "Cash", "Weekly groceries");
            Add(Day(20), Amount(380, 650), TransactionType.Expense, "Groceries", "Cash", "Weekly groceries");
            Add(Day(27), Amount(420, 720), TransactionType.Expense, "Groceries", "Main Bank", "Weekly groceries");

            Add(Day(8), Amount(120, 380), TransactionType.Expense, "Dining", "Cash", "Dinner out");
            Add(Day(16), Amount(90, 260), TransactionType.Expense, "Dining", "Cash", "Coffee & lunch");
            Add(Day(24), Amount(150, 420), TransactionType.Expense, "Dining", "Cash", "Weekend treat");

            Add(Day(7), Amount(150, 320), TransactionType.Expense, "Transport", "Cash", "Fuel");
            Add(Day(18), Amount(120, 280), TransactionType.Expense, "Transport", "Cash", "Fuel & parking");

            if (offset % 2 == 0)
            {
                Add(Day(21), Amount(300, 850), TransactionType.Expense, "Shopping", "Main Bank", "Household shopping");
            }

            if (offset % 3 == 0)
            {
                Add(Day(11), Amount(250, 700), TransactionType.Expense, "Shopping", "Main Bank", "Clothing");
            }

            Add(Day(14), Amount(120, 360), TransactionType.Expense, "Entertainment", "Main Bank", "Cinema & streaming");

            if (offset == 2)
            {
                Add(Day(19), Amount(220, 480), TransactionType.Expense, "Health", "Cash", "Pharmacy");
            }

            if (offset == 4)
            {
                Add(Day(22), Amount(450, 900), TransactionType.Expense, "Education", "Main Bank", "Online course");
            }
        }

        if (today.Day >= 9)
        {
            Add(new DateOnly(today.Year, today.Month, 9), 4200m, TransactionType.Expense, "Shopping", "Main Bank", "New laptop");
        }

        db.Transactions.AddRange(transactions);

        var budgetSeeds = new (string Category, decimal Limit)[]
        {
            ("Rent", 4500m),
            ("Groceries", 2200m),
            ("Dining", 900m),
            ("Transport", 600m),
            ("Utilities", 700m),
            ("Shopping", 2000m),
            ("Entertainment", 500m),
            ("Health", 400m)
        };

        for (var offset = 0; offset < 6; offset++)
        {
            var month = thisMonth.AddMonths(-offset);
            foreach (var seed in budgetSeeds)
            {
                db.Budgets.Add(new Budget
                {
                    UserId = userId,
                    CategoryId = categoryIds[seed.Category],
                    Month = month,
                    Limit = seed.Limit
                });
            }
        }

        var goals = new List<SavingsGoal>
        {
            new()
            {
                UserId = userId,
                Name = "Emergency Fund",
                TargetAmount = 60000m,
                Deadline = today.AddMonths(8),
                Icon = "🛟",
                Color = "#059669"
            },
            new()
            {
                UserId = userId,
                Name = "Summer Trip",
                TargetAmount = 15000m,
                Deadline = today.AddMonths(5),
                Icon = "✈️",
                Color = "#0EA5E9"
            },
            new()
            {
                UserId = userId,
                Name = "Home Office",
                TargetAmount = 12000m,
                Deadline = today.AddMonths(10),
                Icon = "🖥️",
                Color = "#8B5CF6"
            }
        };

        db.Goals.AddRange(goals);
        await db.SaveChangesAsync(ct);

        var contributionPlan = new Dictionary<string, decimal[]>
        {
            ["Emergency Fund"] = new[] { 6000m, 5500m, 5500m, 5000m, 5500m, 5000m },
            ["Summer Trip"] = new[] { 1100m, 1000m, 1200m, 1000m, 1100m, 1100m },
            ["Home Office"] = new[] { 800m, 900m, 700m, 800m, 800m, 800m }
        };

        foreach (var goal in goals)
        {
            var amounts = contributionPlan[goal.Name];
            var contributions = new List<GoalContribution>();

            for (var offset = 5; offset >= 0; offset--)
            {
                var month = thisMonth.AddMonths(-offset);
                var date = new DateOnly(month.Year, month.Month, 2);
                if (date > today)
                {
                    continue;
                }

                contributions.Add(new GoalContribution
                {
                    UserId = userId,
                    GoalId = goal.Id,
                    Amount = amounts[5 - offset],
                    Date = date,
                    Note = "Monthly top-up"
                });
            }

            goal.Contributions.AddRange(contributions);
            goal.SavedAmount = contributions.Sum(c => c.Amount);
        }

        await db.SaveChangesAsync(ct);
    }

    public static async Task ResetUserDataAsync(
        FinanceDbContext db,
        int userId,
        bool includeDemoData,
        CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        await db.GoalContributions.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);
        await db.Goals.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);
        await db.Budgets.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);
        await db.Transactions.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);
        await db.Accounts.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);
        await db.Categories.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);

        await SeedNewUserAsync(db, userId, includeDemoData, ct);
        await transaction.CommitAsync(ct);
    }
}
