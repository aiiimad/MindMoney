using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MindMoney.Core.Contracts;
using MindMoney.Infrastructure.Data;
using MindMoney.Infrastructure.Repositories;
using MindMoney.Infrastructure.Security;
using MindMoney.Infrastructure.Services;

namespace MindMoney.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string databasePath)
    {
        var directory = Path.GetDirectoryName(databasePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        services.AddSingleton(new DatabaseOptions(databasePath));
        services.AddDbContextFactory<FinanceDbContext>(options =>
            options.UseSqlite($"Data Source={databasePath}"));

        services.AddSingleton<IUserSession, UserSession>();
        services.AddSingleton<IAuthenticationService, AuthenticationService>();
        services.AddSingleton<IFinanceRepository, FinanceRepository>();
        services.AddSingleton<IMaintenanceService, DatabaseMaintenanceService>();
        return services;
    }

    /// <summary>Creates or safely upgrades the local database before any window is shown.</summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<FinanceDbContext>>();
        var options = scope.ServiceProvider.GetRequiredService<DatabaseOptions>();
        await using var db = await factory.CreateDbContextAsync(ct);
        await DbInitializer.InitializeAsync(db, options.DatabasePath, ct);
    }
}
