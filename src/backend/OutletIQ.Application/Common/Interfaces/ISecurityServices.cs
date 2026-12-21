using OutletIQ.Domain.Entities;

namespace OutletIQ.Application.Common.Interfaces;

public interface IPasswordHasher
{
    string Hash(User user, string password);
    bool Verify(User user, string password);
}

public interface ITokenService
{
    /// <summary>Creates a signed JWT for the user and returns it with its expiry time.</summary>
    (string Token, DateTimeOffset ExpiresAt) CreateToken(User user, IReadOnlyList<Guid> outletIds);
}
