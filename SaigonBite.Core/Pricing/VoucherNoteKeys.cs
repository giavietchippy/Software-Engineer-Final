namespace SaigonBite.Core.Pricing;

/// <summary>
/// Stable resource keys for A-11 voucher notes. Stored on orders; the web layer localizes for display.
/// </summary>
public static class VoucherNoteKeys
{
    public const string Inactive = "VoucherNote_Inactive";
    public const string OutsideValidity = "VoucherNote_OutsideValidity";
    public const string BelowMinimum = "VoucherNote_BelowMinimum";
    public const string OnlyOne = "VoucherNote_OnlyOne";

    private const string NotFoundPrefix = "VoucherNote_NotFound|";

    public static string NotFound(string code) => NotFoundPrefix + (code ?? string.Empty).Trim();
}