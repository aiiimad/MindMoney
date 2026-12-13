using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MindMoney.Core.Contracts;
using MindMoney.Core.Models;
using MindMoney.Core.Security;
using MindMoney.Infrastructure.Data;

namespace MindMoney.Infrastructure.Security;

public sealed class AuthenticationService(
    IDbContextFactory<FinanceDbContext> contextFactory,
    IUserSession session,
    ILogger<AuthenticationService> logger) : IAuthenticationService
{
    public async Task<AuthenticationResult> LoginAsync(
        string username,
        string password,
        CancellationToken ct = default)
    {
        var normalized = NormalizeUsername(username);
        if (normalized.Length == 0 || string.IsNullOrWhiteSpace(password))
        {
            return AuthenticationResult.Fail("Enter your username and password.");
        }

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FirstOrDefaultAsync(u => u.NormalizedUsername == normalized, ct);

        if (user is null || !PasswordHasher.Verify(password, user.PasswordHash))
        {
            logger.LogWarning("Failed login attempt for username {Username}", normalized);
            return AuthenticationResult.Fail("Incorrect username or password.");
        }

        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        session.SignIn(user);
        logger.LogInformation("User {UserId} signed in", user.Id);
        return AuthenticationResult.Ok(user);
    }

    public async Task<AuthenticationResult> RegisterAsync(
        RegistrationRequest request,
        CancellationToken ct = default)
    {
        var username = (request.Username ?? string.Empty).Trim();
        var normalized = NormalizeUsername(username);
        var displayName = string.IsNullOrWhiteSpace(request.DisplayName)
            ? username
            : request.DisplayName.Trim();
        var password = request.Password ?? string.Empty;

        var validation = Validate(username, displayName, password);
        if (validation is not null)
        {
            return AuthenticationResult.Fail(validation);
        }

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        try
        {
            if (await db.Users.AnyAsync(u => u.NormalizedUsername == normalized, ct))
            {
                return AuthenticationResult.Fail("That username is already in use.");
            }

            var user = new User
            {
                Username = username,
                NormalizedUsername = normalized,
                DisplayName = displayName,
                PasswordHash = PasswordHasher.Hash(password),
                CreatedAt = DateTime.UtcNow
            };

            db.Users.Add(user);
            await db.SaveChangesAsync(ct);

            var claimedLegacyData = await DbInitializer.ClaimLegacyDataAsync(db, user.Id, ct);
            if (!claimedLegacyData)
            {
                await DbInitializer.SeedNewUserAsync(db, user.Id, request.IncludeDemoData, ct);
            }

            await transaction.CommitAsync(ct);

            session.SignIn(user);
            logger.LogInformation(
                "Registered user {UserId} (demo data: {IncludeDemoData}, legacy claim: {Claimed})",
                user.Id,
                request.IncludeDemoData,
                claimedLegacyData);
            return AuthenticationResult.Ok(user);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(ct);
            logger.LogError(ex, "Registration failed for username {Username}", normalized);
            return AuthenticationResult.Fail("The account could not be created. Please try again.");
        }
    }

    public Task LogoutAsync()
    {
        var userId = session.CurrentUser?.Id;
        session.SignOut();
        logger.LogInformation("User {UserId} signed out", userId);
        return Task.CompletedTask;
    }

    public async Task<bool> HasLegacyDataAsync(CancellationToken ct = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        return await DbInitializer.AnyLegacyDataAsync(db, ct);
    }

    public async Task<bool> AnyUsersAsync(CancellationToken ct = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        return await db.Users.AnyAsync(ct);
    }

    private static string? Validate(string username, string displayName, string password)
    {
        if (username.Length is < 3 or > 32)
        {
            return "Username must be between 3 and 32 characters.";
        }

        if (!username.All(c => char.IsLetterOrDigit(c) || c is '.' or '_' or '-'))
        {
            return "Username can contain letters, digits, dots, underscores and hyphens only.";
        }

        if (displayName.Length is < 1 or > 60)
        {
            return "Display name must be between 1 and 60 characters.";
        }

        if (password.Length < 8)
        {
            return "Password must be at least 8 characters.";
        }

        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            return "Password must contain at least one letter and one digit.";
        }

        return null;
    }

    private static string NormalizeUsername(string? username)
        => (username ?? string.Empty).Trim().ToLowerInvariant();
}
