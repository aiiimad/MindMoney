using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MindMoney.Core.Contracts;
using MindMoney.Core.Models;
using MindMoney.Infrastructure.Repositories;
using MindMoney.Infrastructure.Security;

namespace MindMoney.Tests;

public class AuthenticationTests
{
    private static (AuthenticationService Auth, UserSession Session) CreateService(TestDatabase database)
    {
        var session = new UserSession();
        var auth = new AuthenticationService(
            database.Factory,
            session,
            NullLogger<AuthenticationService>.Instance);
        return (auth, session);
    }

    [Fact]
    public async Task Registration_hashes_the_password_and_seeds_the_first_user()
    {
        await using var database = new TestDatabase();
        await database.InitializeAsync();
        var (auth, session) = CreateService(database);

        var result = await auth.RegisterAsync(new RegistrationRequest(
            "alice",
            "Alice Martin",
            "Str0ngPass",
            IncludeDemoData: true));

        Assert.True(result.Success, result.Error);
        Assert.NotNull(result.User);
        Assert.True(session.IsAuthenticated);
        Assert.Equal("Alice Martin", session.CurrentUser!.DisplayName);

        await using var db = database.CreateContext();
        var stored = await db.Users.SingleAsync();
        Assert.NotEqual("Str0ngPass", stored.PasswordHash);
        Assert.StartsWith("pbkdf2-sha256$", stored.PasswordHash);
        Assert.Equal(12, await db.Categories.CountAsync(c => c.UserId == stored.Id));
        Assert.Equal(3, await db.Accounts.CountAsync(a => a.UserId == stored.Id));
        Assert.True(await db.Transactions.CountAsync(t => t.UserId == stored.Id) > 30);
        Assert.True(await db.Goals.CountAsync(g => g.UserId == stored.Id) == 3);
        Assert.True(await auth.AnyUsersAsync());
    }

    [Fact]
    public async Task Registration_without_demo_data_creates_one_empty_account()
    {
        await using var database = new TestDatabase();
        await database.InitializeAsync();
        var (auth, _) = CreateService(database);

        var result = await auth.RegisterAsync(new RegistrationRequest(
            "new.user",
            "New User",
            "Str0ngPass",
            IncludeDemoData: false));

        Assert.True(result.Success, result.Error);
        await using var db = database.CreateContext();
        var userId = result.User!.Id;
        Assert.Equal(1, await db.Accounts.CountAsync(a => a.UserId == userId));
        Assert.Equal(12, await db.Categories.CountAsync(c => c.UserId == userId));
        Assert.Equal(0, await db.Transactions.CountAsync(t => t.UserId == userId));
        Assert.Equal(0, await db.Goals.CountAsync(g => g.UserId == userId));
    }

    [Fact]
    public async Task Login_accepts_the_correct_password_and_rejects_the_wrong_one()
    {
        await using var database = new TestDatabase();
        await database.InitializeAsync();
        var (auth, session) = CreateService(database);

        await auth.RegisterAsync(new RegistrationRequest("bob", "Bob", "Str0ngPass", false));
        await auth.LogoutAsync();
        Assert.False(session.IsAuthenticated);

        var wrong = await auth.LoginAsync("BOB", "wrong-password");
        Assert.False(wrong.Success);
        Assert.NotNull(wrong.Error);
        Assert.False(session.IsAuthenticated);

        var good = await auth.LoginAsync("Bob", "Str0ngPass");
        Assert.True(good.Success, good.Error);
        Assert.True(session.IsAuthenticated);

        await using var db = database.CreateContext();
        Assert.NotNull((await db.Users.SingleAsync()).LastLoginAt);
    }

    [Fact]
    public async Task Registration_rejects_duplicates_and_weak_input()
    {
        await using var database = new TestDatabase();
        await database.InitializeAsync();
        var (auth, _) = CreateService(database);

        var shortPassword = await auth.RegisterAsync(new RegistrationRequest("charlie", "Charlie", "a1", false));
        Assert.False(shortPassword.Success);

        var lettersOnly = await auth.RegisterAsync(new RegistrationRequest("charlie", "Charlie", "onlyletters", false));
        Assert.False(lettersOnly.Success);

        var badUsername = await auth.RegisterAsync(new RegistrationRequest("a b", "Charlie", "Str0ngPass", false));
        Assert.False(badUsername.Success);

        var created = await auth.RegisterAsync(new RegistrationRequest("charlie", "Charlie", "Str0ngPass", false));
        Assert.True(created.Success, created.Error);

        var duplicate = await auth.RegisterAsync(new RegistrationRequest("CHARLIE", "Other", "Str0ngPass", false));
        Assert.False(duplicate.Success);
        Assert.Contains("already", duplicate.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Two_users_see_only_their_own_finance_data()
    {
        await using var database = new TestDatabase();
        await database.InitializeAsync();
        var (auth, session) = CreateService(database);
        var repository = new FinanceRepository(database.Factory, session);

        var first = await auth.RegisterAsync(new RegistrationRequest("user.one", "User One", "Str0ngPass", false));
        Assert.True(first.Success, first.Error);

        var account = (await repository.GetAccountsAsync()).Single();
        var groceries = (await repository.GetCategoriesAsync())
            .First(c => c.Name == "Groceries" && c.Type == TransactionType.Expense);

        await repository.SaveTransactionAsync(new Transaction
        {
            Date = DateOnly.FromDateTime(DateTime.Today),
            Amount = 123.45m,
            Type = TransactionType.Expense,
            CategoryId = groceries.Id,
            AccountId = account.Id,
            Note = "user-one-only"
        });

        await auth.LogoutAsync();
        var second = await auth.RegisterAsync(new RegistrationRequest("user.two", "User Two", "Str0ngPass", true));
        Assert.True(second.Success, second.Error);

        var secondTransactions = await repository.GetTransactionsAsync();
        Assert.True(secondTransactions.Count > 0);
        Assert.DoesNotContain(secondTransactions, t => t.Note == "user-one-only");

        await auth.LogoutAsync();
        await auth.LoginAsync("user.one", "Str0ngPass");
        var firstTransactions = await repository.GetTransactionsAsync();
        var only = Assert.Single(firstTransactions);
        Assert.Equal(123.45m, only.Amount);
        Assert.Equal("user-one-only", only.Note);
    }

    [Fact]
    public async Task First_registration_claims_legacy_rows_instead_of_seeding_demo_data()
    {
        await using var database = new TestDatabase();
        await LegacyDatabase.CreateAsync(database.Path);
        await database.InitializeAsync();
        var (auth, _) = CreateService(database);

        var result = await auth.RegisterAsync(new RegistrationRequest("claimer", "Claimer", "Str0ngPass", true));

        Assert.True(result.Success, result.Error);

        await using var db = database.CreateContext();
        var userId = result.User!.Id;
        Assert.True(await db.Accounts.AnyAsync(a => a.UserId == userId && a.Name == "Legacy Bank"));
        Assert.True(await db.Categories.AnyAsync(c => c.UserId == userId && c.Name == "Legacy Groceries"));
        Assert.True(await db.Transactions.AnyAsync(t => t.UserId == userId && t.Note == "Legacy shop"));
        Assert.True(await db.Goals.AnyAsync(g => g.UserId == userId && g.Name == "Legacy Goal"));
        Assert.Equal(0, await db.Categories.CountAsync(c => c.UserId == userId && c.Name == "Salary"));
        Assert.False(await auth.HasLegacyDataAsync());
    }
}
