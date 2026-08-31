namespace Shared.Validation;

/// <summary>
/// Shared regex patterns for input validation.
/// Iranian mobile accepts 09xxxxxxxxx, +989xxxxxxxxx, 989xxxxxxxxx, and 00989xxxxxxxxx.
/// </summary>
public static class ValidationPatterns
{
    public const string IranianMobile = @"^(?:0|98|\+98|0098)?9\d{9}$";
}
