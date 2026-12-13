using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindMoney.Application.Common;
using MindMoney.Application.Services;
using MindMoney.Core.Analytics;
using MindMoney.Core.Contracts;
using MindMoney.Core.Models;

namespace MindMoney.Application.ViewModels;

public sealed partial class TransactionsViewModel : PageViewModel
{
    private readonly IFinanceRepository _repository;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly List<Transaction> _allTransactions = new();
    private DateOnly _filterMonth;
    private int _editingId;
    private bool _loadedOnce;
    private bool _suppressFilterUpdates;
    private int? _suggestedCategoryId;

    public TransactionsViewModel(IFinanceRepository repository, IDialogService dialogs, IToastService toast)
    {
        _repository = repository;
        _dialogs = dialogs;
        _toast = toast;

        TypeFilters = new ObservableCollection<TypeFilterOption>
        {
            new("All types", null),
            new("Expenses", TransactionType.Expense),
            new("Income", TransactionType.Income)
        };

        SortOptions = new ObservableCollection<SortOption>
        {
            new("Newest first", TransactionSort.NewestFirst),
            new("Oldest first", TransactionSort.OldestFirst),
            new("Highest amount", TransactionSort.HighestAmount),
            new("Lowest amount", TransactionSort.LowestAmount),
            new("Category A–Z", TransactionSort.Category)
        };

        AccountFilters = new ObservableCollection<AccountFilterOption>
        {
            new("All accounts", null)
        };

        SelectedTypeFilter = TypeFilters[0];
        SelectedSortOption = SortOptions[0];
        SelectedAccountFilter = AccountFilters[0];
    }

    public ObservableCollection<TransactionItem> Transactions { get; } = new();
    public ObservableCollection<Category> Categories { get; } = new();
    public ObservableCollection<Category> EditorCategories { get; } = new();
    public ObservableCollection<Account> Accounts { get; } = new();
    public ObservableCollection<TypeFilterOption> TypeFilters { get; }
    public ObservableCollection<SortOption> SortOptions { get; }
    public ObservableCollection<AccountFilterOption> AccountFilters { get; }

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private TypeFilterOption? _selectedTypeFilter;

    [ObservableProperty]
    private SortOption? _selectedSortOption;

    [ObservableProperty]
    private AccountFilterOption? _selectedAccountFilter;

    [ObservableProperty]
    private string _monthLabel = string.Empty;

    [ObservableProperty]
    private bool _isAllTime;

    [ObservableProperty]
    private bool _hasTransactions;

    [ObservableProperty]
    private string _resultSummary = string.Empty;

    [ObservableProperty]
    private bool _isEditorOpen;

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    private string _editorTitle = "New transaction";

    [ObservableProperty]
    private string _amountText = string.Empty;

    [ObservableProperty]
    private string _dateText = string.Empty;

    [ObservableProperty]
    private string _note = string.Empty;

    [ObservableProperty]
    private Category? _selectedCategory;

    [ObservableProperty]
    private Account? _selectedAccount;

    [ObservableProperty]
    private TransactionType _editorType = TransactionType.Expense;

    [ObservableProperty]
    private string _editorError = string.Empty;

    [ObservableProperty]
    private string _suggestionText = string.Empty;

    [ObservableProperty]
    private bool _hasSuggestion;

    [ObservableProperty]
    private bool _isDetailsOpen;

    [ObservableProperty]
    private TransactionItem? _selectedTransaction;

    public bool IsExpenseType => EditorType == TransactionType.Expense;
    public bool IsIncomeType => EditorType == TransactionType.Income;
    public bool CanNavigateMonths => !IsAllTime;
    public string AllTimeLabel => IsAllTime ? "Current month" : "All months";
    public string EditorTypeLabel => IsExpenseType ? "Expense" : "Income";
    public bool HasAccounts => Accounts.Count > 0;
    public bool HasNoAccounts => Accounts.Count == 0;

    public override async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var categories = await _repository.GetCategoriesAsync();
            var accounts = await _repository.GetAccountsAsync();
            var transactions = await _repository.GetTransactionsAsync();

            Categories.Clear();
            foreach (var category in categories)
            {
                Categories.Add(category);
            }

            Accounts.Clear();
            foreach (var account in accounts)
            {
                Accounts.Add(account);
            }

            RefreshAccountFilters();

            _allTransactions.Clear();
            _allTransactions.AddRange(transactions);

            if (!_loadedOnce)
            {
                _filterMonth = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
                _loadedOnce = true;
            }

            UpdateMonthLabel();
            RefreshEditorCategories();
            ApplyFilters();

            if (IsEditorOpen && _editingId > 0)
            {
                var stillExists = _allTransactions.Any(t => t.Id == _editingId);
                if (!stillExists)
                {
                    IsEditorOpen = false;
                }
            }

            OnPropertyChanged(nameof(HasAccounts));
            OnPropertyChanged(nameof(HasNoAccounts));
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
    private void PreviousMonth() => ChangeMonth(-1);

    [RelayCommand]
    private void NextMonth() => ChangeMonth(1);

    [RelayCommand]
    private void ShowAllMonths()
    {
        if (IsAllTime)
        {
            ShowCurrentMonth();
            return;
        }

        IsAllTime = true;
        UpdateMonthLabel();
        ApplyFilters();
    }

    [RelayCommand]
    private void ShowCurrentMonth()
    {
        IsAllTime = false;
        _filterMonth = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
        UpdateMonthLabel();
        ApplyFilters();
    }

    [RelayCommand]
    private void OpenNewEditor() => BeginNew();

    [RelayCommand]
    private void Edit(TransactionItem? item)
    {
        if (item is null)
        {
            return;
        }

        var transaction = _allTransactions.FirstOrDefault(t => t.Id == item.Id);
        if (transaction is null)
        {
            return;
        }

        _editingId = transaction.Id;
        IsEditing = true;
        IsDetailsOpen = false;
        EditorTitle = "Edit transaction";
        EditorError = string.Empty;
        HasSuggestion = false;
        EditorType = transaction.Type;

        AmountText = transaction.Amount.ToString("0.##");
        DateText = transaction.Date.ToString("yyyy-MM-dd");
        Note = transaction.Note;
        SelectedCategory = EditorCategories.FirstOrDefault(c => c.Id == transaction.CategoryId)
            ?? EditorCategories.FirstOrDefault();
        SelectedAccount = Accounts.FirstOrDefault(a => a.Id == transaction.AccountId)
            ?? Accounts.FirstOrDefault();

        IsEditorOpen = true;
    }

    [RelayCommand]
    private void ShowDetails(TransactionItem? item)
    {
        if (item is null)
        {
            return;
        }

        SelectedTransaction = item;
        IsDetailsOpen = true;
        IsEditorOpen = false;
    }

    [RelayCommand]
    private void CloseDetails()
    {
        IsDetailsOpen = false;
        SelectedTransaction = null;
    }

    [RelayCommand]
    private async Task DeleteAsync(TransactionItem? item)
    {
        if (item is null)
        {
            return;
        }

        if (!_dialogs.Confirm(
                "Delete transaction",
                $"Delete \"{item.CategoryName}\" ({item.AmountText}) from {item.FullDateText}?\nThis cannot be undone."))
        {
            return;
        }

        try
        {
            await _repository.DeleteTransactionAsync(item.Id);
            _toast.Show("Transaction deleted", $"{item.CategoryName} was removed.");
            IsDetailsOpen = false;
            SelectedTransaction = null;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            _dialogs.ShowError("Transaction not deleted", ex.Message);
        }
    }

    [RelayCommand]
    private void CancelEditor()
    {
        IsEditorOpen = false;
        EditorError = string.Empty;
        HasSuggestion = false;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        EditorError = string.Empty;

        if (Accounts.Count == 0)
        {
            EditorError = "Create an account before adding transactions.";
            return;
        }

        if (!InputParsing.TryAmount(AmountText, out var amount))
        {
            EditorError = "Enter a valid amount greater than zero.";
            return;
        }

        if (!InputParsing.TryDate(DateText, out var date))
        {
            EditorError = "Enter a date such as 2026-12-12 or 12/12/2026.";
            return;
        }

        if (SelectedCategory is null)
        {
            EditorError = "Choose a category.";
            return;
        }

        if (SelectedAccount is null)
        {
            EditorError = "Choose an account.";
            return;
        }

        if (SelectedCategory.Type != EditorType)
        {
            EditorError = "Choose a category that matches the transaction type.";
            return;
        }

        try
        {
            await _repository.SaveTransactionAsync(new Transaction
            {
                Id = _editingId,
                Amount = amount,
                Date = date,
                Type = EditorType,
                Note = Note.Trim(),
                CategoryId = SelectedCategory.Id,
                AccountId = SelectedAccount.Id
            });

            IsEditorOpen = false;
            HasSuggestion = false;
            _toast.Show(IsEditing ? "Transaction updated" : "Transaction added",
                $"{SelectedCategory.Name} · {MoneyFormat.Dh(amount)}");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            EditorError = ex.Message;
        }
    }

    [RelayCommand]
    private void SetExpenseType() => EditorType = TransactionType.Expense;

    [RelayCommand]
    private void SetIncomeType() => EditorType = TransactionType.Income;

    [RelayCommand]
    private void ApplySuggestion()
    {
        if (_suggestedCategoryId is not { } id)
        {
            return;
        }

        var category = EditorCategories.FirstOrDefault(c => c.Id == id);
        if (category is not null)
        {
            SelectedCategory = category;
            SuggestionText = $"Applied {category.Name}. {SuggestionText}";
        }
    }

    public void BeginNew()
    {
        _editingId = 0;
        IsEditing = false;
        IsDetailsOpen = false;
        EditorTitle = "New transaction";
        EditorType = TransactionType.Expense;
        RefreshEditorCategories();
        SelectedCategory = EditorCategories.FirstOrDefault();
        SelectedAccount = Accounts.FirstOrDefault();
        AmountText = string.Empty;
        DateText = DateTime.Today.ToString("yyyy-MM-dd");
        Note = string.Empty;
        EditorError = string.Empty;
        HasSuggestion = false;
        IsEditorOpen = true;
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();

    partial void OnSelectedTypeFilterChanged(TypeFilterOption? value) => ApplyFilters();

    partial void OnSelectedSortOptionChanged(SortOption? value) => ApplyFilters();

    partial void OnSelectedAccountFilterChanged(AccountFilterOption? value) => ApplyFilters();

    partial void OnIsAllTimeChanged(bool value)
    {
        OnPropertyChanged(nameof(CanNavigateMonths));
        OnPropertyChanged(nameof(AllTimeLabel));
    }

    partial void OnEditorTypeChanged(TransactionType value)
    {
        OnPropertyChanged(nameof(IsExpenseType));
        OnPropertyChanged(nameof(IsIncomeType));
        OnPropertyChanged(nameof(EditorTypeLabel));
        RefreshEditorCategories();
        UpdateSuggestion();
    }

    partial void OnNoteChanged(string value) => UpdateSuggestion();

    private void ChangeMonth(int delta)
    {
        if (IsAllTime)
        {
            IsAllTime = false;
            _filterMonth = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
        }

        var next = _filterMonth.AddMonths(delta);
        var current = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
        _filterMonth = next > current ? current : next;
        UpdateMonthLabel();
        ApplyFilters();
    }

    private void UpdateMonthLabel()
        => MonthLabel = IsAllTime ? "All time" : MoneyFormat.Month(_filterMonth);

    private void RefreshEditorCategories()
    {
        var previousId = SelectedCategory?.Id;
        EditorCategories.Clear();
        foreach (var category in Categories.Where(c => c.Type == EditorType))
        {
            EditorCategories.Add(category);
        }

        if (SelectedCategory is null || SelectedCategory.Type != EditorType)
        {
            SelectedCategory = EditorCategories.FirstOrDefault(c => c.Id == previousId)
                ?? EditorCategories.FirstOrDefault();
        }
    }

    private void RefreshAccountFilters()
    {
        var previousId = SelectedAccountFilter?.AccountId;
        _suppressFilterUpdates = true;

        AccountFilters.Clear();
        AccountFilters.Add(new AccountFilterOption("All accounts", null));
        foreach (var account in Accounts)
        {
            AccountFilters.Add(new AccountFilterOption(account.Name, account.Id));
        }

        SelectedAccountFilter = AccountFilters.FirstOrDefault(f => f.AccountId == previousId)
            ?? AccountFilters[0];
        _suppressFilterUpdates = false;
    }

    private void UpdateSuggestion()
    {
        if (!IsEditorOpen)
        {
            HasSuggestion = false;
            return;
        }

        var suggestion = CategorySuggestionEngine.Suggest(Note, EditorType, Categories);
        if (suggestion is null)
        {
            _suggestedCategoryId = null;
            SuggestionText = string.Empty;
            HasSuggestion = false;
            return;
        }

        _suggestedCategoryId = suggestion.CategoryId;
        SuggestionText = $"Suggested: {suggestion.CategoryName} — {suggestion.Reason}";
        HasSuggestion = true;
    }

    private void ApplyFilters()
    {
        if (_suppressFilterUpdates)
        {
            return;
        }

        IEnumerable<Transaction> query = _allTransactions;

        if (!IsAllTime)
        {
            query = query.Where(t => FinancialAnalytics.MonthStart(t.Date) == _filterMonth);
        }

        if (SelectedTypeFilter?.Type is { } type)
        {
            query = query.Where(t => t.Type == type);
        }

        if (SelectedAccountFilter?.AccountId is { } accountId)
        {
            query = query.Where(t => t.AccountId == accountId);
        }

        var search = SearchText.Trim();
        if (search.Length > 0)
        {
            query = query.Where(t =>
                (t.Category?.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (t.Account?.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                t.Note.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                t.Amount.ToString("0.##").Contains(search, StringComparison.OrdinalIgnoreCase) ||
                t.Date.ToString("yyyy-MM-dd").Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        query = SelectedSortOption?.Sort switch
        {
            TransactionSort.OldestFirst => query.OrderBy(t => t.Date).ThenBy(t => t.Id),
            TransactionSort.HighestAmount => query.OrderByDescending(t => t.Amount).ThenByDescending(t => t.Date),
            TransactionSort.LowestAmount => query.OrderBy(t => t.Amount).ThenByDescending(t => t.Date),
            TransactionSort.Category => query.OrderBy(t => t.Category!.Name).ThenByDescending(t => t.Date),
            _ => query.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id)
        };

        var items = query.Select(ItemFactory.Transaction).ToList();

        Transactions.Clear();
        foreach (var item in items)
        {
            Transactions.Add(item);
        }

        HasTransactions = items.Count > 0;
        ResultSummary = items.Count == 0
            ? "No transactions match these filters"
            : $"{items.Count} transaction{(items.Count == 1 ? string.Empty : "s")} · net {MoneyFormat.SignedDh(items.Sum(i => i.SignedAmount))}";
    }
}
