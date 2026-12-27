using System.Security.Cryptography;
using Domain.Services;
using Microsoft.AspNetCore.Identity;

namespace Api.Authentication;

internal sealed class PasswordService : IPasswordService
{
    private static readonly object Owner = new();
    private readonly PasswordHasher<object> hasher = new();
    private readonly string placeholder;

    public PasswordService() => placeholder = Hash(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

    public string Hash(string value) => hasher.HashPassword(Owner, value);

    public bool Verify(string? hash, string value)
    {
        var result = hasher.VerifyHashedPassword(Owner, hash ?? placeholder, value);
        return hash != null && result != PasswordVerificationResult.Failed;
    }
}
