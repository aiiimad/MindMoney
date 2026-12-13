namespace MindMoney.Core.Models;

public sealed class Budget
{
    public int Id { get; set; }
    public int UserId { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    /// <summary>The first day of the month the budget applies to.</summary>
    public DateOnly Month { get; set; }

    public decimal Limit { get; set; }
}
