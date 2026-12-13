namespace MindMoney.Core.Models;

public enum TransactionType
{
    Expense = 0,
    Income = 1
}

public enum AccountType
{
    Cash = 0,
    Bank = 1,
    Savings = 2,
    CreditCard = 3
}

public enum InsightKind
{
    Info = 0,
    Positive = 1,
    Warning = 2
}
