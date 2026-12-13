using MindMoney.Core.Models;

namespace MindMoney.Core.Contracts;

/// <summary>
/// Single entry point for all local finance data. Implemented by the infrastructure layer on
/// top of EF Core + SQLite. Every read and write is automatically scoped to the signed-in
/// user by the implementation.
/// </summary>
public interface IFinanceRepository
{
    Task<IReadOnlyList<Account>> GetAccountsAsync(CancellationToken ct = default);
    Task<Account> SaveAccountAsync(Account account, CancellationToken ct = default);
    Task DeleteAccountAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Transaction>> GetTransactionsAsync(CancellationToken ct = default);

    Task SaveTransactionAsync(Transaction transaction, CancellationToken ct = default);
    Task DeleteTransactionAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<Budget>> GetBudgetsAsync(DateOnly month, CancellationToken ct = default);
    Task<IReadOnlyList<Budget>> GetBudgetsAsync(DateOnly fromMonth, DateOnly toMonth, CancellationToken ct = default);
    Task SaveBudgetAsync(Budget budget, CancellationToken ct = default);
    Task DeleteBudgetAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<SavingsGoal>> GetGoalsAsync(CancellationToken ct = default);
    Task<SavingsGoal> SaveGoalAsync(SavingsGoal goal, CancellationToken ct = default);
    Task DeleteGoalAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<GoalContribution>> GetGoalContributionsAsync(int goalId, CancellationToken ct = default);
    Task AddContributionAsync(GoalContribution contribution, CancellationToken ct = default);
    Task DeleteContributionAsync(int id, CancellationToken ct = default);

    Task ResetDemoDataAsync(bool includeDemoData = true, CancellationToken ct = default);
}
