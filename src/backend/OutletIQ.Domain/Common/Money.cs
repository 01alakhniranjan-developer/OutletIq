namespace OutletIQ.Domain.Common;

/// <summary>
/// Rounding rules for rupee amounts. Every amount is rounded to 2 decimals,
/// half away from zero (the way people expect: 2.345 becomes 2.35, not banker's rounding 2.34).
/// Keeping this in one place means the API, reports and tests all agree on the same paise.
/// </summary>
public static class Money
{
    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
