namespace Domain.Services;

public static class OrderRules
{
    public const int CodeMaxLength = 40;
    public const int ShippingServiceMaxLength = 60;
    public const int RecipientMaxLength = 100;
    public const int CityMaxLength = 100;
    public const int ItemsMax = 50;
    public const int QuantityMax = 1_000;

    public static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();
}
