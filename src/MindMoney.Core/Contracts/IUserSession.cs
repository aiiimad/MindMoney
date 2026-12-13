using MindMoney.Core.Models;

namespace MindMoney.Core.Contracts;

/// <summary>The signed-in local user. Owned by the application process only.</summary>
public interface IUserSession
{
    User? CurrentUser { get; }

    bool IsAuthenticated { get; }

    event EventHandler? SignedOut;

    void SignIn(User user);

    void SignOut();

    /// <summary>Returns the signed-in user id or throws when no one is signed in.</summary>
    int RequireUserId();
}
