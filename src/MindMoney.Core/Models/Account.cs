namespace MindMoney.Core.Models;

public sealed class Account
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public AccountType Type { get; set; }
    public decimal StartingBalance { get; set; }
    public string Color { get; set; } = "#6EA8FF";

    public List<Transaction> Transactions { get; set; } = new();
}
