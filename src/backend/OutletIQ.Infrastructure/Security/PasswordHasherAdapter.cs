using Microsoft.AspNetCore.Identity;
using OutletIQ.Domain.Entities;

namespace OutletIQ.Infrastructure.Security;

/// <summary>
/// Wraps ASP.NET Core Identity's PasswordHasher (PBKDF2 with HMAC-SHA512, random salt,
/// 100,000 iterations). We reuse the battle-tested hasher without pulling in all of Identity.
/// </summary>
internal sealed class PasswordHasherAdapter : Application.Common.Interfaces.IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    public bool Verify(User user, string password)
    {
        if (string.IsNullOrEmpty(user.PasswordHash)) return false;
        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
