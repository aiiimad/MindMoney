using Microsoft.EntityFrameworkCore;
using MindMoney.Core.Contracts;
using MindMoney.Core.Models;
using MindMoney.Infrastructure.Data;

namespace MindMoney.Infrastructure.Repositories;

/// <summary>
/// User-scoped repository. Every query starts from the signed-in user's id, and every write
/// validates that referenced accounts/categories/goals belong to the same user.
/// </summary>
public sealed class FinanceRepository(
    IDbContextFactory<FinanceDbContext> contextFactory,
    IUserSession session) : IFinanceRepository
{
    private int UserId => session.RequireUserId();

    public async Task<IReadOnlyList<Account>> GetAccountsAsync(CancellationToken ct = default)
    {
        var userId = UserId;
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        return await db.Accounts
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.Id)
            .ToListAsync(ct);
    }

    public async Task<Account> SaveAccountAsync(Account account, CancellationToken ct = default)
    {
        var userId = UserId;
        var name = (account.Name ?? string.Empty).Trim();
        if (name.Length is < 1 or > 80)
        {
            throw new InvalidOperationException("Account name must be between 1 and 80 characters.");
        }

        if (account.StartingBalance < -1_000_000_000m || account.StartingBalance > 1_000_000_000m)
        {
            throw new InvalidOperationException("Enter a realistic starting balance.");
        }

        await using var db = await contextFactory.CreateDbContextAsync(ct);

        Account target;
        if (account.Id == 0)
        {
            target = new Account { UserId = userId };
            db.Accounts.Add(target);
        }
        else
        {
            target = await db.Accounts.FirstOrDefaultAsync(a => a.Id == account.Id && a.UserId == userId, ct)
                ?? throw new InvalidOperationException("The account no longer exists.");
        }

        target.Name = name;
        target.Type = account.Type;
        target.StartingBalance = Math.Round(account.StartingBalance, 2);
        target.Color = string.IsNullOrWhiteSpace(account.Color) ? "#059669" : account.Color;

        await db.SaveChangesAsync(ct);
        return target;
    }

    public async Task DeleteAccountAsync(int id, CancellationToken ct = default)
    {
        var userId = UserId;
        await using var db = await contextFactory.CreateDbContextAsync(ct);

        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, ct)
            ?? throw new InvalidOperationException("The account no longer exists.");

        var accountCount = await db.Accounts.CountAsync(a => a.UserId == userId, ct);
        if (accountCount <= 1)
        {
            throw new InvalidOperationException("You need at least one account. Create another account first.");
        }

        var hasTransactions = await db.Transactions.AnyAsync(t => t.UserId == userId && t.AccountId == id, ct);
        if (hasTransactions)
        {
            throw new InvalidOperationException(
                "This account has transactions. Move or delete them before deleting the account.");
        }

        db.Accounts.Remove(account);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken ct = default)
    {
        var userId = UserId;
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        return await db.Categories
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Type)
            .ThenBy(c => c.Name)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Transaction>> GetTransactionsAsync(CancellationToken ct = default)
    {
        var userId = UserId;
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        return await db.Transactions
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .Include(t => t.Category)
            .Include(t => t.Account)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync(ct);
    }

    public async Task SaveTransactionAsync(Transaction transaction, CancellationToken ct = default)
    {
        var userId = UserId;
        if (transaction.Amount <= 0)
        {
            throw new InvalidOperationException("Amount must be greater than zero.");
        }

        if (transaction.Date < new DateOnly(1900, 1, 1) || transaction.Date > new DateOnly(2200, 12, 31))
        {
            throw new InvalidOperationException("Choose a valid date.");
        }

        var note = (transaction.Note ?? string.Empty).Trim();
        if (note.Length > 200)
        {
            throw new InvalidOperationException("The note cannot exceed 200 characters.");
        }

        await using var db = await contextFactory.CreateDbContextAsync(ct);

        var category = await db.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == transaction.CategoryId && c.UserId == userId, ct)
            ?? throw new InvalidOperationException("Choose a valid category.");

        if (category.Type != transaction.Type)
        {
            throw new InvalidOperationException(
                $"The category \"{category.Name}\" is not available for this transaction type.");
        }

        var accountExists = await db.Accounts
            .AnyAsync(a => a.Id == transaction.AccountId && a.UserId == userId, ct);
        if (!accountExists)
        {
            throw new InvalidOperationException("Choose a valid account.");
        }

        Transaction target;
        if (transaction.Id == 0)
        {
            target = new Transaction { UserId = userId };
            db.Transactions.Add(target);
        }
        else
        {
            target = await db.Transactions
                         .FirstOrDefaultAsync(t => t.Id == transaction.Id && t.UserId == userId, ct)
                     ?? throw new InvalidOperationException("The transaction no longer exists.");
        }

        target.Date = transaction.Date;
        target.Amount = Math.Round(transaction.Amount, 2);
        target.Type = transaction.Type;
        target.Note = note;
        target.CategoryId = transaction.CategoryId;
        target.AccountId = transaction.AccountId;

        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteTransactionAsync(int id, CancellationToken ct = default)
    {
        var userId = UserId;
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var existing = await db.Transactions.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, ct);
        if (existing is null)
        {
            return;
        }

        db.Transactions.Remove(existing);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Budget>> GetBudgetsAsync(DateOnly month, CancellationToken ct = default)
    {
        var normalized = NormalizeMonth(month);
        var userId = UserId;
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        return await db.Budgets
            .AsNoTracking()
            .Include(b => b.Category)
            .Where(b => b.UserId == userId && b.Month == normalized)
            .OrderBy(b => b.Category!.Name)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Budget>> GetBudgetsAsync(
        DateOnly fromMonth,
        DateOnly toMonth,
        CancellationToken ct = default)
    {
        var from = NormalizeMonth(fromMonth);
        var to = NormalizeMonth(toMonth);
        if (to < from)
        {
            (from, to) = (to, from);
        }

        var userId = UserId;
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        return await db.Budgets
            .AsNoTracking()
            .Include(b => b.Category)
            .Where(b => b.UserId == userId && b.Month >= from && b.Month <= to)
            .OrderBy(b => b.Month)
            .ThenBy(b => b.Category!.Name)
            .ToListAsync(ct);
    }

    public async Task SaveBudgetAsync(Budget budget, CancellationToken ct = default)
    {
        var userId = UserId;
        var normalized = NormalizeMonth(budget.Month);

        if (budget.Limit <= 0)
        {
            throw new InvalidOperationException("Enter a monthly limit greater than zero.");
        }

        await using var db = await contextFactory.CreateDbContextAsync(ct);

        var categoryExists = await db.Categories
            .AnyAsync(c => c.Id == budget.CategoryId && c.UserId == userId && c.Type == TransactionType.Expense, ct);
        if (!categoryExists)
        {
            throw new InvalidOperationException("Choose a valid expense category.");
        }

        Budget? existing;
        if (budget.Id > 0)
        {
            existing = await db.Budgets.FirstOrDefaultAsync(b => b.Id == budget.Id && b.UserId == userId, ct)
                       ?? throw new InvalidOperationException("The budget no longer exists.");
        }
        else
        {
            existing = await db.Budgets.FirstOrDefaultAsync(
                b => b.UserId == userId && b.CategoryId == budget.CategoryId && b.Month == normalized,
                ct);
        }

        if (existing is null)
        {
            existing = new Budget
            {
                UserId = userId,
                CategoryId = budget.CategoryId,
                Month = normalized
            };
            db.Budgets.Add(existing);
        }
        else
        {
            existing.CategoryId = budget.CategoryId;
            existing.Month = normalized;
        }

        existing.Limit = Math.Round(budget.Limit, 2);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteBudgetAsync(int id, CancellationToken ct = default)
    {
        var userId = UserId;
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var existing = await db.Budgets.FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId, ct);
        if (existing is null)
        {
            return;
        }

        db.Budgets.Remove(existing);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<SavingsGoal>> GetGoalsAsync(CancellationToken ct = default)
    {
        var userId = UserId;
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var goals = await db.Goals
            .AsNoTracking()
            .Include(g => g.Contributions.OrderByDescending(c => c.Date).ThenByDescending(c => c.Id))
            .Where(g => g.UserId == userId)
            .OrderBy(g => g.Deadline ?? DateOnly.MaxValue)
            .ThenBy(g => g.Id)
            .ToListAsync(ct);

        return goals
            .OrderBy(g => g.IsCompleted)
            .ThenBy(g => g.Deadline ?? DateOnly.MaxValue)
            .ThenBy(g => g.Id)
            .ToList();
    }

    public async Task<SavingsGoal> SaveGoalAsync(SavingsGoal goal, CancellationToken ct = default)
    {
        var userId = UserId;
        var name = (goal.Name ?? string.Empty).Trim();
        if (name.Length is < 1 or > 80)
        {
            throw new InvalidOperationException("Goal name must be between 1 and 80 characters.");
        }

        if (goal.TargetAmount <= 0)
        {
            throw new InvalidOperationException("Enter a target amount greater than zero.");
        }

        await using var db = await contextFactory.CreateDbContextAsync(ct);

        SavingsGoal target;
        if (goal.Id == 0)
        {
            target = new SavingsGoal
            {
                UserId = userId,
                SavedAmount = 0
            };
            db.Goals.Add(target);
        }
        else
        {
            target = await db.Goals.FirstOrDefaultAsync(g => g.Id == goal.Id && g.UserId == userId, ct)
                     ?? throw new InvalidOperationException("The goal no longer exists.");
        }

        target.Name = name;
        target.TargetAmount = Math.Round(goal.TargetAmount, 2);
        target.Deadline = goal.Deadline;
        target.Icon = string.IsNullOrWhiteSpace(goal.Icon) ? "🎯" : goal.Icon;
        target.Color = string.IsNullOrWhiteSpace(goal.Color) ? "#059669" : goal.Color;

        await db.SaveChangesAsync(ct);
        return target;
    }

    public async Task DeleteGoalAsync(int id, CancellationToken ct = default)
    {
        var userId = UserId;
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var existing = await db.Goals
            .Include(g => g.Contributions)
            .FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId, ct);
        if (existing is null)
        {
            return;
        }

        db.Goals.Remove(existing);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<GoalContribution>> GetGoalContributionsAsync(
        int goalId,
        CancellationToken ct = default)
    {
        var userId = UserId;
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        return await db.GoalContributions
            .AsNoTracking()
            .Where(c => c.UserId == userId && c.GoalId == goalId)
            .OrderByDescending(c => c.Date)
            .ThenByDescending(c => c.Id)
            .ToListAsync(ct);
    }

    public async Task AddContributionAsync(GoalContribution contribution, CancellationToken ct = default)
    {
        var userId = UserId;
        if (contribution.Amount <= 0)
        {
            throw new InvalidOperationException("Enter a contribution greater than zero.");
        }

        if (contribution.Date < new DateOnly(1900, 1, 1) || contribution.Date > new DateOnly(2200, 12, 31))
        {
            throw new InvalidOperationException("Choose a valid contribution date.");
        }

        var note = (contribution.Note ?? string.Empty).Trim();
        if (note.Length > 200)
        {
            throw new InvalidOperationException("The note cannot exceed 200 characters.");
        }

        await using var db = await contextFactory.CreateDbContextAsync(ct);

        var goal = await db.Goals.FirstOrDefaultAsync(g => g.Id == contribution.GoalId && g.UserId == userId, ct)
                   ?? throw new InvalidOperationException("Choose a valid savings goal.");

        db.GoalContributions.Add(new GoalContribution
        {
            UserId = userId,
            GoalId = goal.Id,
            Amount = Math.Round(contribution.Amount, 2),
            Date = contribution.Date,
            Note = note
        });

        goal.SavedAmount += Math.Round(contribution.Amount, 2);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteContributionAsync(int id, CancellationToken ct = default)
    {
        var userId = UserId;
        await using var db = await contextFactory.CreateDbContextAsync(ct);

        var contribution = await db.GoalContributions
            .Include(c => c.Goal)
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, ct);
        if (contribution is null)
        {
            return;
        }

        if (contribution.Goal is not null)
        {
            contribution.Goal.SavedAmount = Math.Max(0, contribution.Goal.SavedAmount - contribution.Amount);
        }

        db.GoalContributions.Remove(contribution);
        await db.SaveChangesAsync(ct);
    }

    public async Task ResetDemoDataAsync(bool includeDemoData = true, CancellationToken ct = default)
    {
        var userId = UserId;
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        await DbInitializer.ResetUserDataAsync(db, userId, includeDemoData, ct);
    }

    private static DateOnly NormalizeMonth(DateOnly month)
        => new(month.Year, month.Month, 1);
}
