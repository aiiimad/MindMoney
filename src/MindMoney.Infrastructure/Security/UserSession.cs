using MindMoney.Core.Contracts;
using MindMoney.Core.Models;

namespace MindMoney.Infrastructure.Security;

public sealed class UserSession : IUserSession
{
    private User? _currentUser;

    public User? CurrentUser => _currentUser;

    public bool IsAuthenticated => _currentUser is not null;

    public event EventHandler? SignedOut;

    public void SignIn(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        _currentUser = user;
    }

    public void SignOut()
    {
        if (_currentUser is null)
        {
            return;
        }

        _currentUser = null;
        SignedOut?.Invoke(this, EventArgs.Empty);
    }

    public int RequireUserId()
        => _currentUser?.Id ?? throw new InvalidOperationException("No user is signed in.");
}
