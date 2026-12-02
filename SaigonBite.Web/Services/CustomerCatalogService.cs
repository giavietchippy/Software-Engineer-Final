using Microsoft.EntityFrameworkCore;
using SaigonBite.Core;
using SaigonBite.Core.Pricing;
using SaigonBite.Web.Data;

namespace SaigonBite.Web.Services;

// FR-C1/C2: read-only catalog data for the customer UI. All thresholds come from Core constants;
// controllers and Razor views contain no business rules.
public sealed record HubStaffAccount(string DisplayName, string Identifier, string AvatarUrl);

public sealed record HubCustomerReview(int Rating, string Comment, DateTime CreatedAt, string AuthorName);
public sealed record HubReviewOrderOption(int OrderId, DateTime PlacedAt);
public sealed record HubMenuOrderChoice(int OrderId, DateTime PlacedAt, OrderStatus Status, bool AlreadyReviewed)
{
    public bool CanReview => Status == OrderStatus.Delivered && !AlreadyReviewed;
}

public sealed record HubCard(int Id, string Name, int Busy, int Capacity, decimal Load,
    bool IsBusy, bool IsQuiet, string Description = "", string Tagline = "", string PrimaryDistrict = "",
    decimal? AverageRating = null, int ReviewCount = 0, bool IsFavorite = false, bool IsNearby = false,
    int? RatingRank = null, IReadOnlyList<HubStaffAccount>? KitchenAccounts = null,
    IReadOnlyList<HubCustomerReview> RecentReviews = null!, string ImageUrl = "");

public sealed record MenuItemToppingView(int Id, string Name, decimal ExtraPrice);

public sealed record MenuItemView(
    int Id, string Name, string Category, decimal Price, string ImageUrl = "", int? StockQuantity = null,
    string Description = "", IReadOnlyList<MenuItemToppingView>? Toppings = null);

public sealed record MenuBrand(int Id, string Name, IReadOnlyList<MenuItemView> Items);

public sealed record DistrictOption(string Value, string LabelKey);

public interface IDistrictCatalog
{
    IReadOnlyList<DistrictOption> Districts { get; }
}

// A-06: this is only the dropdown source; DistanceService remains the single distance authority.
public sealed class DistrictCatalog : IDistrictCatalog
{
    public IReadOnlyList<DistrictOption> Districts => new[]
    {
        new DistrictOption("District 1", "District1"),
        new DistrictOption("District 2", "District2"),
        new DistrictOption("Binh Thanh", "BinhThanh"),
        new DistrictOption("Thu Duc", "ThuDuc"),
        new DistrictOption("District 7", "District7")
    };
}

/// <summary>
/// FR-C1/C2: hub cards (BR8/BR7 flags) and the hub's available, non-deleted menu (BR12/A-09).
/// </summary>
public sealed class CustomerCatalogService
{
    private readonly SaigonBiteDbContext _db;
    private readonly HubImageResolver _hubImages;
    private readonly MenuImageResolver _menuImages;

    public CustomerCatalogService(SaigonBiteDbContext db, HubImageResolver hubImages, MenuImageResolver menuImages)
    {
        _db = db;
        _hubImages = hubImages;
        _menuImages = menuImages;
    }

    public async Task<IReadOnlyList<HubCard>> GetHubCardsAsync(int? customerUserId = null, string? homeDistrict = null)
    {
        var hubs = await _db.Hubs.AsNoTracking()
            .Where(h => !h.IsDeleted).OrderBy(h => h.Id).ToListAsync();
        var busy = await _db.Orders.AsNoTracking()
            .Where(o => HubLoad.BusyStatuses.Contains(o.Status))
            .GroupBy(o => o.HubId)
            .Select(g => new { HubId = g.Key, Count = g.Count() })
            .ToListAsync();

        var ratings = await _db.HubReviews.AsNoTracking()
            .GroupBy(r => r.HubId)
            .Select(g => new { HubId = g.Key, Avg = g.Average(x => (double)x.Rating), Count = g.Count() })
            .ToListAsync();
        var ratingMap = ratings.ToDictionary(r => r.HubId, r => ((decimal)r.Avg, r.Count));

        var favorites = customerUserId is null
            ? new HashSet<int>()
            : (await _db.HubFavorites.AsNoTracking().Where(f => f.UserId == customerUserId).Select(f => f.HubId).ToListAsync()).ToHashSet();

        var kitchenStaff = await _db.Users.AsNoTracking()
            .Where(u => u.Role == Role.KitchenStaff && u.IsActive && u.HubId != null)
            .Select(u => new { HubId = u.HubId!.Value, u.DisplayName, u.Identifier, u.AvatarUrl })
            .ToListAsync();
        var staffByHub = kitchenStaff
            .GroupBy(s => s.HubId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<HubStaffAccount>)g.Select(s => new HubStaffAccount(
                    string.IsNullOrWhiteSpace(s.DisplayName) ? s.Identifier : s.DisplayName.Trim(),
                    s.Identifier,
                    s.AvatarUrl ?? string.Empty)).ToList());

        var hubIds = hubs.Select(h => h.Id).ToList();
        var reviewRows = await _db.HubReviews.AsNoTracking()
            .Where(r => hubIds.Contains(r.HubId))
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.HubId,
                r.Rating,
                r.Comment,
                r.CreatedAt,
                r.User.DisplayName,
                r.User.Identifier
            })
            .ToListAsync();
        var reviewsByHub = reviewRows
            .GroupBy(r => r.HubId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<HubCustomerReview>)g.Take(3).Select(r => new HubCustomerReview(
                    r.Rating,
                    r.Comment ?? string.Empty,
                    r.CreatedAt,
                    CustomerReviewAuthorName(r.DisplayName, r.Identifier))).ToList());

        var district = (homeDistrict ?? string.Empty).Trim();
        var cards = hubs.Select(h =>
        {
            var count = busy.FirstOrDefault(b => b.HubId == h.Id)?.Count ?? 0;
            var load = HubLoad.Compute(count, h.Capacity);
            ratingMap.TryGetValue(h.Id, out var rating);
            var isNearby = district.Length > 0 &&
                           !string.IsNullOrWhiteSpace(h.PrimaryDistrict) &&
                           string.Equals(h.PrimaryDistrict, district, StringComparison.OrdinalIgnoreCase);
            staffByHub.TryGetValue(h.Id, out var accounts);
            return new HubCard(h.Id, h.Name, count, h.Capacity, load,
                load >= PricingService.HubProtectionAtOrAbove,
                load < PricingService.QuietKitchenBelow,
                h.Description, h.Tagline, h.PrimaryDistrict ?? string.Empty,
                rating.Item1 > 0 ? rating.Item1 : null,
                rating.Count,
                favorites.Contains(h.Id),
                isNearby,
                null,
                accounts ?? Array.Empty<HubStaffAccount>(),
                reviewsByHub.GetValueOrDefault(h.Id) ?? Array.Empty<HubCustomerReview>(),
                _hubImages.ResolveDisplayPath(h.Id, h.ImageUrl));
        }).ToList();

        var rankMap = cards.Where(c => c.AverageRating is not null)
            .OrderByDescending(c => c.AverageRating)
            .ThenByDescending(c => c.ReviewCount)
            .Select((c, i) => (c.Id, Rank: i + 1))
            .ToDictionary(x => x.Id, x => x.Rank);
        cards = cards.Select(c => c with { RatingRank = rankMap.GetValueOrDefault(c.Id) }).ToList();

        if (district.Length > 0)
            cards = cards.OrderByDescending(c => c.IsNearby)
                .ThenBy(c => c.RatingRank is null ? int.MaxValue : c.RatingRank.Value)
                .ThenBy(c => c.Id)
                .ToList();
        else
            cards = cards.OrderBy(c => c.RatingRank is null ? int.MaxValue : c.RatingRank.Value)
                .ThenBy(c => c.Id)
                .ToList();

        return cards;
    }

    internal static string CustomerReviewAuthorName(string displayName, string identifier)
    {
        if (!string.IsNullOrWhiteSpace(displayName)) return displayName.Trim();
        return "Customer";
    }

    public async Task<IReadOnlyList<MenuBrand>> GetMenuAsync(int hubId)
    {
        var stockMap = await _db.HubMenuStocks.AsNoTracking()
            .Where(s => s.HubId == hubId)
            .ToDictionaryAsync(s => s.MenuItemId, s => s.Quantity);

        var rows = await _db.Brands.AsNoTracking()
            .Where(b => !b.IsDeleted && b.HubBrands.Any(hb => hb.HubId == hubId && !hb.Hub.IsDeleted))
            .OrderBy(b => b.Name)
            .Select(b => new
            {
                b.Id,
                b.Name,
                Items = b.MenuItems
                    .Where(i => !i.IsDeleted && i.IsAvailable)
                    .OrderBy(i => i.Name)
                    .Select(i => new { i.Id, i.Name, i.Category, i.Price, i.ImageUrl, i.Description })
                    .ToList()
            })
            .ToListAsync();

        var itemIds = rows.SelectMany(b => b.Items).Select(i => i.Id).ToList();
        var toppingMap = await LoadToppingsAsync(itemIds);

        return rows.Select(b => new MenuBrand(b.Id, b.Name, b.Items.Select(i => new MenuItemView(
            i.Id, i.Name, i.Category, i.Price,
            _menuImages.ResolveDisplayPath(i.Id, i.Name, i.ImageUrl),
            stockMap.TryGetValue(i.Id, out var qty) ? qty : null,
            i.Description,
            toppingMap.GetValueOrDefault(i.Id) ?? Array.Empty<MenuItemToppingView>())).ToList())).ToList();
    }

    public async Task<Dictionary<int, MenuItemView>> GetItemsAsync(IEnumerable<int> ids)
    {
        var wanted = ids.Distinct().ToList();
        var items = await _db.MenuItems.AsNoTracking()
            .Where(i => wanted.Contains(i.Id))
            .Select(i => new { i.Id, i.Name, i.Category, i.Price, i.ImageUrl, i.Description })
            .ToListAsync();
        var toppingMap = await LoadToppingsAsync(wanted);
        return items.ToDictionary(
            i => i.Id,
            i => new MenuItemView(
                i.Id, i.Name, i.Category, i.Price,
                _menuImages.ResolveDisplayPath(i.Id, i.Name, i.ImageUrl),
                null,
                i.Description,
                toppingMap.GetValueOrDefault(i.Id) ?? Array.Empty<MenuItemToppingView>()));
    }

    public async Task<Dictionary<int, MenuItemTopping>> GetToppingEntitiesAsync(IEnumerable<int> toppingIds)
    {
        var ids = toppingIds.Where(id => id > 0).Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<int, MenuItemTopping>();
        return await _db.MenuItemToppings.AsNoTracking()
            .Where(t => ids.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id);
    }

    private async Task<Dictionary<int, IReadOnlyList<MenuItemToppingView>>> LoadToppingsAsync(IReadOnlyList<int> menuItemIds)
    {
        if (menuItemIds.Count == 0) return new Dictionary<int, IReadOnlyList<MenuItemToppingView>>();
        var rows = await _db.MenuItemToppings.AsNoTracking()
            .Where(t => menuItemIds.Contains(t.MenuItemId))
            .OrderBy(t => t.MenuItemId).ThenBy(t => t.SortOrder).ThenBy(t => t.Id)
            .ToListAsync();
        return rows
            .GroupBy(t => t.MenuItemId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<MenuItemToppingView>)g
                    .Select(t => new MenuItemToppingView(t.Id, t.Name, t.ExtraPrice)).ToList());
    }
}
