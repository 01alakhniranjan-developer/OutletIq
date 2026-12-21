using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Domain.Entities;

namespace OutletIQ.Infrastructure.Security;

/// <summary>Claim names shared by the token writer and the code that reads the current user.</summary>
public static class OutletIqClaims
{
    public const string Subject = JwtRegisteredClaimNames.Sub;
    public const string UserName = JwtRegisteredClaimNames.UniqueName;
    public const string FullName = "name";
    public const string Role = "role";
    public const string Outlet = "outlet";
}

public sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    public (string Token, DateTimeOffset ExpiresAt) CreateToken(User user, IReadOnlyList<Guid> outletIds)
    {
        var jwt = options.Value;
        var now = clock.GetUtcNow();
        var expires = now.AddMinutes(jwt.ExpiryMinutes);

        var claims = new List<Claim>
        {
            new(OutletIqClaims.Subject, user.Id.ToString()),
            new(OutletIqClaims.UserName, user.UserName),
            new(OutletIqClaims.FullName, user.FullName),
            new(OutletIqClaims.Role, user.Role.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        // Outlet scope travels in the token, so most requests need no extra DB lookup.
        // Admins get no outlet claims: they are not limited to a list.
        if (user.Role != Domain.Enums.Role.Admin)
            claims.AddRange(outletIds.Select(id => new Claim(OutletIqClaims.Outlet, id.ToString())));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = new SigningCredentials(CreateKey(jwt.Key), SecurityAlgorithms.HmacSha256)
        };

        return (new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }

    public static SymmetricSecurityKey CreateKey(string key) => new(Encoding.UTF8.GetBytes(key));
}
