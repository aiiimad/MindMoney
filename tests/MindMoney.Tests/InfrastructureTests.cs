using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MindMoney.Core.Models;
using MindMoney.Infrastructure.Data;

namespace MindMoney.Tests;

public class InfrastructureTests
{
    [Fact]
    public async Task Initialize_creates_the_versioned_schema_on_a_fresh_database()
    {
        await using var database = new TestDatabase();

        await database.InitializeAsync();

        Assert.True(File.Exists(database.Path));
        Assert.Equal(DatabaseMigrator.CurrentVersion, await ScalarAsync(database.Path, "PRAGMA user_version;"));
        Assert.Equal(1, await ScalarAsync(
            database.Path,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'Users';"));
        Assert.Equal(1, await ScalarAsync(
            database.Path,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'GoalContributions';"));
    }

    [Fact]
    public async Task Initialize_is_idempotent()
    {
        await using var database = new TestDatabase();
        await database.InitializeAsync();

        await using var db = database.CreateContext();
        var second = await DatabaseMigrator.EnsureUpToDateAsync(db, database.Path);

        Assert.False(second.Created);
        Assert.False(second.Migrated);
        Assert.Null(second.BackupPath);
    }

    [Fact]
    public async Task Legacy_database_is_backed_up_and_upgraded_without_losing_rows()
    {
        await using var database = new TestDatabase();
        await LegacyDatabase.CreateAsync(database.Path);

        await using var db = database.CreateContext();
        var result = await DatabaseMigrator.EnsureUpToDateAsync(db, database.Path);

        Assert.False(result.Created);
        Assert.True(result.Migrated);
        Assert.NotNull(result.BackupPath);
        Assert.True(File.Exists(result.BackupPath));

        Assert.Equal(DatabaseMigrator.CurrentVersion, await ScalarAsync(database.Path, "PRAGMA user_version;"));
        Assert.Equal(1, await ScalarAsync(
            database.Path,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'Users';"));
        Assert.Equal(1, await ScalarAsync(
            database.Path,
            "SELECT COUNT(*) FROM pragma_table_info('Goals') WHERE name = 'UserId';"));
        Assert.Equal(1, await ScalarAsync(
            database.Path,
            "SELECT COUNT(*) FROM GoalContributions WHERE Amount = '500.0' OR Amount = '500';"));
        Assert.Equal(1, await ScalarAsync(database.Path, "SELECT COUNT(*) FROM Accounts WHERE Name = 'Legacy Bank';"));
        Assert.Equal(1, await ScalarAsync(database.Path, "SELECT COUNT(*) FROM Transactions WHERE Note = 'Legacy shop';"));

        var backupHasOldSchema = await ScalarAsync(
            result.BackupPath!,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'Users';");
        Assert.Equal(0, backupHasOldSchema);
    }

    [Fact]
    public async Task Demo_seed_and_reset_keep_the_user_but_replace_only_their_finance_data()
    {
        await using var database = new TestDatabase();
        await database.InitializeAsync();
        var user = await database.CreateUserAsync();

        await using (var seedDb = database.CreateContext())
        {
            await DbInitializer.SeedNewUserAsync(seedDb, user.Id, includeDemoData: true);
        }

        await using (var checkDb = database.CreateContext())
        {
            Assert.Equal(3, await checkDb.Accounts.CountAsync(a => a.UserId == user.Id));
            Assert.Equal(12, await checkDb.Categories.CountAsync(c => c.UserId == user.Id));
            Assert.Equal(3, await checkDb.Goals.CountAsync(g => g.UserId == user.Id));
            Assert.Equal(48, await checkDb.Budgets.CountAsync(b => b.UserId == user.Id));
            Assert.True(await checkDb.Transactions.CountAsync(t => t.UserId == user.Id) > 30);
            Assert.True(await checkDb.GoalContributions.CountAsync(c => c.UserId == user.Id) >= 15);
        }

        await using (var resetDb = database.CreateContext())
        {
            await DbInitializer.ResetUserDataAsync(resetDb, user.Id, includeDemoData: false);
        }

        await using (var verifyDb = database.CreateContext())
        {
            Assert.Equal(1, await verifyDb.Users.CountAsync());
            Assert.Equal(1, await verifyDb.Accounts.CountAsync(a => a.UserId == user.Id));
            Assert.Equal(12, await verifyDb.Categories.CountAsync(c => c.UserId == user.Id));
            Assert.Equal(0, await verifyDb.Transactions.CountAsync(t => t.UserId == user.Id));
            Assert.Equal(0, await verifyDb.Goals.CountAsync(g => g.UserId == user.Id));
            Assert.Equal(0, await verifyDb.Budgets.CountAsync(b => b.UserId == user.Id));
        }
    }

    private static async Task<long> ScalarAsync(string path, string sql)
    {
        await using var connection = new SqliteConnection($"Data Source={path}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt64(result);
    }
}
