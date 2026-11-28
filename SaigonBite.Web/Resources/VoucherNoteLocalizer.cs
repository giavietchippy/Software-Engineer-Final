using System.Globalization;
using Microsoft.Extensions.Localization;

namespace SaigonBite.Web.Resources;

/// <summary>Maps stored voucher note keys (and legacy English sentences) to localized UI text.</summary>
public static class VoucherNoteLocalizer
{
    private const string NotFoundPrefix = "VoucherNote_NotFound|";
    private const string NotFoundResource = "VoucherNote_NotFound";

    private static readonly Dictionary<string, string> LegacyEnglish = new(StringComparer.Ordinal)
    {
        ["Voucher is not active."] = "VoucherNote_Inactive",
        ["This voucher code is not active."] = "VoucherNote_Inactive",
        ["Voucher is outside its validity dates."] = "VoucherNote_OutsideValidity",
        ["This voucher code is outside its validity dates."] = "VoucherNote_OutsideValidity",
        ["Subtotal is below the voucher's minimum."] = "VoucherNote_BelowMinimum",
        ["Subtotal is below this voucher's minimum."] = "VoucherNote_BelowMinimum",
        ["Subtotal is below this voucher code's minimum."] = "VoucherNote_BelowMinimum",
        ["Only one voucher code can be used per order (A-11)."] = "VoucherNote_OnlyOne",
        ["Only one voucher code can be used per order."] = "VoucherNote_OnlyOne",
    };

    public static string Format(IStringLocalizer<SharedResource> localizer, string? storedNote)
    {
        if (string.IsNullOrWhiteSpace(storedNote)) return string.Empty;

        if (TryParseLegacyNotFound(storedNote, out var legacyCode))
            return FormatNotFound(localizer, legacyCode);

        var key = LegacyEnglish.TryGetValue(storedNote, out var mapped) ? mapped : storedNote;

        if (key.StartsWith(NotFoundPrefix, StringComparison.Ordinal))
            return FormatNotFound(localizer, key[NotFoundPrefix.Length..]);

        if (key.StartsWith("VoucherNote_", StringComparison.Ordinal))
        {
            var text = localizer[key];
            return text.ResourceNotFound ? storedNote : text.Value;
        }

        var generic = localizer[key];
        return generic.ResourceNotFound ? storedNote : generic.Value;
    }

    private static string FormatNotFound(IStringLocalizer<SharedResource> localizer, string code)
    {
        var localized = localizer[NotFoundResource, code];
        if (!localized.ResourceNotFound)
            return localized.Value;

        // Fallback if the satellite resource is missing — keep EN/VI templates aligned.
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "vi"
            ? $"Không tìm thấy mã giảm giá '{code}'."
            : $"Voucher code '{code}' was not found.";
    }

    private static bool TryParseLegacyNotFound(string note, out string code)
    {
        code = string.Empty;
        const string prefix = "Voucher '";
        const string prefixCode = "Voucher code '";
        string? startPrefix = null;
        if (note.StartsWith(prefixCode, StringComparison.Ordinal))
            startPrefix = prefixCode;
        else if (note.StartsWith(prefix, StringComparison.Ordinal))
            startPrefix = prefix;

        if (startPrefix is null || !note.Contains("was not found", StringComparison.Ordinal))
            return false;

        var start = startPrefix.Length;
        var end = note.IndexOf('\'', start);
        if (end <= start) return false;
        code = note[start..end];
        return true;
    }
}