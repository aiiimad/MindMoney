using System.Globalization;
using System.Text;
using MindMoney.Core.Models;

namespace MindMoney.Core.Analytics;

public sealed record FinancialSnapshot(
    IReadOnlyList<Account> Accounts,
    IReadOnlyList<Transaction> Transactions,
    IReadOnlyList<Budget> Budgets,
    IReadOnlyList<SavingsGoal> Goals,
    DateOnly Today);

public sealed record AssistantAnswer(string Message, IReadOnlyList<string> FollowUps);

/// <summary>
/// A fully local, deterministic financial assistant. Questions are matched against a small
/// set of intents and answered from the user's real data with the shared analytics pipeline.
/// Every answer states its assumptions when the data is insufficient.
/// </summary>
public static class FinancialAssistant
{
    private static readonly string[] DefaultFollowUps =
    {
        "How is my health score?",
        "What is my forecast?",
        "Where did I spend the most?",
        "How can I save more?"
    };

    public static AssistantAnswer Answer(string? question, FinancialSnapshot snapshot)
    {
        var text = Normalize(question);
        var month = new DateOnly(snapshot.Today.Year, snapshot.Today.Month, 1);
        var summary = FinancialAnalytics.Summarize(snapshot.Transactions, month);
        var previous = FinancialAnalytics.Summarize(snapshot.Transactions, month.AddMonths(-1));
        var balance = FinancialAnalytics.TotalBalance(snapshot.Accounts, snapshot.Transactions);
        var categories = FinancialAnalytics.CategoryBreakdown(snapshot.Transactions, month);
        var budgets = FinancialAnalytics.BuildBudgetUsages(snapshot.Budgets, snapshot.Transactions, month);

        if (text.Length == 0)
        {
            return new AssistantAnswer(
                "Ask me anything about your money. I answer from your local transactions, budgets and goals.",
                DefaultFollowUps);
        }

        if (HasAny(text, "help", "aide", "what can you", "que peux", "commands"))
        {
            return new AssistantAnswer(
                "I can explain your balance, monthly spending and income, budget status, savings goals, " +
                "financial health score, upcoming recurring bills, next-month forecast, and give you " +
                "deterministic saving ideas. Everything is calculated locally from your own data.",
                DefaultFollowUps);
        }

        if (HasAny(text, "hello", "hi ", "hey", "bonjour", "salut") && text.Length <= 30)
        {
            return new AssistantAnswer(
                $"Hello. In {Month(month)} you have {Money(summary.Income)} of income, " +
                $"{Money(summary.Expense)} of expenses and a net of {Money(summary.Net)}. " +
                $"Your total balance across {snapshot.Accounts.Count} account(s) is {Money(balance)}.",
                DefaultFollowUps);
        }

        if (HasAny(text, "balance", "solde", "how much do i have", "net worth", "account"))
        {
            return AnswerBalance(snapshot, balance, summary, month);
        }

        if (HasAny(text, "spend", "spent", "expense", "depense", "dépense", "where did", "category", "categorie", "catégorie"))
        {
            return AnswerSpending(snapshot, summary, previous, categories, month);
        }

        if (HasAny(text, "income", "revenu", "salary", "salaire", "earn", "gagne"))
        {
            return new AssistantAnswer(
                $"In {Month(month)} you recorded {Money(summary.Income)} of income. " +
                $"Expenses are {Money(summary.Expense)}, leaving a net of {Money(summary.Net)} " +
                $"and a savings rate of {Percent(summary.SavingsRate)}. " +
                (summary.Income <= 0
                    ? "Add your income transactions to make this analysis complete."
                    : previous.Income > 0
                        ? $"Income is {Percent((double)((summary.Income - previous.Income) / previous.Income), true)} compared with last month."
                        : "There is no previous month income to compare against."),
                new[] { "How can I save more?", "What is my forecast?", "How is my health score?" });
        }

        if (HasAny(text, "budget"))
        {
            return AnswerBudgets(budgets, month);
        }

        if (HasAny(text, "goal", "objectif", "saving", "épargne", "epargne", "target"))
        {
            return AnswerGoals(snapshot.Goals);
        }

        if (HasAny(text, "forecast", "prevision", "prévision", "next month", "mois prochain", "predict"))
        {
            var forecast = FinancialAnalytics.Forecast(snapshot.Transactions, snapshot.Accounts, month);
            return new AssistantAnswer(
                $"{forecast.Note} Expected income is {Money(forecast.ExpectedIncome)}, expected expenses " +
                $"are {Money(forecast.ExpectedExpense)}, so the projected net is {Money(forecast.ExpectedNet)}. " +
                $"Projected balance after next month: {Money(forecast.ProjectedBalance)}. " +
                (forecast.PotentialShortfall > 0
                    ? $"This implies a potential shortfall of {Money(forecast.PotentialShortfall)}."
                    : "No shortfall is projected from this estimate."),
                new[] { "How is my health score?", "How can I save more?", "Show my budgets" });
        }

        if (HasAny(text, "health", "score", "sante", "santé", "wellbeing", "strong"))
        {
            var health = FinancialAnalytics.CalculateHealth(
                snapshot.Transactions,
                snapshot.Budgets,
                snapshot.Goals,
                snapshot.Accounts,
                month);
            var weakest = health.Components.OrderBy(c => c.Percent).FirstOrDefault();
            var strongest = health.Components.OrderByDescending(c => c.Percent).FirstOrDefault();
            return new AssistantAnswer(
                $"Your financial health score is {health.Score}/100 ({health.Label}). {health.Summary} " +
                (strongest is null ? string.Empty : $"Strongest component: {strongest.Label} ({strongest.Score}/{strongest.Max}). ") +
                (weakest is null ? string.Empty : $"Largest opportunity: {weakest.Label} ({weakest.Score}/{weakest.Max}). {weakest.Explanation}"),
                new[] { "How can I save more?", "Show my budgets", "What is my forecast?" });
        }

        if (HasAny(text, "upcoming", "bill", "facture", "recurring", "abonnement", "due", "obligation"))
        {
            var upcoming = FinancialAnalytics.DetectRecurringObligations(snapshot.Transactions, snapshot.Today);
            if (upcoming.Count == 0)
            {
                return new AssistantAnswer(
                    "I could not detect a recurring monthly bill yet. I need at least three transactions with the " +
                    "same note in at least three different months, with similar amounts and intervals. " +
                    "Use consistent notes such as \"Rent\" or \"Internet\" for recurring payments.",
                    DefaultFollowUps);
            }

            var builder = new StringBuilder("Based on repeated notes and similar amounts, these look recurring:\n");
            foreach (var item in upcoming)
            {
                builder.AppendLine($"• {item.Name} · about {Money(item.Amount)} · expected {item.NextDue:dd MMM yyyy}");
            }

            return new AssistantAnswer(
                builder.ToString().TrimEnd(),
                new[] { "What is my forecast?", "Show my budgets", "How is my health score?" });
        }

        if (HasAny(text, "save", "saving", "économiser", "economiser", "reduce", "cut", "improve"))
        {
            return AnswerSavingIdeas(snapshot, summary, categories, budgets, month);
        }

        if (HasAny(text, "anomal", "unusual", "weird", "odd", "strange"))
        {
            var anomalies = FinancialAnalytics.DetectAnomalies(snapshot.Transactions, month);
            if (anomalies.Count == 0)
            {
                return new AssistantAnswer(
                    "No statistically unusual spending was detected this month. Anomalies require at least three " +
                    "previous months for a category or eight previous transactions for a single large expense.",
                    DefaultFollowUps);
            }

            var builder = new StringBuilder();
            foreach (var anomaly in anomalies)
            {
                builder.AppendLine($"• {anomaly.Title}: {anomaly.Message}");
            }

            return new AssistantAnswer(builder.ToString().TrimEnd(), DefaultFollowUps);
        }

        return new AssistantAnswer(
            $"I don't have a specific answer for that yet. Here is your current snapshot: balance {Money(balance)}, " +
            $"{Month(month)} income {Money(summary.Income)}, expenses {Money(summary.Expense)}, savings rate " +
            $"{Percent(summary.SavingsRate)}. Try asking about budgets, goals, forecasts, health or ways to save.",
            DefaultFollowUps);
    }

    private static AssistantAnswer AnswerBalance(
        FinancialSnapshot snapshot,
        decimal balance,
        MonthSummary summary,
        DateOnly month)
    {
        if (snapshot.Accounts.Count == 0)
        {
            return new AssistantAnswer(
                "You don't have any accounts yet. Create one in Accounts, then add transactions.",
                new[] { "How can I save more?", "Show my budgets" });
        }

        var balances = FinancialAnalytics.AccountBalances(snapshot.Accounts, snapshot.Transactions);
        var builder = new StringBuilder();
        builder.AppendLine($"Your total balance is {Money(balance)} across {snapshot.Accounts.Count} account(s):");
        foreach (var account in snapshot.Accounts.OrderByDescending(a => balances.GetValueOrDefault(a.Id)))
        {
            builder.AppendLine($"• {account.Name}: {Money(balances.GetValueOrDefault(account.Id))}");
        }

        builder.Append($"{Month(month)} net movement: {Money(summary.Net)}.");
        return new AssistantAnswer(
            builder.ToString(),
            new[] { "Where did I spend the most?", "Show my budgets", "What is my forecast?" });
    }

    private static AssistantAnswer AnswerSpending(
        FinancialSnapshot snapshot,
        MonthSummary summary,
        MonthSummary previous,
        IReadOnlyList<CategorySlice> categories,
        DateOnly month)
    {
        if (categories.Count == 0)
        {
            return new AssistantAnswer(
                $"You have not recorded expenses in {Month(month)} yet. Add a transaction and I will break it down by category.",
                DefaultFollowUps);
        }

        var top = categories.Take(3).ToList();
        var builder = new StringBuilder(
            $"You spent {Money(summary.Expense)} in {Month(month)} across {categories.Count} categories. " +
            "The largest categories are:\n");
        foreach (var category in top)
        {
            builder.AppendLine($"• {category.Name}: {Money(category.Amount)} ({Percent(category.Share)})");
        }

        if (previous.Expense > 0)
        {
            var change = (summary.Expense - previous.Expense) / previous.Expense;
            builder.Append($"Total spending is {Percent((double)Math.Abs(change), true)} {(change >= 0 ? "higher" : "lower")} than last month.");
        }
        else
        {
            builder.Append("There is no previous month expense data to compare.");
        }

        return new AssistantAnswer(
            builder.ToString(),
            new[] { "How can I save more?", "Show my budgets", "Any unusual expenses?" });
    }

    private static AssistantAnswer AnswerBudgets(IReadOnlyList<BudgetUsage> budgets, DateOnly month)
    {
        if (budgets.Count == 0)
        {
            return new AssistantAnswer(
                $"You have no budgets for {Month(month)}. Open Budgets to set monthly limits by category; " +
                "I can then tell you what is on track and what is over.",
                new[] { "How can I save more?", "Where did I spend the most?" });
        }

        var over = budgets.Where(b => b.IsOver).ToList();
        var builder = new StringBuilder($"You have {budgets.Count} budget(s) in {Month(month)}. ");
        if (over.Count == 0)
        {
            builder.Append("Every budget is on track. ");
            var tightest = budgets.OrderByDescending(b => b.Ratio).First();
            builder.Append($"{tightest.CategoryName} is closest to its limit at {Percent(tightest.Ratio)} " +
                           $"({Money(tightest.Spent)} of {Money(tightest.Limit)}).");
        }
        else
        {
            builder.Append($"{over.Count} budget(s) exceeded:\n");
            foreach (var item in over)
            {
                builder.AppendLine($"• {item.CategoryName}: {Money(item.Spent)} spent vs {Money(item.Limit)} (over by {Money(item.Spent - item.Limit)})");
            }
        }

        return new AssistantAnswer(
            builder.ToString().TrimEnd(),
            new[] { "How can I save more?", "What is my forecast?", "How is my health score?" });
    }

    private static AssistantAnswer AnswerGoals(IReadOnlyList<SavingsGoal> goals)
    {
        if (goals.Count == 0)
        {
            return new AssistantAnswer(
                "You have no savings goals yet. Create one in Goals, then record contributions with dates; " +
                "progress is always calculated from the contribution ledger.",
                new[] { "How can I save more?", "How is my health score?" });
        }

        var totalSaved = goals.Sum(g => g.SavedAmount);
        var totalTarget = goals.Sum(g => g.TargetAmount);
        var nearest = goals
            .Where(g => !g.IsCompleted)
            .OrderByDescending(g => g.TargetAmount <= 0 ? 0 : g.SavedAmount / g.TargetAmount)
            .FirstOrDefault();

        return new AssistantAnswer(
            $"You have {goals.Count} goal(s): {goals.Count(g => g.IsCompleted)} completed. " +
            $"Total saved {Money(totalSaved)} of {Money(totalTarget)}. " +
            (nearest is null
                ? "All goals are funded."
                : $"Closest active goal: {nearest.Name} at {Percent((double)(nearest.SavedAmount / nearest.TargetAmount))}, " +
                  $"with {Money(Math.Max(0, nearest.TargetAmount - nearest.SavedAmount))} remaining" +
                  (nearest.Deadline is null ? "." : $" before {nearest.Deadline:dd MMM yyyy}.")),
            new[] { "How can I save more?", "Show my budgets", "What is my forecast?" });
    }

    private static AssistantAnswer AnswerSavingIdeas(
        FinancialSnapshot snapshot,
        MonthSummary summary,
        IReadOnlyList<CategorySlice> categories,
        IReadOnlyList<BudgetUsage> budgets,
        DateOnly month)
    {
        var ideas = new List<string>();
        if (categories.Count > 0)
        {
            var top = categories[0];
            var tenPercent = Math.Round(top.Amount * 0.10m, 2);
            ideas.Add($"Trim {top.Name} by 10%: about {Money(tenPercent)} saved this month. " +
                      $"{top.Name} is {Percent(top.Share)} of your spending.");
        }

        var over = budgets.Where(b => b.IsOver).ToList();
        if (over.Count > 0)
        {
            var totalOver = over.Sum(b => b.Spent - b.Limit);
            ideas.Add($"Bring the {over.Count} over-budget categories back to their limits: {Money(totalOver)} saved.");
        }

        if (summary.Income > 0 && summary.SavingsRate < 0.10)
        {
            var target = Math.Round(summary.Income * 0.10m, 2);
            ideas.Add($"Aim for a 10% savings rate: set aside {Money(target)} from this month's income.");
        }
        else if (summary.Income > 0)
        {
            ideas.Add($"You are saving {Percent(summary.SavingsRate)} of income. Automating a transfer at the start " +
                      "of the month protects the saving before discretionary spending.");
        }

        if (snapshot.Goals.Count == 0)
        {
            ideas.Add("Create one savings goal with a deadline. A concrete target makes monthly contributions easier to keep.");
        }
        else
        {
            var active = snapshot.Goals.FirstOrDefault(g => !g.IsCompleted);
            if (active is not null)
            {
                ideas.Add($"Contribute to {active.Name} early in the month instead of at the end.");
            }
        }

        if (ideas.Count == 0)
        {
            ideas.Add("Add income and expense transactions so I can calculate specific, data-based savings ideas.");
        }

        var builder = new StringBuilder($"Here are deterministic ideas based on {Month(month)} data:\n");
        for (var i = 0; i < ideas.Count; i++)
        {
            builder.AppendLine($"{i + 1}. {ideas[i]}");
        }

        builder.Append("These are budgeting heuristics, not regulated financial advice.");
        return new AssistantAnswer(
            builder.ToString(),
            new[] { "Show my budgets", "What is my forecast?", "How is my health score?" });
    }

    private static bool HasAny(string text, params string[] keywords)
        => keywords.Any(keyword => text.Contains(Normalize(keyword), StringComparison.Ordinal));

    private static string Normalize(string? value)
    {
        var lowered = (value ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(lowered.Length);
        foreach (var character in lowered)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    private static string Month(DateOnly month)
        => month.ToString("MMMM yyyy", CultureInfo.GetCultureInfo("en-US"));

    private static string Money(decimal value)
        => value.ToString("N0", CultureInfo.GetCultureInfo("fr-MA")) + " DH";

    private static string Percent(double ratio, bool absoluteChange = false)
    {
        var value = absoluteChange ? Math.Abs(ratio) : ratio;
        return value.ToString("P0", CultureInfo.GetCultureInfo("en-US"));
    }
}
