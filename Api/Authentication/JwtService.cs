using Api.Options;
using Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Api.Authentication;

public sealed class JwtService(IOptions<JwtOptions> options)
{
    private readonly JwtOptions settings = options.Value;
    private readonly SymmetricSecurityKey key = new(Convert.FromBase64String(options.Value.Key));

    public TokenValidationParameters Validation => new()
    {
        ValidIssuer = settings.Issuer,
        ValidAudience = settings.Audience,
        NameClaimType = "name",
        RoleClaimType = "role",
        IssuerSigningKey = key,
        ValidateIssuerSigningKey = true,
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = TimeSpan.FromSeconds(15)
    };

    public (string Token, DateTime ExpiresAtUtc) Issue(User user)
    {
        var expires = DateTime.UtcNow.AddMinutes(settings.LifetimeMinutes);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Expires = expires,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = user.Id.ToString(),
                ["email"] = user.Email,
                ["name"] = user.Name,
                ["role"] = user.Role.ToString(),
                ["jti"] = Guid.NewGuid().ToString()
            },
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        });
        return (token, expires);
    }
}
