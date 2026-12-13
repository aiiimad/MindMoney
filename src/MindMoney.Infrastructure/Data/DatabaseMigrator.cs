using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MindMoney.Infrastructure.Data;

public sealed record DatabaseMigrationResult(bool Created, bool Migrated, string? BackupPath);

/// <summary>
/// Versioned SQLite bootstrap. Fresh databases are created from the EF model. Legacy
/// databases created by the pre-authentication version are backed up and upgraded in place
/// so no user data is lost.
/// </summary>
public static class DatabaseMigrator
{
    public const int CurrentVersion = 1;

    public static async Task<DatabaseMigrationResult> EnsureUpToDateAsync(
        FinanceDbContext db,
        string databasePath,
        CancellationToken ct = default)
    {
        var state = await InspectAsync(databasePath, ct);

        if (!state.HasTables)
        {
            await db.Database.EnsureCreatedAsync(ct);
            await db.Database.ExecuteSqlRawAsync($"PRAGMA user_version = {CurrentVersion};", ct);
            return new DatabaseMigrationResult(Created: true, Migrated: false, BackupPath: null);
        }

        if (state.UserVersion >= CurrentVersion && state.HasUsersTable)
        {
            return new DatabaseMigrationResult(false, false, null);
        }

        if (state.HasUsersTable)
        {
            await db.Database.ExecuteSqlRawAsync($"PRAGMA user_version = {CurrentVersion};", ct);
            return new DatabaseMigrationResult(false, true, null);
        }

        var backupPath = await CreateBackupAsync(databasePath, "pre-upgrade", ct);
        await MigrateLegacyAsync(databasePath, ct);
        return new DatabaseMigrationResult(false, true, backupPath);
    }

    public static async Task<string> CreateBackupAsync(
        string databasePath,
        string reason,
        CancellationToken ct = default)
    {
        var directory = Path.GetDirectoryName(databasePath) ?? AppContext.BaseDirectory;
        var backupDirectory = Path.Combine(directory, "backups");
        Directory.CreateDirectory(backupDirectory);

        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        var safeReason = string.IsNullOrWhiteSpace(reason) ? "backup" : reason;
        var backupPath = Path.Combine(backupDirectory, $"mindmoney-{safeReason}-{stamp}.db");

        await using var source = new SqliteConnection($"Data Source={databasePath}");
        await source.OpenAsync(ct);
        await using var destination = new SqliteConnection($"Data Source={backupPath}");
        await destination.OpenAsync(ct);
        source.BackupDatabase(destination);

        return backupPath;
    }

    private static async Task<DatabaseState> InspectAsync(string databasePath, CancellationToken ct)
    {
        if (!File.Exists(databasePath))
        {
            return new DatabaseState(false, false, 0);
        }

        await using var connection = new SqliteConnection($"Data Source={databasePath}");
        await connection.OpenAsync(ct);

        var userVersion = 0;
        await using (var versionCommand = connection.CreateCommand())
        {
            versionCommand.CommandText = "PRAGMA user_version;";
            userVersion = Convert.ToInt32(await versionCommand.ExecuteScalarAsync(ct));
        }

        var hasTables = false;
        var hasUsers = false;

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%';";
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                hasTables = true;
                if (string.Equals(reader.GetString(0), "Users", StringComparison.OrdinalIgnoreCase))
                {
                    hasUsers = true;
                }
            }
        }

        return new DatabaseState(hasTables, hasUsers, userVersion);
    }

    private static async Task MigrateLegacyAsync(string databasePath, CancellationToken ct)
    {
        await using var connection = new SqliteConnection($"Data Source={databasePath}");
        await connection.OpenAsync(ct);

        await using (var pragma = connection.CreateCommand())
        {
            pragma.CommandText = "PRAGMA foreign_keys = OFF;";
            await pragma.ExecuteNonQueryAsync(ct);
        }

        await using var transaction = await connection.BeginTransactionAsync(ct);

        var statements = new[]
        {
            """
            CREATE TABLE IF NOT EXISTS "Users" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Users" PRIMARY KEY AUTOINCREMENT,
                "Username" TEXT NOT NULL,
                "NormalizedUsername" TEXT NOT NULL,
                "DisplayName" TEXT NOT NULL,
                "PasswordHash" TEXT NOT NULL,
                "CreatedAt" TEXT NOT NULL,
                "LastLoginAt" TEXT NULL
            );
            """,
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_NormalizedUsername" ON "Users" ("NormalizedUsername");""",
            """ALTER TABLE "Accounts" ADD COLUMN "UserId" INTEGER NOT NULL DEFAULT 0;""",
            """ALTER TABLE "Categories" ADD COLUMN "UserId" INTEGER NOT NULL DEFAULT 0;""",
            """ALTER TABLE "Transactions" ADD COLUMN "UserId" INTEGER NOT NULL DEFAULT 0;""",
            """ALTER TABLE "Budgets" ADD COLUMN "UserId" INTEGER NOT NULL DEFAULT 0;""",
            """ALTER TABLE "Goals" ADD COLUMN "UserId" INTEGER NOT NULL DEFAULT 0;""",
            """CREATE INDEX IF NOT EXISTS "IX_Accounts_UserId" ON "Accounts" ("UserId");""",
            """CREATE INDEX IF NOT EXISTS "IX_Goals_UserId" ON "Goals" ("UserId");""",
            """CREATE INDEX IF NOT EXISTS "IX_Transactions_UserId_Date" ON "Transactions" ("UserId", "Date");""",
            """DROP INDEX IF EXISTS "IX_Categories_Name";""",
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_Categories_UserId_Name" ON "Categories" ("UserId", "Name");""",
            """DROP INDEX IF EXISTS "IX_Budgets_CategoryId_Month";""",
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_Budgets_UserId_CategoryId_Month" ON "Budgets" ("UserId", "CategoryId", "Month");""",
            """
            CREATE TABLE IF NOT EXISTS "GoalContributions" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_GoalContributions" PRIMARY KEY AUTOINCREMENT,
                "UserId" INTEGER NOT NULL,
                "GoalId" INTEGER NOT NULL,
                "Amount" TEXT NOT NULL,
                "Date" TEXT NOT NULL,
                "Note" TEXT NOT NULL,
                CONSTRAINT "FK_GoalContributions_Goals_GoalId" FOREIGN KEY ("GoalId") REFERENCES "Goals" ("Id") ON DELETE CASCADE
            );
            """,
            """CREATE INDEX IF NOT EXISTS "IX_GoalContributions_UserId_Date" ON "GoalContributions" ("UserId", "Date");""",
            """CREATE INDEX IF NOT EXISTS "IX_GoalContributions_GoalId" ON "GoalContributions" ("GoalId");""",
            """
            INSERT INTO "GoalContributions" ("UserId", "GoalId", "Amount", "Date", "Note")
            SELECT 0, "Id", "SavedAmount", date('now'), 'Opening balance (migrated)'
            FROM "Goals"
            WHERE CAST("SavedAmount" AS REAL) > 0;
            """,
            $"PRAGMA user_version = {CurrentVersion};"
        };

        try
        {
            foreach (var sql in statements)
            {
                await using var command = connection.CreateCommand();
                command.Transaction = (SqliteTransaction)transaction;
                command.CommandText = sql;
                await command.ExecuteNonQueryAsync(ct);
            }

            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }

        await using (var pragma = connection.CreateCommand())
        {
            pragma.CommandText = "PRAGMA foreign_keys = ON;";
            await pragma.ExecuteNonQueryAsync(ct);
        }
    }

    private sealed record DatabaseState(bool HasTables, bool HasUsersTable, int UserVersion);
}
