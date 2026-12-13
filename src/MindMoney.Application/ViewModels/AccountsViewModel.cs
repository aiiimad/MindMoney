using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindMoney.Application.Common;
using MindMoney.Application.Services;
using MindMoney.Core.Analytics;
using MindMoney.Core.Contracts;
using MindMoney.Core.Models;

namespace MindMoney.Application.ViewModels;

public sealed partial class AccountsViewModel : PageViewModel
{
    private readonly IFinanceRepository _repository;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly List<Account> _accounts = new();
    private int _editingId;

    public AccountsViewModel(IFinanceRepository repository, IDialogService dialogs, IToastService toast)
    {
        _repository = repository;
        _dialogs = dialogs;
        _toast = toast;

        TypeOptions = new ObservableCollection<AccountTypeOption>
        {
            new(AccountType.Bank, "Bank account", "🏦"),
            new(AccountType.Cash, "Cash", "💵"),
            new(AccountType.Savings, "Savings", "🛟"),
            new(AccountType.CreditCard, "Credit card", "💳")
        };

        ColorOptions = new ObservableCollection<string>
        {
            "#059669", "#0EA5E9", "#8B5CF6", "#F59E0B", "#EC4899", "#64748B"
        };

        SelectedType = TypeOptions[0];
        SelectedColor = ColorOptions[0];
    }

    public ObservableCollection<AccountItem> Accounts { get; } = new();
    public ObservableCollection<AccountTypeOption> TypeOptions { get; }
    public ObservableCollection<string> ColorOptions { get; }

    [ObservableProperty]
    private string _totalBalanceText = "—";

    [ObservableProperty]
    private string _summaryText = string.Empty;

    [ObservableProperty]
    private string _accountCountText = string.Empty;

    [ObservableProperty]
    private bool _hasAccounts;

    [ObservableProperty]
    private bool _isEditorOpen;

    [ObservableProperty]
    private string _editorTitle = "New account";

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private AccountTypeOption? _selectedType;

    [ObservableProperty]
    private string _startingBalanceText = "0";

    [ObservableProperty]
    private string _selectedColor = "#059669";

    [ObservableProperty]
    private string _editorError = string.Empty;

    public override async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var accounts = await _repository.GetAccountsAsync();
            var transactions = await _repository.GetTransactionsAsync();

            _accounts.Clear();
            _accounts.AddRange(accounts);

            var balances = FinancialAnalytics.AccountBalances(_accounts, transactions);
            Accounts.Clear();
            foreach (var account in _accounts)
            {
                var count = transactions.Count(t => t.AccountId == account.Id);
                Accounts.Add(ItemFactory.Account(account, balances.GetValueOrDefault(account.Id), count, _accounts.Count));
            }

            var total = FinancialAnalytics.TotalBalance(_accounts, transactions);
            TotalBalanceText = MoneyFormat.Dh(total);
            AccountCountText = _accounts.Count == 1 ? "1 account" : $"{_accounts.Count} accounts";
            SummaryText = _accounts.Count == 0
                ? "Create your first account to start tracking money."
                : $"{_accounts.Count} account{(_accounts.Count == 1 ? string.Empty : "s")} · balances include every recorded transaction";
            HasAccounts = Accounts.Count > 0;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void OpenNewEditor()
    {
        _editingId = 0;
        EditorTitle = "New account";
        EditorError = string.Empty;
        Name = string.Empty;
        StartingBalanceText = "0";
        SelectedType = TypeOptions[0];
        SelectedColor = ColorOptions[_accounts.Count % ColorOptions.Count];
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void Edit(AccountItem? item)
    {
        if (item is null)
        {
            return;
        }

        var account = _accounts.FirstOrDefault(a => a.Id == item.Id);
        if (account is null)
        {
            return;
        }

        _editingId = account.Id;
        EditorTitle = "Edit account";
        EditorError = string.Empty;
        Name = account.Name;
        StartingBalanceText = account.StartingBalance.ToString("0.##");
        SelectedType = TypeOptions.FirstOrDefault(t => t.Type == account.Type) ?? TypeOptions[0];
        SelectedColor = account.Color;
        IsEditorOpen = true;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        EditorError = string.Empty;

        if (string.IsNullOrWhiteSpace(Name))
        {
            EditorError = "Give the account a name.";
            return;
        }

        if (!InputParsing.TryAmount(StartingBalanceText, out var starting, allowZero: true))
        {
            EditorError = "Enter a starting balance of zero or more.";
            return;
        }

        if (SelectedType is null)
        {
            EditorError = "Choose an account type.";
            return;
        }

        try
        {
            await _repository.SaveAccountAsync(new Account
            {
                Id = _editingId,
                Name = Name.Trim(),
                Type = SelectedType.Type,
                StartingBalance = starting,
                Color = SelectedColor
            });

            IsEditorOpen = false;
            _toast.Show("Account saved", $"{Name.Trim()} is ready.");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            EditorError = ex.Message;
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(AccountItem? item)
    {
        if (item is null)
        {
            return;
        }

        if (_accounts.Count <= 1)
        {
            ErrorMessage = "You need at least one account.";
            return;
        }

        if (!item.CanDelete)
        {
            ErrorMessage = "This account has transactions. Move or delete them before deleting the account.";
            return;
        }

        if (!_dialogs.Confirm(
                "Delete account",
                $"Delete \"{item.Name}\"?\n\nOnly accounts with no transactions can be deleted. This cannot be undone."))
        {
            return;
        }

        try
        {
            await _repository.DeleteAccountAsync(item.Id);
            _toast.Show("Account deleted", $"{item.Name} was removed.");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            _dialogs.ShowError("Account not deleted", ex.Message);
        }
    }

    [RelayCommand]
    private void SelectColor(string? color)
    {
        if (!string.IsNullOrWhiteSpace(color))
        {
            SelectedColor = color;
        }
    }

    [RelayCommand]
    private void CancelEditor()
    {
        IsEditorOpen = false;
        EditorError = string.Empty;
    }
}
