using Microsoft.EntityFrameworkCore;
using SaigonBite.Core;
using SaigonBite.Core.Pricing;
using SaigonBite.Web.Data;

namespace SaigonBite.Web.Services;

public sealed record HubEditInput(string Name, int Capacity, string Description, string Tagline, string PrimaryDistrict, bool AutoAcceptOrders);
public sealed record HubAdminDto(int Id, string Name, int Capacity, string Description, string Tagline, string PrimaryDistrict, bool AutoAcceptOrders, bool IsDeleted, string ImageUrl = "");
public sealed record HubKitchenProfileDto(int HubId, string Name, string ImageUrl);
public sealed record VoucherEditInput(string Code, VoucherType Type, decimal Value, decimal? MaxDiscount, decimal MinSubtotal, DateOnly ValidFrom, DateOnly ValidTo, bool IsActive);
public sealed record VoucherAdminDto(
    int Id, string Code, VoucherType Type, decimal Value, decimal? MaxDiscount, decimal MinSubtotal,
    DateOnly ValidFrom, DateOnly ValidTo, bool IsActive, bool IsDeleted);
public sealed record SupportDto(int Id, string Subject, string Body, string? AdminReply, bool IsClosed, DateTime CreatedAt, string UserIdentifier);
public sealed record StockRowDto(int MenuItemId, string Name, string Category, int Quantity, bool IsAvailable, string ImageUrl);
public sealed record MenuAdminRowDto(int Id, string Name, string Category, decimal Price, bool IsAvailable, string ImageUrl);
public sealed record HubBrandOptionDto(int BrandId, string BrandName);
public sealed record AddProductInput(int BrandId, string Name, string Category, decimal Price, int InitialQuantity);
public enum FriendLinkStatus { None, Friend, OutgoingPending, IncomingPending }

public sealed record FriendDto(int Id, string Identifier, string DisplayName, string AvatarUrl, bool IsAccepted);
public sealed record FriendRequestDto(int RequestId, int UserId, string Identifier, string DisplayName, string AvatarUrl, DateTime CreatedAt);
public sealed record PersonDto(
    int Id, string Identifier, string DisplayName, string AvatarUrl, string HomeDistrict, Role Role,
    bool IsFriend, bool IsNearby, FriendLinkStatus LinkStatus, int? PendingRequestId);
public sealed record RecentChatDto(int Id, string Identifier, string DisplayName, string AvatarUrl, string Preview, DateTime LastAt);
public sealed record PeoplePageDto(
    IReadOnlyList<PersonDto> Suggested,
    IReadOnlyList<PersonDto> Directory,
    IReadOnlyList<FriendDto> Friends,
    IReadOnlyList<FriendRequestDto> IncomingRequests,
    IReadOnlyList<FriendRequestDto> OutgoingRequests,
    IReadOnlyList<RecentChatDto> RecentChats);
public sealed record ChatDto(int Id, int FromUserId, int ToUserId, string Body, string? AttachmentUrl, DateTime SentAt, bool IsMine);

public sealed class HubManagementService
{
    private readonly SaigonBiteDbContext _db;
    private readonly IDistrictCatalog _districts;

    public HubManagementService(SaigonBiteDbContext db, IDistrictCatalog districts)
    {
        _db = db;
        _districts = districts;
    }

    public async Task<IReadOnlyList<HubAdminDto>> ListAsync() =>
        await _db.Hubs.IgnoreQueryFilters().AsNoTracking().OrderBy(h => h.Id)
            .Select(h => new HubAdminDto(h.Id, h.Name, h.Capacity, h.Description, h.Tagline, h.PrimaryDistrict, h.AutoAcceptOrders, h.IsDeleted, h.ImageUrl ?? string.Empty))
            .ToListAsync();

    public async Task<OperationResult> CreateAsync(HubEditInput input, int adminId)
    {
        if (!await IsAdmin(adminId)) return OperationResult.Fail("Admin only.");
        if (string.IsNullOrWhiteSpace(input.Name) || input.Capacity < 1)
            return OperationResult.Fail("Name and capacity are required.");
        var districtError = ValidateDistrict(input.PrimaryDistrict);
        if (districtError is not null) return OperationResult.Fail(districtError);

        var hub = new Hub
        {
            Name = input.Name.Trim(),
            Capacity = input.Capacity,
            Description = input.Description.Trim(),
            Tagline = input.Tagline.Trim(),
            PrimaryDistrict = input.PrimaryDistrict.Trim(),
            AutoAcceptOrders = input.AutoAcceptOrders
        };
        _db.Hubs.Add(hub);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(int hubId, HubEditInput input, int adminId)
    {
        if (!await IsAdmin(adminId)) return OperationResult.Fail("Admin only.");
        var hub = await _db.Hubs.IgnoreQueryFilters().SingleOrDefaultAsync(h => h.Id == hubId);
        if (hub is null) return OperationResult.Fail("Hub not found.");
        var districtError = ValidateDistrict(input.PrimaryDistrict);
        if (districtError is not null) return OperationResult.Fail(districtError);
        hub.Name = input.Name.Trim();
        hub.Capacity = Math.Max(1, input.Capacity);
        hub.Description = input.Description.Trim();
        hub.Tagline = input.Tagline.Trim();
        hub.PrimaryDistrict = input.PrimaryDistrict.Trim();
        hub.AutoAcceptOrders = input.AutoAcceptOrders;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> SetHubImageAsync(int hubId, string publicPath, int adminId)
    {
        if (!await IsAdmin(adminId)) return OperationResult.Fail("Admin only.");
        var hub = await _db.Hubs.IgnoreQueryFilters().SingleOrDefaultAsync(h => h.Id == hubId);
        if (hub is null) return OperationResult.Fail("Hub not found.");
        hub.ImageUrl = publicPath;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> SoftDeleteAsync(int hubId, int adminId)
    {
        if (!await IsAdmin(adminId)) return OperationResult.Fail("Admin only.");
        var hub = await _db.Hubs.SingleOrDefaultAsync(h => h.Id == hubId);
        if (hub is null) return OperationResult.Fail("Hub not found.");
        hub.IsDeleted = true;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    private string? ValidateDistrict(string? district)
    {
        var d = (district ?? string.Empty).Trim();
        if (d.Length == 0) return "Primary district is required.";
        if (_districts.Districts.All(x => !string.Equals(x.Value, d, StringComparison.OrdinalIgnoreCase)))
            return "Pick a district from the list.";
        return null;
    }

    private Task<bool> IsAdmin(int id) =>
        _db.Users.AsNoTracking().AnyAsync(u => u.Id == id && u.Role == Role.Admin && u.IsActive);
}

public sealed class VoucherManagementService
{
    private readonly SaigonBiteDbContext _db;

    public VoucherManagementService(SaigonBiteDbContext db) => _db = db;

    public async Task<IReadOnlyList<VoucherAdminDto>> ListAsync() =>
        await _db.Vouchers.IgnoreQueryFilters().AsNoTracking().OrderBy(v => v.Code)
            .Select(v => new VoucherAdminDto(
                v.Id, v.Code, v.Type, v.Value, v.MaxDiscount, v.MinSubtotal,
                v.ValidFrom, v.ValidTo, v.IsActive, v.IsDeleted))
            .ToListAsync();

    public async Task<OperationResult> CreateAsync(VoucherEditInput input, int adminId)
    {
        if (!await IsAdmin(adminId)) return OperationResult.Fail("Admin only.");
        var code = input.Code.Trim().ToUpperInvariant();
        if (code.Length == 0) return OperationResult.Fail("Code is required.");
        if (await _db.Vouchers.IgnoreQueryFilters().AnyAsync(v => v.Code == code))
            return OperationResult.Fail("Code already exists.");

        _db.Vouchers.Add(new Voucher
        {
            Code = code,
            Type = input.Type,
            Value = input.Value,
            MaxDiscount = input.MaxDiscount,
            MinSubtotal = input.MinSubtotal,
            ValidFrom = input.ValidFrom,
            ValidTo = input.ValidTo,
            IsActive = input.IsActive
        });
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(int id, VoucherEditInput input, int adminId)
    {
        if (!await IsAdmin(adminId)) return OperationResult.Fail("Admin only.");
        var voucher = await _db.Vouchers.IgnoreQueryFilters().SingleOrDefaultAsync(v => v.Id == id);
        if (voucher is null) return OperationResult.Fail("Voucher not found.");
        voucher.Type = input.Type;
        voucher.Value = input.Value;
        voucher.MaxDiscount = input.MaxDiscount;
        voucher.MinSubtotal = input.MinSubtotal;
        voucher.ValidFrom = input.ValidFrom;
        voucher.ValidTo = input.ValidTo;
        voucher.IsActive = input.IsActive;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeactivateAsync(int id, int adminId)
    {
        if (!await IsAdmin(adminId)) return OperationResult.Fail("Admin only.");
        var voucher = await _db.Vouchers.SingleOrDefaultAsync(v => v.Id == id);
        if (voucher is null) return OperationResult.Fail("Voucher not found.");
        voucher.IsActive = false;
        voucher.IsDeleted = true;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    private Task<bool> IsAdmin(int id) =>
        _db.Users.AsNoTracking().AnyAsync(u => u.Id == id && u.Role == Role.Admin && u.IsActive);
}

public sealed class KitchenHubService
{
    private readonly SaigonBiteDbContext _db;

    public KitchenHubService(SaigonBiteDbContext db) => _db = db;

    public async Task<HubKitchenProfileDto?> GetHubProfileAsync(int userId)
    {
        var hubId = await KitchenHubId(userId);
        if (hubId is null) return null;
        var hub = await _db.Hubs.AsNoTracking().SingleAsync(h => h.Id == hubId);
        return new HubKitchenProfileDto(hub.Id, hub.Name, hub.ImageUrl ?? string.Empty);
    }

    public async Task<OperationResult> SetHubImageAsync(int userId, string publicPath)
    {
        var hubId = await KitchenHubId(userId);
        if (hubId is null) return OperationResult.Fail("Kitchen staff only.");
        var hub = await _db.Hubs.SingleAsync(h => h.Id == hubId);
        hub.ImageUrl = publicPath;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<bool?> GetAutoAcceptAsync(int userId)
    {
        var hubId = await KitchenHubId(userId);
        if (hubId is null) return null;
        return await _db.Hubs.AsNoTracking().Where(h => h.Id == hubId).Select(h => h.AutoAcceptOrders).SingleAsync();
    }

    public async Task<OperationResult> SetAutoAcceptAsync(int userId, bool enabled)
    {
        var hubId = await KitchenHubId(userId);
        if (hubId is null) return OperationResult.Fail("No hub.");
        var hub = await _db.Hubs.SingleAsync(h => h.Id == hubId);
        hub.AutoAcceptOrders = enabled;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<IReadOnlyList<VoucherAdminDto>> ListActiveVouchersAsync()
    {
        var rows = await _db.Vouchers.AsNoTracking()
            .Where(v => v.IsActive && !v.IsDeleted)
            .OrderBy(v => v.Code)
            .Select(v => new VoucherAdminDto(
                v.Id, v.Code, v.Type, v.Value, v.MaxDiscount, v.MinSubtotal,
                v.ValidFrom, v.ValidTo, v.IsActive, v.IsDeleted))
            .ToListAsync();
        return rows;
    }

    public async Task<IReadOnlyList<StockRowDto>> GetStockAsync(int hubId) =>
        await (from s in _db.HubMenuStocks.AsNoTracking()
               join m in _db.MenuItems.IgnoreQueryFilters().AsNoTracking() on s.MenuItemId equals m.Id
               where s.HubId == hubId
               orderby m.Name
               select new StockRowDto(s.MenuItemId, m.Name, m.Category, s.Quantity, m.IsAvailable && !m.IsDeleted, m.ImageUrl ?? string.Empty))
            .ToListAsync();

    public async Task<IReadOnlyList<MenuAdminRowDto>> GetMenuForHubAsync(int hubId)
    {
        var brandIds = await _db.HubBrands.AsNoTracking().Where(h => h.HubId == hubId).Select(h => h.BrandId).ToListAsync();
        return await _db.MenuItems.IgnoreQueryFilters().AsNoTracking()
            .Where(m => brandIds.Contains(m.BrandId) && !m.IsDeleted)
            .OrderBy(m => m.Name)
            .Select(m => new MenuAdminRowDto(m.Id, m.Name, m.Category, m.Price, m.IsAvailable, m.ImageUrl ?? string.Empty))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<HubBrandOptionDto>> GetHubBrandsAsync(int hubId) =>
        await (from hb in _db.HubBrands.AsNoTracking()
               join b in _db.Brands.AsNoTracking() on hb.BrandId equals b.Id
               where hb.HubId == hubId && !b.IsDeleted
               orderby b.Name
               select new HubBrandOptionDto(b.Id, b.Name)).ToListAsync();

    public async Task<(OperationResult Result, int? MenuItemId)> AddProductAsync(int userId, AddProductInput input)
    {
        var hubId = await KitchenHubId(userId);
        if (hubId is null) return (OperationResult.Fail("Kitchen staff only."), null);
        var name = (input.Name ?? string.Empty).Trim();
        if (name.Length < 2) return (OperationResult.Fail("Product name is required."), null);
        var category = (input.Category ?? string.Empty).Trim();
        if (category.Length < 2) return (OperationResult.Fail("Category is required."), null);
        if (input.Price < 1000) return (OperationResult.Fail("Price must be at least 1,000₫."), null);
        if (input.InitialQuantity < 0 || input.InitialQuantity > 9999)
            return (OperationResult.Fail("Invalid starting quantity."), null);

        var linked = await _db.HubBrands.AsNoTracking()
            .AnyAsync(h => h.HubId == hubId && h.BrandId == input.BrandId);
        if (!linked) return (OperationResult.Fail("Brand is not linked to your hub."), null);

        var item = new MenuItem
        {
            BrandId = input.BrandId,
            Name = name,
            Category = category,
            Price = input.Price,
            IsAvailable = true,
            IsDeleted = false
        };
        _db.MenuItems.Add(item);
        await _db.SaveChangesAsync();

        _db.HubMenuStocks.Add(new HubMenuStock
        {
            HubId = hubId.Value,
            MenuItemId = item.Id,
            Quantity = input.InitialQuantity
        });
        await _db.SaveChangesAsync();
        return (OperationResult.Ok(), item.Id);
    }

    public async Task<OperationResult> SetProductImageAsync(int userId, int menuItemId, string publicPath)
    {
        var hubId = await KitchenHubId(userId);
        if (hubId is null) return OperationResult.Fail("Kitchen staff only.");
        var brandIds = await _db.HubBrands.AsNoTracking().Where(h => h.HubId == hubId).Select(h => h.BrandId).ToListAsync();
        var item = await _db.MenuItems.IgnoreQueryFilters().SingleOrDefaultAsync(m => m.Id == menuItemId && brandIds.Contains(m.BrandId));
        if (item is null) return OperationResult.Fail("Item not in your hub.");
        item.ImageUrl = publicPath;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateStockAsync(int userId, int menuItemId, int quantity)
    {
        var hubId = await KitchenHubId(userId);
        if (hubId is null) return OperationResult.Fail("Kitchen staff only.");
        if (quantity < 0 || quantity > 9999) return OperationResult.Fail("Invalid quantity.");

        var row = await _db.HubMenuStocks.SingleOrDefaultAsync(s => s.HubId == hubId && s.MenuItemId == menuItemId);
        if (row is null)
        {
            _db.HubMenuStocks.Add(new HubMenuStock { HubId = hubId.Value, MenuItemId = menuItemId, Quantity = quantity });
        }
        else
        {
            row.Quantity = quantity;
        }

        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> SetMenuAvailableAsync(int userId, int menuItemId, bool available)
    {
        var hubId = await KitchenHubId(userId);
        if (hubId is null) return OperationResult.Fail("Kitchen staff only.");
        var brandIds = await _db.HubBrands.AsNoTracking().Where(h => h.HubId == hubId).Select(h => h.BrandId).ToListAsync();
        var item = await _db.MenuItems.IgnoreQueryFilters().SingleOrDefaultAsync(m => m.Id == menuItemId && brandIds.Contains(m.BrandId));
        if (item is null) return OperationResult.Fail("Item not in your hub.");
        item.IsAvailable = available;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> AddVoucherHintAsync(int userId, int voucherId, string hint)
    {
        var hubId = await KitchenHubId(userId);
        if (hubId is null) return OperationResult.Fail("Kitchen staff only.");
        if (!await _db.Vouchers.AsNoTracking().AnyAsync(v => v.Id == voucherId && !v.IsDeleted))
            return OperationResult.Fail("Voucher not found.");
        _db.HubVoucherHints.Add(new HubVoucherHint { HubId = hubId.Value, VoucherId = voucherId, HintText = hint.Trim() });
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<string?> CheckStockForLinesAsync(int hubId, IReadOnlyList<(int MenuItemId, int Quantity)> lines)
    {
        var stocks = await _db.HubMenuStocks.AsNoTracking()
            .Where(s => s.HubId == hubId && lines.Select(l => l.MenuItemId).Contains(s.MenuItemId))
            .ToDictionaryAsync(s => s.MenuItemId, s => s.Quantity);
        if (stocks.Count == 0) return null;
        foreach (var (menuItemId, qty) in lines)
        {
            if (!stocks.TryGetValue(menuItemId, out var onHand)) continue;
            if (qty > onHand)
                return "One or more items do not have enough stock at this kitchen.";
        }

        return null;
    }

    public async Task DeductStockAsync(int hubId, IReadOnlyList<(int MenuItemId, int Quantity)> lines)
    {
        foreach (var (menuItemId, qty) in lines)
        {
            var row = await _db.HubMenuStocks.SingleOrDefaultAsync(s => s.HubId == hubId && s.MenuItemId == menuItemId);
            if (row is null) continue;
            row.Quantity = Math.Max(0, row.Quantity - qty);
        }

        await _db.SaveChangesAsync();
    }

    private async Task<int?> KitchenHubId(int userId)
    {
        var user = await _db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId && u.IsActive && u.Role == Role.KitchenStaff);
        return user?.HubId;
    }
}

/// <summary>After placement, auto-confirm or auto-cancel based on hub settings and stock.</summary>
public sealed class HubOrderAutomationService
{
    private readonly SaigonBiteDbContext _db;
    private readonly KitchenHubService _kitchen;
    private readonly OrderStatusService _status;

    public HubOrderAutomationService(SaigonBiteDbContext db, KitchenHubService kitchen, OrderStatusService status)
    {
        _db = db;
        _kitchen = kitchen;
        _status = status;
    }

    public async Task TryAutoAcceptAsync(int orderId)
    {
        var order = await _db.Orders.AsNoTracking().Include(o => o.Lines).Include(o => o.Hub).SingleOrDefaultAsync(o => o.Id == orderId);
        if (order is null || order.Status != OrderStatus.Placed || !order.Hub.AutoAcceptOrders) return;

        var lines = order.Lines.Select(l => (l.MenuItemId, l.Quantity)).ToList();
        var stockError = await _kitchen.CheckStockForLinesAsync(order.HubId, lines);
        var actor = await _db.Users.AsNoTracking()
            .Where(u => u.HubId == order.HubId && u.Role == Role.KitchenStaff && u.IsActive)
            .OrderBy(u => u.Id)
            .Select(u => u.Id)
            .FirstOrDefaultAsync();
        if (actor == 0) return;

        if (stockError is not null)
        {
            await _status.CancelAsync(orderId, actor, stockError);
            return;
        }

        await _kitchen.DeductStockAsync(order.HubId, lines);
        await _status.ChangeStatusAsync(orderId, OrderStatus.Confirmed, actor);
    }
}

public sealed class CustomerEngagementService
{
    private readonly SaigonBiteDbContext _db;
    private readonly IClock _clock;
    private readonly MenuImageResolver _menuImages;

    public CustomerEngagementService(SaigonBiteDbContext db, IClock clock, MenuImageResolver menuImages)
    {
        _db = db;
        _clock = clock;
        _menuImages = menuImages;
    }

    public async Task ToggleFavoriteAsync(int userId, int hubId)
    {
        var existing = await _db.HubFavorites.SingleOrDefaultAsync(f => f.UserId == userId && f.HubId == hubId);
        if (existing is null)
        {
            _db.HubFavorites.Add(new HubFavorite
            {
                UserId = userId,
                HubId = hubId,
                CreatedAt = VietnamTime.FromUtc(_clock.UtcNow)
            });
        }
        else
        {
            _db.HubFavorites.Remove(existing);
        }

        await _db.SaveChangesAsync();
    }

    public async Task<HashSet<int>> GetFavoriteHubIdsAsync(int userId) =>
        (await _db.HubFavorites.AsNoTracking().Where(f => f.UserId == userId).Select(f => f.HubId).ToListAsync()).ToHashSet();

    public async Task<Dictionary<int, (decimal Avg, int Count)>> GetHubRatingsAsync()
    {
        var rows = await _db.HubReviews.AsNoTracking()
            .GroupBy(r => r.HubId)
            .Select(g => new { HubId = g.Key, Avg = g.Average(x => (double)x.Rating), Count = g.Count() })
            .ToListAsync();
        return rows.ToDictionary(r => r.HubId, r => ((decimal)r.Avg, r.Count));
    }

    public async Task<IReadOnlyList<string>> GetVoucherHintsAsync(int hubId) =>
        await (from h in _db.HubVoucherHints.AsNoTracking()
               join v in _db.Vouchers.AsNoTracking() on h.VoucherId equals v.Id
               where h.HubId == hubId && v.IsActive && !v.IsDeleted
               select h.HintText.Length > 0 ? h.HintText : v.Code).ToListAsync();

    public async Task<IReadOnlyList<MenuItemView>> GetSuggestedItemsAsync(int userId, int hubId)
    {
        var brandIds = await _db.HubBrands.AsNoTracking().Where(h => h.HubId == hubId).Select(h => h.BrandId).ToListAsync();
        var pastIds = await _db.OrderLines.AsNoTracking()
            .Where(l => l.Order.CustomerId == userId && l.Order.HubId == hubId)
            .GroupBy(l => l.MenuItemId)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .Take(4)
            .ToListAsync();
        if (pastIds.Count == 0) return Array.Empty<MenuItemView>();

        var rows = await _db.MenuItems.AsNoTracking()
            .Where(m => pastIds.Contains(m.Id) && brandIds.Contains(m.BrandId) && m.IsAvailable)
            .Select(m => new { m.Id, m.Name, m.Category, m.Price, m.ImageUrl })
            .ToListAsync();
        return rows.Select(m => new MenuItemView(
            m.Id, m.Name, m.Category, m.Price,
            _menuImages.ResolveDisplayPath(m.Id, m.Name, m.ImageUrl),
            null)).ToList();
    }

    public async Task<OperationResult> SubmitReviewAsync(int userId, int orderId, int rating, string comment)
    {
        if (rating is < 1 or > 5) return OperationResult.Fail("Rating must be 1–5.");
        var order = await _db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == orderId);
        if (order is null || order.CustomerId != userId)
            return OperationResult.Fail("Order not found.");
        if (order.Status != OrderStatus.Delivered)
            return OperationResult.Fail("Reviews are allowed after delivery.");
        if (await _db.HubReviews.AnyAsync(r => r.OrderId == orderId))
            return OperationResult.Fail("This order was already reviewed.");

        _db.HubReviews.Add(new HubReview
        {
            UserId = userId,
            HubId = order.HubId,
            OrderId = orderId,
            Rating = rating,
            Comment = (comment ?? string.Empty).Trim(),
            CreatedAt = VietnamTime.FromUtc(_clock.UtcNow)
        });
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public Task<bool> HasReviewedOrderAsync(int orderId) =>
        _db.HubReviews.AsNoTracking().AnyAsync(r => r.OrderId == orderId);

    public async Task<IReadOnlyList<HubReviewOrderOption>> GetPendingHubReviewOrdersAsync(int userId, int hubId)
    {
        var delivered = await _db.Orders.IgnoreQueryFilters().AsNoTracking()
            .Where(o => o.CustomerId == userId && o.HubId == hubId && o.Status == OrderStatus.Delivered)
            .OrderByDescending(o => o.PlacedAt)
            .Select(o => new { o.Id, o.PlacedAt })
            .Take(20)
            .ToListAsync();
        if (delivered.Count == 0)
            return Array.Empty<HubReviewOrderOption>();

        var ids = delivered.Select(d => d.Id).ToList();
        var reviewedIds = await _db.HubReviews.AsNoTracking()
            .Where(r => ids.Contains(r.OrderId))
            .Select(r => r.OrderId)
            .ToListAsync();
        var reviewed = reviewedIds.ToHashSet();
        return delivered
            .Where(d => !reviewed.Contains(d.Id))
            .Select(d => new HubReviewOrderOption(d.Id, d.PlacedAt))
            .ToList();
    }

  public async Task<IReadOnlyList<HubMenuOrderChoice>> GetHubMenuOrderChoicesAsync(int userId, int hubId)
    {
        var orders = await _db.Orders.IgnoreQueryFilters().AsNoTracking()
            .Where(o => o.CustomerId == userId && o.HubId == hubId)
            .OrderByDescending(o => o.PlacedAt)
            .Select(o => new { o.Id, o.PlacedAt, o.Status })
            .Take(15)
            .ToListAsync();
        if (orders.Count == 0)
            return Array.Empty<HubMenuOrderChoice>();

        var ids = orders.Select(o => o.Id).ToList();
        var reviewedIds = await _db.HubReviews.AsNoTracking()
            .Where(r => ids.Contains(r.OrderId))
            .Select(r => r.OrderId)
            .ToListAsync();
        var reviewed = reviewedIds.ToHashSet();
        return orders
            .Select(o => new HubMenuOrderChoice(o.Id, o.PlacedAt, o.Status, reviewed.Contains(o.Id)))
            .ToList();
    }

    public async Task<OperationResult> SetShipperTipAsync(int userId, int orderId, decimal tip)
    {
        if (tip < 0) return OperationResult.Fail("Tip cannot be negative.");
        var order = await _db.Orders.SingleOrDefaultAsync(o => o.Id == orderId);
        if (order is null || order.CustomerId != userId)
            return OperationResult.Fail("Order not found.");
        if (order.Status != OrderStatus.Delivered)
            return OperationResult.Fail("Tips are set after delivery.");
        if (order.AssignedShipperId is null)
            return OperationResult.Fail("No shipper on this order.");
        order.ShipperTip = Math.Round(tip, 0);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public Task<bool> HasReviewedShipperAsync(int orderId) =>
        _db.ShipperReviews.AsNoTracking().AnyAsync(r => r.OrderId == orderId);

    public async Task<OperationResult> SubmitShipperReviewAsync(int userId, int orderId, int rating, string comment)
    {
        if (rating is < 1 or > 5) return OperationResult.Fail("Rating must be 1–5.");
        var order = await _db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == orderId);
        if (order is null || order.CustomerId != userId)
            return OperationResult.Fail("Order not found.");
        if (order.Status != OrderStatus.Delivered)
            return OperationResult.Fail("Reviews are allowed after delivery.");
        if (order.AssignedShipperId is null)
            return OperationResult.Fail("No shipper on this order.");
        if (await _db.ShipperReviews.AnyAsync(r => r.OrderId == orderId))
            return OperationResult.Fail("This order was already reviewed.");

        _db.ShipperReviews.Add(new ShipperReview
        {
            UserId = userId,
            ShipperId = order.AssignedShipperId.Value,
            OrderId = orderId,
            Rating = rating,
            Comment = (comment ?? string.Empty).Trim(),
            CreatedAt = VietnamTime.FromUtc(_clock.UtcNow)
        });
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<IReadOnlyList<HubCustomerReview>> GetHubReviewsAsync(int hubId, int take = 50)
    {
        var rows = await _db.HubReviews.AsNoTracking()
            .Where(r => r.HubId == hubId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(take)
            .Select(r => new
            {
                r.Rating,
                r.Comment,
                r.CreatedAt,
                r.User.DisplayName,
                r.User.Identifier
            })
            .ToListAsync();
        return rows.Select(r => new HubCustomerReview(
            r.Rating,
            r.Comment ?? string.Empty,
            r.CreatedAt,
            CustomerCatalogService.CustomerReviewAuthorName(r.DisplayName, r.Identifier))).ToList();
    }

    public async Task<IReadOnlyList<ShipperOptionDto>> GetShipperChoicesAsync()
    {
        var rows = await _db.Users.AsNoTracking()
            .Where(u => u.Role == Role.Shipper && u.IsActive && u.ShipperAvailability != ShipperAvailability.Offline)
            .OrderBy(u => u.Identifier)
            .Select(u => new { u.Id, u.Identifier, u.ShipperAvailability })
            .ToListAsync();
        return rows.Select(u => new ShipperOptionDto(u.Id, u.Identifier, 0, u.ShipperAvailability)).ToList();
    }
}

public sealed class SupportService
{
    private readonly SaigonBiteDbContext _db;
    private readonly IClock _clock;
    private readonly Microsoft.AspNetCore.Identity.PasswordHasher<Data.User> _hasher;

    public SupportService(SaigonBiteDbContext db, IClock clock, Microsoft.AspNetCore.Identity.PasswordHasher<Data.User> hasher)
    {
        _db = db;
        _clock = clock;
        _hasher = hasher;
    }

    public async Task<OperationResult> SubmitAsync(int userId, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(body))
            return OperationResult.Fail("Subject and message are required.");
        _db.SupportRequests.Add(new SupportRequest
        {
            UserId = userId,
            ContactIdentifier = string.Empty,
            Subject = subject.Trim(),
            Body = body.Trim(),
            CreatedAt = VietnamTime.FromUtc(_clock.UtcNow)
        });
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<IReadOnlyList<SupportDto>> ListForUserAsync(int userId) =>
        await _db.SupportRequests.AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .Take(30)
            .Select(s => new SupportDto(s.Id, s.Subject, s.Body, s.AdminReply, s.IsClosed, s.CreatedAt, string.Empty))
            .ToListAsync();

    public async Task<(OperationResult Result, IReadOnlyList<SupportDto> Items)> InboxForSuspendedAsync(
        string? identifier, string? password)
    {
        var (user, error) = await ResolveSuspendedUserAsync(identifier, password);
        if (user is null)
            return (OperationResult.Fail(error!), Array.Empty<SupportDto>());
        var list = await ListForUserAsync(user.Id);
        return (OperationResult.Ok(), list);
    }

    /// <summary>Deactivated (suspended) users who cannot sign in can still open the public Help page.</summary>
    public async Task<OperationResult> SubmitFromSuspendedAccountAsync(
        string? identifier, string? password, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(body))
            return OperationResult.Fail("Subject and message are required.");
        var (user, error) = await ResolveSuspendedUserAsync(identifier, password);
        if (user is null)
            return OperationResult.Fail(error!);

        return await SubmitAsync(user.Id, subject, body);
    }

    public async Task<OperationResult> SubmitGuestStaffRequestAsync(
        string? contactIdentifier, string staffRole, string? hubName, string message)
    {
        var contact = AccountValidation.Normalize(contactIdentifier);
        if (string.IsNullOrWhiteSpace(contact) || contact.Length < 3)
            return OperationResult.Fail("Enter a phone, e-mail, or preferred login ID for the admin to reach you.");
        if (string.IsNullOrWhiteSpace(message) || message.Trim().Length < 10)
            return OperationResult.Fail("Please describe your request (at least 10 characters).");

        var roleLabel = staffRole switch
        {
            nameof(Role.KitchenStaff) => "Kitchen (hub) staff",
            nameof(Role.Shipper) => "Shipper",
            _ => null
        };
        if (roleLabel is null)
            return OperationResult.Fail("Choose kitchen staff or shipper.");

        var subject = $"Staff account request: {roleLabel}";
        var body = message.Trim();
        if (staffRole == nameof(Role.KitchenStaff) && !string.IsNullOrWhiteSpace(hubName))
            body = $"Preferred hub: {hubName.Trim()}\n\n{body}";

        _db.SupportRequests.Add(new SupportRequest
        {
            UserId = null,
            ContactIdentifier = contact,
            Subject = subject,
            Body = body,
            CreatedAt = VietnamTime.FromUtc(_clock.UtcNow)
        });
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<IReadOnlyList<SupportDto>> ListForAdminAsync() =>
        await (from s in _db.SupportRequests.AsNoTracking()
               join u in _db.Users.IgnoreQueryFilters().AsNoTracking() on s.UserId equals u.Id into users
               from u in users.DefaultIfEmpty()
               orderby s.CreatedAt descending
               select new SupportDto(
                   s.Id, s.Subject, s.Body, s.AdminReply, s.IsClosed, s.CreatedAt,
                   u != null ? u.Identifier : s.ContactIdentifier))
            .Take(100)
            .ToListAsync();

    public async Task<OperationResult> ReplyAsync(int id, string reply, int adminId)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == adminId && u.Role == Role.Admin && u.IsActive))
            return OperationResult.Fail("Admin only.");
        var row = await _db.SupportRequests.SingleOrDefaultAsync(s => s.Id == id);
        if (row is null) return OperationResult.Fail("Request not found.");
        row.AdminReply = reply.Trim();
        row.RepliedAt = VietnamTime.FromUtc(_clock.UtcNow);
        row.IsClosed = true;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    private async Task<(User? User, string? Error)> ResolveSuspendedUserAsync(string? identifier, string? password)
    {
        var normalized = AccountValidation.Normalize(identifier);
        var user = await _db.Users.IgnoreQueryFilters().AsNoTracking()
            .SingleOrDefaultAsync(u => u.Identifier == normalized);
        if (user is null || user.IsDeleted)
            return (null, "Account not found.");
        if (user.IsActive)
            return (null, "This account can sign in. Log in and use Help from the footer.");
        if (string.IsNullOrEmpty(password))
            return (null, "Incorrect password.");
        if (string.IsNullOrWhiteSpace(user.PasswordHash) || user.PasswordHash == SeedCredential.PendingHash)
            return (null, "Incorrect password.");

        var check = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (check is not (Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success
            or Microsoft.AspNetCore.Identity.PasswordVerificationResult.SuccessRehashNeeded))
            return (null, "Incorrect password.");

        return (user, null);
    }
}

public sealed class SocialService
{
    private readonly SaigonBiteDbContext _db;
    private readonly IClock _clock;

    public SocialService(SaigonBiteDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<OperationResult> AddFriendAsync(int userId, string friendIdentifier)
    {
        var norm = AccountValidation.Normalize(friendIdentifier);
        var friend = await _db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Identifier == norm && u.IsActive);
        if (friend is null) return OperationResult.Fail("User not found.");
        if (friend.Id == userId) return OperationResult.Fail("Cannot friend yourself.");
        if (friend.Role == Role.Admin) return OperationResult.Fail("Cannot add admin accounts.");
        return await CreateOrAcceptFriendRequestAsync(userId, friend.Id);
    }

    public async Task<OperationResult> AcceptFriendRequestAsync(int userId, int requestId)
    {
        var row = await _db.UserFriends.SingleOrDefaultAsync(f => f.Id == requestId);
        if (row is null) return OperationResult.Fail("Request not found.");
        if (row.FriendUserId != userId)
            return OperationResult.Fail("You can only accept requests sent to you.");
        if (row.IsAccepted) return OperationResult.Ok();

        row.IsAccepted = true;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeclineFriendRequestAsync(int userId, int requestId)
    {
        var row = await _db.UserFriends.SingleOrDefaultAsync(f => f.Id == requestId);
        if (row is null) return OperationResult.Fail("Request not found.");
        if (row.FriendUserId != userId)
            return OperationResult.Fail("You can only decline requests sent to you.");
        if (row.IsAccepted) return OperationResult.Fail("Already friends.");

        _db.UserFriends.Remove(row);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> CancelFriendRequestAsync(int userId, int requestId)
    {
        var row = await _db.UserFriends.SingleOrDefaultAsync(f => f.Id == requestId);
        if (row is null) return OperationResult.Fail("Request not found.");
        if (row.UserId != userId)
            return OperationResult.Fail("You can only cancel requests you sent.");
        if (row.IsAccepted) return OperationResult.Fail("Already friends.");

        _db.UserFriends.Remove(row);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UnfriendAsync(int userId, int otherUserId)
    {
        if (otherUserId == userId) return OperationResult.Fail("Invalid user.");
        var row = await _db.UserFriends.SingleOrDefaultAsync(f => f.IsAccepted &&
            ((f.UserId == userId && f.FriendUserId == otherUserId) ||
             (f.UserId == otherUserId && f.FriendUserId == userId)));
        if (row is null) return OperationResult.Fail("You are not friends with this user.");

        _db.UserFriends.Remove(row);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    private async Task<OperationResult> CreateOrAcceptFriendRequestAsync(int userId, int friendUserId)
    {
        var outbound = await _db.UserFriends
            .SingleOrDefaultAsync(f => f.UserId == userId && f.FriendUserId == friendUserId);
        if (outbound is not null)
        {
            if (outbound.IsAccepted) return OperationResult.Fail("Friend link already exists.");
            return OperationResult.Fail("Friend request already sent.");
        }

        var inbound = await _db.UserFriends
            .SingleOrDefaultAsync(f => f.UserId == friendUserId && f.FriendUserId == userId);
        if (inbound is not null)
        {
            if (inbound.IsAccepted) return OperationResult.Fail("Friend link already exists.");
            inbound.IsAccepted = true;
            await _db.SaveChangesAsync();
            return OperationResult.Ok();
        }

        _db.UserFriends.Add(new UserFriend
        {
            UserId = userId,
            FriendUserId = friendUserId,
            IsAccepted = false,
            CreatedAt = VietnamTime.FromUtc(_clock.UtcNow)
        });
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<PeoplePageDto> GetPeoplePageAsync(int userId)
    {
        var me = await _db.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
        var links = await _db.UserFriends.AsNoTracking()
            .Where(f => f.UserId == userId || f.FriendUserId == userId)
            .ToListAsync();

        var linkByOther = new Dictionary<int, (FriendLinkStatus Status, int? RequestId)>();
        foreach (var f in links)
        {
            if (f.UserId == userId)
            {
                var status = f.IsAccepted ? FriendLinkStatus.Friend : FriendLinkStatus.OutgoingPending;
                linkByOther[f.FriendUserId] = (status, f.IsAccepted ? null : f.Id);
            }
            else
            {
                var status = f.IsAccepted ? FriendLinkStatus.Friend : FriendLinkStatus.IncomingPending;
                linkByOther[f.UserId] = (status, f.IsAccepted ? null : f.Id);
            }
        }

        var others = await _db.Users.AsNoTracking()
            .Where(u => u.Id != userId && u.IsActive && u.Role != Role.Admin)
            .Select(u => new { u.Id, u.Identifier, u.DisplayName, u.AvatarUrl, u.HomeDistrict, u.Role })
            .ToListAsync();

        var district = (me.HomeDistrict ?? string.Empty).Trim();
        var mapped = others.Select(p =>
        {
            var nearby = district.Length > 0 && string.Equals(p.HomeDistrict, district, StringComparison.OrdinalIgnoreCase);
            linkByOther.TryGetValue(p.Id, out var link);
            var status = link.Status;
            var isFriend = status == FriendLinkStatus.Friend;
            return new PersonDto(p.Id, p.Identifier, p.DisplayName, p.AvatarUrl, p.HomeDistrict, p.Role,
                isFriend, nearby, status, link.RequestId);
        }).ToList();

        var suggested = mapped
            .Where(p => p.LinkStatus == FriendLinkStatus.None)
            .OrderByDescending(p => p.IsNearby)
            .ThenBy(p => string.IsNullOrWhiteSpace(p.DisplayName) ? p.Identifier : p.DisplayName)
            .Take(12)
            .ToList();

        var directory = mapped
            .OrderByDescending(p => p.IsNearby)
            .ThenBy(p => string.IsNullOrWhiteSpace(p.DisplayName) ? p.Identifier : p.DisplayName)
            .ToList();

        var friends = await ListFriendsAsync(userId);
        var incoming = await ListIncomingRequestsAsync(userId);
        var outgoing = await ListOutgoingRequestsAsync(userId);
        var recentChats = await GetRecentChatsAsync(userId);
        return new PeoplePageDto(suggested, directory, friends, incoming, outgoing, recentChats);
    }

    private async Task<IReadOnlyList<FriendRequestDto>> ListIncomingRequestsAsync(int userId)
    {
        var rows = await _db.UserFriends.AsNoTracking()
            .Where(f => f.FriendUserId == userId && !f.IsAccepted)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();
        if (rows.Count == 0) return Array.Empty<FriendRequestDto>();
        var ids = rows.Select(r => r.UserId).ToList();
        var users = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.Identifier, u.DisplayName, u.AvatarUrl }).ToListAsync();
        var map = users.ToDictionary(u => u.Id);
        return rows.Select(r =>
        {
            map.TryGetValue(r.UserId, out var u);
            return new FriendRequestDto(r.Id, r.UserId, u?.Identifier ?? "user", u?.DisplayName ?? string.Empty,
                u?.AvatarUrl ?? string.Empty, r.CreatedAt);
        }).ToList();
    }

    private async Task<IReadOnlyList<FriendRequestDto>> ListOutgoingRequestsAsync(int userId)
    {
        var rows = await _db.UserFriends.AsNoTracking()
            .Where(f => f.UserId == userId && !f.IsAccepted)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();
        if (rows.Count == 0) return Array.Empty<FriendRequestDto>();
        var ids = rows.Select(r => r.FriendUserId).ToList();
        var users = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.Identifier, u.DisplayName, u.AvatarUrl }).ToListAsync();
        var map = users.ToDictionary(u => u.Id);
        return rows.Select(r =>
        {
            map.TryGetValue(r.FriendUserId, out var u);
            return new FriendRequestDto(r.Id, r.FriendUserId, u?.Identifier ?? "user", u?.DisplayName ?? string.Empty,
                u?.AvatarUrl ?? string.Empty, r.CreatedAt);
        }).ToList();
    }

    public async Task<IReadOnlyList<RecentChatDto>> GetRecentChatsAsync(int userId)
    {
        var recent = await _db.ChatMessages.AsNoTracking()
            .Where(m => m.FromUserId == userId || m.ToUserId == userId)
            .OrderByDescending(m => m.SentAt)
            .Take(120)
            .ToListAsync();
        var latestByOther = new Dictionary<int, ChatMessage>();
        foreach (var m in recent)
        {
            var otherId = m.FromUserId == userId ? m.ToUserId : m.FromUserId;
            if (!latestByOther.ContainsKey(otherId))
                latestByOther[otherId] = m;
        }

        if (latestByOther.Count == 0)
            return Array.Empty<RecentChatDto>();

        var ids = latestByOther.Keys.ToList();
        var users = await _db.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.Identifier, u.DisplayName, u.AvatarUrl })
            .ToListAsync();
        var userMap = users.ToDictionary(u => u.Id);

        return latestByOther.Values
            .OrderByDescending(m => m.SentAt)
            .Take(12)
            .Select(m =>
            {
                var otherId = m.FromUserId == userId ? m.ToUserId : m.FromUserId;
                userMap.TryGetValue(otherId, out var u);
                var preview = string.IsNullOrWhiteSpace(m.Body)
                    ? (string.IsNullOrWhiteSpace(m.AttachmentUrl) ? "Attachment" : "📎 File")
                    : m.Body.Trim();
                if (preview.Length > 60) preview = preview[..57] + "…";
                return new RecentChatDto(
                    otherId,
                    u?.Identifier ?? "user",
                    u?.DisplayName ?? string.Empty,
                    u?.AvatarUrl ?? string.Empty,
                    preview,
                    m.SentAt);
            })
            .ToList();
    }

    public async Task<OperationResult> AddFriendByIdAsync(int userId, int friendUserId)
    {
        var friend = await _db.Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == friendUserId && u.IsActive);
        if (friend is null) return OperationResult.Fail("User not found.");
        return await AddFriendAsync(userId, friend.Identifier);
    }

    public async Task<IReadOnlyList<FriendDto>> ListFriendsAsync(int userId)
    {
        var rows = await _db.UserFriends.AsNoTracking()
            .Where(f => (f.UserId == userId || f.FriendUserId == userId) && f.IsAccepted)
            .ToListAsync();
        var ids = rows.SelectMany(f => new[] { f.UserId, f.FriendUserId }).Where(id => id != userId).Distinct().ToList();
        var users = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.Identifier, u.DisplayName, u.AvatarUrl }).ToListAsync();
        return users.Select(u => new FriendDto(u.Id, u.Identifier, u.DisplayName, u.AvatarUrl, true)).ToList();
    }

    public async Task<OperationResult> SendMessageAsync(int fromUserId, int toUserId, string? body, string? attachmentUrl = null)
    {
        var text = (body ?? string.Empty).Trim();
        var attach = string.IsNullOrWhiteSpace(attachmentUrl) ? null : attachmentUrl.Trim();
        if (text.Length == 0 && attach is null)
            return OperationResult.Fail("Message or file is required.");
        if (text.Length > 2000)
            return OperationResult.Fail("Message is too long.");

        _db.ChatMessages.Add(new ChatMessage
        {
            FromUserId = fromUserId,
            ToUserId = toUserId,
            Body = text,
            AttachmentUrl = attach,
            SentAt = VietnamTime.FromUtc(_clock.UtcNow)
        });
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<string> GetDisplayNameAsync(int userId)
    {
        var u = await _db.Users.AsNoTracking().Where(x => x.Id == userId)
            .Select(x => new { x.DisplayName, x.Identifier }).SingleOrDefaultAsync();
        if (u is null) return "User";
        return string.IsNullOrWhiteSpace(u.DisplayName) ? u.Identifier : u.DisplayName;
    }

    public async Task<IReadOnlyList<ChatDto>> GetThreadAsync(int userId, int otherUserId, int take = 80)
    {
        var rows = await _db.ChatMessages.AsNoTracking()
            .Where(m => (m.FromUserId == userId && m.ToUserId == otherUserId) ||
                        (m.FromUserId == otherUserId && m.ToUserId == userId))
            .OrderByDescending(m => m.SentAt)
            .Take(take)
            .ToListAsync();
        rows.Reverse();
        return rows.Select(m => new ChatDto(m.Id, m.FromUserId, m.ToUserId, m.Body, m.AttachmentUrl, m.SentAt, m.FromUserId == userId)).ToList();
    }
}