using MindMoney.Core.Analytics;
using MindMoney.Core.Models;

namespace MindMoney.Application;

public sealed record TransactionItem(
    int Id,
    int CategoryId,
    int AccountId,
    DateOnly Date,
    string DateText,
    string FullDateText,
    string CategoryName,
    string CategoryIcon,
    string CategoryColor,
    string AccountName,
    string Note,
    TransactionType Type,
    decimal Amount,
    decimal SignedAmount,
    string AmountText,
    string SignedAmountText,
    string TypeLabel)
{
    public bool HasNote => !string.IsNullOrWhiteSpace(Note);
}

public enum TransactionSort
{
    NewestFirst = 0,
    OldestFirst = 1,
    HighestAmount = 2,
    LowestAmount = 3,
    Category = 4
}

public sealed record SortOption(string Label, TransactionSort Sort);

public sealed record AccountItem(
    int Id,
    string Name,
    AccountType Type,
    string TypeLabel,
    string TypeIcon,
    string Color,
    decimal StartingBalance,
    decimal Balance,
    string BalanceText,
    string StartingText,
    int TransactionCount,
    bool CanDelete);

public sealed record AccountTypeOption(AccountType Type, string Label, string Icon);

public sealed record AccountFilterOption(string Label, int? AccountId);

public sealed record BudgetItem(
    int Id,
    int CategoryId,
    string CategoryName,
    string CategoryIcon,
    string CategoryColor,
    decimal Limit,
    decimal Spent,
    decimal PreviousSpent,
    string LimitText,
    string SpentText,
    string RemainingText,
    string PreviousText,
    string ChangeText,
    bool IsTrendingUp,
    double Percent,
    string PercentText,
    bool IsOver,
    bool IsNearLimit);

public sealed record BudgetHistoryItem(
    string MonthLabel,
    string LimitText,
    string SpentText,
    string PercentText,
    string StatusText,
    double Percent,
    bool IsOver);

public sealed record GoalItem(
    int Id,
    string Name,
    string Icon,
    string Color,
    decimal Target,
    decimal Saved,
    string SavedText,
    string TargetText,
    string RemainingText,
    double Percent,
    string PercentText,
    string DeadlineText,
    bool IsCompleted,
    int ContributionCount);

public sealed record ContributionItem(
    int Id,
    int GoalId,
    string DateText,
    string AmountText,
    string Note);

public sealed record CategoryBar(
    string Name,
    string Icon,
    string Color,
    decimal Amount,
    string AmountText,
    double Percent,
    string PercentText);

public sealed record MonthlyBar(
    string Label,
    string IncomeText,
    string ExpenseText,
    double IncomeHeight,
    double ExpenseHeight);

public sealed record InsightItem(
    string Title,
    string Message,
    InsightKind Kind,
    string Icon,
    string Accent);

public sealed record HealthComponentItem(
    string Label,
    string ScoreText,
    int Score,
    int Max,
    double Percent,
    string Explanation);

public sealed record TypeFilterOption(string Label, TransactionType? Type);

public sealed record GoalIconOption(string Icon);

public sealed record ChatMessage(string Text, bool IsUser, string TimeText);

public sealed record QuickPromptOption(string Text);

public sealed record SimulatorCategoryOption(string Label, int? CategoryId);

public sealed record HorizonOption(int Months, string Label);

public sealed record ObligationItem(
    string Name,
    string CategoryName,
    string Icon,
    string AmountText,
    string DueText,
    int Occurrences);

public sealed record ProjectionPoint(string Label, decimal Baseline, decimal Scenario);

public sealed record ReportContributionItem(
    string GoalName,
    string DateText,
    string AmountText,
    string Note);

public static class ItemFactory
{
    public static TransactionItem Transaction(Transaction transaction) => new(
        transaction.Id,
        transaction.CategoryId,
        transaction.AccountId,
        transaction.Date,
        MoneyFormat.DayMonth(transaction.Date),
        MoneyFormat.ShortDate(transaction.Date),
        transaction.Category?.Name ?? "Uncategorized",
        transaction.Category?.Icon ?? "•",
        transaction.Category?.Color ?? "#94A3B8",
        transaction.Account?.Name ?? "Account",
        transaction.Note,
        transaction.Type,
        transaction.Amount,
        transaction.SignedAmount,
        MoneyFormat.Dh(transaction.Amount),
        MoneyFormat.SignedDh(transaction.SignedAmount),
        transaction.Type == TransactionType.Income ? "Income" : "Expense");

    public static AccountItem Account(Account account, decimal balance, int transactionCount, int totalAccounts) => new(
        account.Id,
        account.Name,
        account.Type,
        account.Type switch
        {
            AccountType.Bank => "Bank account",
            AccountType.Savings => "Savings account",
            AccountType.CreditCard => "Credit card",
            _ => "Cash"
        },
        account.Type switch
        {
            AccountType.Bank => "🏦",
            AccountType.Savings => "🛟",
            AccountType.CreditCard => "💳",
            _ => "💵"
        },
        account.Color,
        account.StartingBalance,
        balance,
        MoneyFormat.Dh(balance),
        $"Starting {MoneyFormat.Dh(account.StartingBalance, false)}",
        transactionCount,
        totalAccounts > 1 && transactionCount == 0);

    public static BudgetItem Budget(BudgetUsage usage) => new(
        usage.BudgetId,
        usage.CategoryId,
        usage.CategoryName,
        usage.Icon,
        usage.Color,
        usage.Limit,
        usage.Spent,
        usage.PreviousSpent,
        MoneyFormat.Dh(usage.Limit, false),
        MoneyFormat.Dh(usage.Spent, false),
        usage.IsOver
            ? $"Over by {MoneyFormat.Dh(usage.Spent - usage.Limit, false)}"
            : $"{MoneyFormat.Dh(Math.Max(0, usage.Remaining), false)} left",
        usage.PreviousSpent <= 0 ? "No spend last month" : $"{MoneyFormat.Dh(usage.PreviousSpent, false)} last month",
        usage.PreviousSpent <= 0
            ? "New this month"
            : $"{(usage.Change >= 0 ? "↑" : "↓")} {MoneyFormat.Dh(Math.Abs(usage.Change), false)} vs last month",
        usage.IsTrendingUp,
        Math.Clamp(usage.Ratio * 100, 0, 100),
        MoneyFormat.Percent(usage.Ratio),
        usage.IsOver,
        !usage.IsOver && usage.Ratio >= 0.85);

    public static BudgetHistoryItem BudgetHistory(DateOnly month, decimal limit, decimal spent) 
    {
        var ratio = limit <= 0 ? 0 : (double)(spent / limit);
        return new BudgetHistoryItem(
            MoneyFormat.Month(month),
            MoneyFormat.Dh(limit, false),
            MoneyFormat.Dh(spent, false),
            MoneyFormat.Percent(ratio),
            spent > limit ? "Over budget" : "On track",
            Math.Clamp(ratio * 100, 0, 100),
            spent > limit);
    }

    public static GoalItem Goal(SavingsGoal goal)
    {
        var ratio = goal.TargetAmount <= 0 ? 0 : (double)(goal.SavedAmount / goal.TargetAmount);
        return new GoalItem(
            goal.Id,
            goal.Name,
            goal.Icon,
            goal.Color,
            goal.TargetAmount,
            goal.SavedAmount,
            MoneyFormat.Dh(goal.SavedAmount, false),
            MoneyFormat.Dh(goal.TargetAmount, false),
            goal.IsCompleted
                ? "Goal reached"
                : $"{MoneyFormat.Dh(Math.Max(0, goal.TargetAmount - goal.SavedAmount), false)} to go",
            Math.Clamp(ratio * 100, 0, 100),
            MoneyFormat.Percent(ratio),
            goal.Deadline is null ? "No deadline" : $"Due {MoneyFormat.ShortDate(goal.Deadline.Value)}",
            goal.IsCompleted,
            goal.Contributions.Count);
    }

    public static ContributionItem Contribution(GoalContribution contribution) => new(
        contribution.Id,
        contribution.GoalId,
        MoneyFormat.ShortDate(contribution.Date),
        MoneyFormat.Dh(contribution.Amount),
        contribution.Note);

    public static CategoryBar Category(CategorySlice slice) => new(
        slice.Name,
        slice.Icon,
        slice.Color,
        slice.Amount,
        MoneyFormat.Dh(slice.Amount, false),
        Math.Clamp(slice.Share * 100, 0, 100),
        MoneyFormat.Percent(slice.Share));

    public static InsightItem Insight(Insight insight) => new(
        insight.Title,
        insight.Message,
        insight.Kind,
        insight.Kind switch
        {
            InsightKind.Warning => "!",
            InsightKind.Positive => "✓",
            _ => "i"
        },
        insight.Kind switch
        {
            InsightKind.Warning => "#D97706",
            InsightKind.Positive => "#059669",
            _ => "#0EA5E9"
        });

    public static HealthComponentItem Health(HealthComponent component) => new(
        component.Label,
        $"{component.Score}/{component.Max}",
        component.Score,
        component.Max,
        component.Percent,
        component.Explanation);

    public static ReportContributionItem ReportContribution(
        GoalContribution contribution,
        IReadOnlyDictionary<int, string> goalNames) => new(
        goalNames.GetValueOrDefault(contribution.GoalId, "Goal"),
        MoneyFormat.ShortDate(contribution.Date),
        MoneyFormat.Dh(contribution.Amount),
        contribution.Note);
}
