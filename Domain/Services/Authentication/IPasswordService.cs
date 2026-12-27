namespace Domain.Services;

public interface IPasswordService
{
    string Hash(string value);

    /// <summary>A null hash still does the full work, so response times don't reveal which accounts exist.</summary>
    bool Verify(string? hash, string value);
}
