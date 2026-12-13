using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MindMoney.Core.Models;
using MindMoney.Core.Security;
using MindMoney.Infrastructure.Data;

namespace MindMoney.Tests;

/// <summary>Disposable, isolated SQLite database under the system temp folder.</summary>
internal sealed class TestDatabase : IAsyncDisposable
{
    private readonly string _folder;

    public TestDatabase()
    {
        _folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "mindmoney-tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        Path = System.IO.Path.Combine(_folder, "mindmoney.db");
        Options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseSqlite($"Data Source={Path}")
            .Options;
    }

    public string Path { get; }

    public DbContextOptions<FinanceDbContext> Options { get; }

    public IDbContextFactory<FinanceDbContext> Factory => new TestContextFactory(Options);

    public FinanceDbContext CreateContext() => new(Options);

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await DatabaseMigrator.EnsureUpToDateAsync(db, Path);
    }

    public async Task<User> CreateUserAsync(string username = "tester", string displayName = "Tester")
    {
        await using var db = CreateContext();
        var user = new User
        {
            Username = username,
            NormalizedUsername = username.ToLowerInvariant(),
            DisplayName = displayName,
            PasswordHash = PasswordHasher.Hash("Passw0rd!"),
            CreatedAt = DateTime.UtcNow
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public async ValueTask DisposeAsync()
    {
        await Task.Yield();
        SqliteConnection.ClearAllPools();
        try
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, recursive: true);
            }
        }
        catch (IOException)
        {
            // A locked pager file should not fail a test run.
        }
    }
}

internal sealed class TestContextFactory(DbContextOptions<FinanceDbContext> options)
    : IDbContextFactory<FinanceDbContext>
{
    public FinanceDbContext CreateDbContext() => new(options);

    public Task<FinanceDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CreateDbContext());
}

/// <summary>
/// Builds the pre-authentication (user_version 0) schema used by the released app, including
/// representative rows, so migration and legacy-claim behaviour can be tested against it.
/// </summary>
internal static class LegacyDatabase
{
    public static async Task CreateAsync(string path)
    {
        await using var connection = new SqliteConnection($"Data Source={path}");
        await connection.OpenAsync();

        var schema = """
            CREATE TABLE "Accounts" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Accounts" PRIMARY KEY AUTOINCREMENT,
                "Name" TEXT NOT NULL,
                "Type" INTEGER NOT NULL,
                "StartingBalance" TEXT NOT NULL,
                "Color" TEXT NOT NULL
            );
            CREATE TABLE "Categories" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Categories" PRIMARY KEY AUTOINCREMENT,
                "Name" TEXT NOT NULL,
                "Type" INTEGER NOT NULL,
                "Icon" TEXT NOT NULL,
                "Color" TEXT NOT NULL,
                "IsSystem" INTEGER NOT NULL
            );
            CREATE UNIQUE INDEX "IX_Categories_Name" ON "Categories" ("Name");
            CREATE TABLE "Transactions" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Transactions" PRIMARY KEY AUTOINCREMENT,
                "Date" TEXT NOT NULL,
                "Amount" TEXT NOT NULL,
                "Type" INTEGER NOT NULL,
                "Note" TEXT NOT NULL,
                "CategoryId" INTEGER NOT NULL,
                "AccountId" INTEGER NOT NULL
            );
            CREATE TABLE "Budgets" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Budgets" PRIMARY KEY AUTOINCREMENT,
                "CategoryId" INTEGER NOT NULL,
                "Month" TEXT NOT NULL,
                "Limit" TEXT NOT NULL
            );
            CREATE UNIQUE INDEX "IX_Budgets_CategoryId_Month" ON "Budgets" ("CategoryId", "Month");
            CREATE TABLE "Goals" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Goals" PRIMARY KEY AUTOINCREMENT,
                "Name" TEXT NOT NULL,
                "TargetAmount" TEXT NOT NULL,
                "SavedAmount" TEXT NOT NULL,
                "Deadline" TEXT NULL,
                "Icon" TEXT NOT NULL,
                "Color" TEXT NOT NULL
            );
            INSERT INTO "Accounts" ("Name", "Type", "StartingBalance", "Color")
                VALUES ('Legacy Bank', 1, '2500.0', '#059669');
            INSERT INTO "Categories" ("Name", "Type", "Icon", "Color", "IsSystem")
                VALUES ('Legacy Groceries', 0, '🛒', '#10B981', 1);
            INSERT INTO "Transactions" ("Date", "Amount", "Type", "Note", "CategoryId", "AccountId")
                VALUES ('2025-12-10', '120.0', 0, 'Legacy shop', 1, 1);
            INSERT INTO "Budgets" ("CategoryId", "Month", "Limit")
                VALUES (1, '2025-12-01', '450.0');
            INSERT INTO "Goals" ("Name", "TargetAmount", "SavedAmount", "Deadline", "Icon", "Color")
                VALUES ('Legacy Goal', '1000.0', '500.0', NULL, '🎯', '#059669');
            """;

        await using var command = connection.CreateCommand();
        command.CommandText = schema;
        await command.ExecuteNonQueryAsync();
        SqliteConnection.ClearAllPools();
    }
}
