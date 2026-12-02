using Microsoft.Extensions.Localization;
using SaigonBite.Web.Data;

namespace SaigonBite.Web.Resources;

/// <summary>Localized display names for seeded hub, brand and menu rows (DB keeps English keys).</summary>
public static class CatalogLocalization
{
    public static string Hub(IStringLocalizer<SharedResource> localizer, int hubId, string fallback) =>
        Translate(localizer, $"SeedHub_{hubId}", fallback);

    public static string HubByDbName(IStringLocalizer<SharedResource> localizer, string? dbName)
    {
        if (string.IsNullOrWhiteSpace(dbName)) return string.Empty;
        return dbName switch
        {
            "Hub District 1" => Hub(localizer, 1, dbName),
            "Hub Binh Thanh" => Hub(localizer, 2, dbName),
            "Hub Thu Duc" => Hub(localizer, 3, dbName),
            _ => Translate(localizer, $"SeedHubName_{dbName}", dbName)
        };
    }

    public static string Brand(IStringLocalizer<SharedResource> localizer, int brandId, string fallback) =>
        Translate(localizer, $"SeedBrand_{brandId}", fallback);

    public static string MenuItem(IStringLocalizer<SharedResource> localizer, int itemId, string fallback) =>
        Translate(localizer, $"SeedMenuItem_{itemId}", fallback);

    public static string MenuItemDetail(IStringLocalizer<SharedResource> localizer, int itemId, string fallback) =>
        Translate(localizer, $"SeedMenuItemDetail_{itemId}", fallback);

    public static string Topping(IStringLocalizer<SharedResource> localizer, int toppingId, string fallback) =>
        Translate(localizer, $"SeedTopping_{toppingId}", fallback);

    public static string ShipperAvailability(IStringLocalizer<SharedResource> localizer, ShipperAvailability state) =>
        Translate(localizer, $"ShipperAvail{state}", state.ToString());

    private static string Translate(IStringLocalizer<SharedResource> localizer, string key, string fallback)
    {
        var text = localizer[key];
        return text.ResourceNotFound ? fallback : text.Value;
    }
}