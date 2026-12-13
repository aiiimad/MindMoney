using MindMoney.Core.Models;

namespace MindMoney.Core.Contracts;

public sealed record AuthenticationResult(bool Success, string? Error, User? User)
{
    public static AuthenticationResult Ok(User user) => new(true, null, user);

    public static AuthenticationResult Fail(string error) => new(false, error, null);
}

public sealed record RegistrationRequest(
    string Username,
    string DisplayName,
    string Password,
    bool IncludeDemoData);

public interface IAuthenticationService
{
    Task<AuthenticationResult> LoginAsync(string username, string password, CancellationToken ct = default);

    Task<AuthenticationResult> RegisterAsync(RegistrationRequest request, CancellationToken ct = default);

    Task LogoutAsync();

    /// <summary>True when the database contains pre-authentication rows that have no owner.</summary>
    Task<bool> HasLegacyDataAsync(CancellationToken ct = default);

    Task<bool> AnyUsersAsync(CancellationToken ct = default);
}
