namespace OutletIQ.Domain.Common;

/// <summary>
/// GST slabs allowed for an item, in percent.
/// Since the GST rate rationalisation of 22 September 2025 ("GST 2.0") the main slabs are
/// 5% and 18%, with 40% for luxury/sin goods and 0% for exempt items.
/// </summary>
public static class GstRates
{
    public static readonly IReadOnlyList<decimal> Allowed = [0m, 5m, 18m, 40m];

    public static bool IsValid(decimal rate) => Allowed.Contains(rate);
}
