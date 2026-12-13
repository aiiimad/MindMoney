using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindMoney.Application.Common;
using MindMoney.Core.Analytics;
using MindMoney.Core.Contracts;

namespace MindMoney.Application.ViewModels;

public sealed partial class AssistantViewModel(
    IFinanceRepository repository,
    IUserSession session) : PageViewModel
{
    private bool _welcomed;

    public ObservableCollection<ChatMessage> Messages { get; } = new();
    public ObservableCollection<QuickPromptOption> QuickPrompts { get; } = new()
    {
        new("What is my balance?"),
        new("Where did I spend the most?"),
        new("How is my health score?"),
        new("What is my forecast?"),
        new("How can I save more?"),
        new("Show my budgets")
    };

    [ObservableProperty]
    private string _question = string.Empty;

    [ObservableProperty]
    private bool _hasConversation;

    public override async Task LoadAsync()
    {
        ErrorMessage = string.Empty;
        IsBusy = false;

        if (!_welcomed)
        {
            _welcomed = true;
            var name = session.CurrentUser?.DisplayName ?? "there";
            Messages.Add(new ChatMessage(
                $"Hi {name}. I'm your local financial assistant. I can explain your balance, spending, budgets, " +
                "goals, health score, recurring bills or next-month forecast — using only data stored on this computer.",
                false,
                DateTime.Now.ToString("HH:mm")));
            HasConversation = true;
        }
    }

    [RelayCommand]
    private async Task AskAsync()
    {
        var text = Question.Trim();
        if (text.Length == 0 || IsBusy)
        {
            return;
        }

        await AskInternalAsync(text);
    }

    [RelayCommand]
    private async Task UsePromptAsync(QuickPromptOption? prompt)
    {
        if (prompt is null || IsBusy)
        {
            return;
        }

        await AskInternalAsync(prompt.Text);
    }

    private async Task AskInternalAsync(string text)
    {
        IsBusy = true;
        ErrorMessage = string.Empty;
        Question = string.Empty;
        Messages.Add(new ChatMessage(text, true, DateTime.Now.ToString("HH:mm")));
        HasConversation = true;

        try
        {
            var accounts = await repository.GetAccountsAsync();
            var transactions = await repository.GetTransactionsAsync();
            var budgets = await repository.GetBudgetsAsync(new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1));
            var goals = await repository.GetGoalsAsync();

            var snapshot = new FinancialSnapshot(
                accounts,
                transactions,
                budgets,
                goals,
                DateOnly.FromDateTime(DateTime.Today));

            var answer = FinancialAssistant.Answer(text, snapshot);
            Messages.Add(new ChatMessage(answer.Message, false, DateTime.Now.ToString("HH:mm")));
        }
        catch (Exception ex)
        {
            Messages.Add(new ChatMessage(
                "I couldn't read your data just now. " + ex.Message,
                false,
                DateTime.Now.ToString("HH:mm")));
        }
        finally
        {
            IsBusy = false;
        }
    }
}
