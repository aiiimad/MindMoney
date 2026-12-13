namespace MindMoney.Core.Models;

public sealed class Category
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public TransactionType Type { get; set; }
    public string Icon { get; set; } = "•";
    public string Color { get; set; } = "#6EA8FF";
    public bool IsSystem { get; set; } = true;

    public List<Transaction> Transactions { get; set; } = new();
    public List<Budget> Budgets { get; set; } = new();
}
