using SaigonBite.Core;
using SaigonBite.Core.Payments;
using SaigonBite.Core.Pricing;
using SaigonBite.Web.Services;

namespace SaigonBite.Web.Models;

// FR-C1..C5: plain view models. No rule evaluation here; services own every decision.
public sealed class CartLine
{
    public int MenuItemId { get; set; }
    public int Quantity { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int[] ToppingIds { get; set; } = Array.Empty<int>();
    public string[] ToppingLabels { get; set; } = Array.Empty<string>();
    public string ToppingIdsCsv
    {
        get => ToppingIds.Length == 0 ? string.Empty : string.Join(',', ToppingIds);
        set => ToppingIds = CartToppingIds.Parse(value);
    }
}

public static class CartToppingIds
{
    public static int[] Parse(string? csv) =>
        string.IsNullOrWhiteSpace(csv)
            ? Array.Empty<int>()
            : csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, out var id) && id > 0 ? id : 0)
                .Where(id => id > 0)
                .Distinct()
                .ToArray();
}

public sealed class CartInput
{
    public int MenuItemId { get; set; }
    public int Quantity { get; set; }
    public int[] ToppingIds { get; set; } = Array.Empty<int>();
}

public sealed class HubsViewModel
{
    public IReadOnlyList<HubCard> Hubs { get; set; } = Array.Empty<HubCard>();
}

public sealed class MenuViewModel
{
    public int HubId { get; set; }
    public string HubName { get; set; } = string.Empty;
    public IReadOnlyList<CartInput> CartLines { get; set; } = Array.Empty<CartInput>();
    public HubCard Hub { get; set; } = null!;
    public IReadOnlyList<MenuBrand> Brands { get; set; } = Array.Empty<MenuBrand>();
    public IReadOnlyList<MenuItemView> SuggestedItems { get; set; } = Array.Empty<MenuItemView>();
    public IReadOnlyList<string> VoucherHints { get; set; } = Array.Empty<string>();
    public IReadOnlyList<HubCustomerReview> Reviews { get; set; } = Array.Empty<HubCustomerReview>();
    public IReadOnlyList<HubMenuOrderChoice> HubOrderChoices { get; set; } = Array.Empty<HubMenuOrderChoice>();
    public string? Error { get; set; }
}

public sealed class CheckoutViewModel
{
    public int HubId { get; set; }
    public List<CartLine> Lines { get; set; } = new();
    public IReadOnlyList<DistrictOption> Districts { get; set; } = Array.Empty<DistrictOption>();
    public string District { get; set; } = "District 1";
    public string DeliveryAddress { get; set; } = string.Empty;
    public string HotelName { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string? VoucherCode { get; set; }
    public PriceBreakdown? Breakdown { get; set; }
    public RejectReason? RejectReason { get; set; }
    public IReadOnlyList<string> LineErrors { get; set; } = Array.Empty<string>();
    public IReadOnlyList<PaymentMethod> PaymentMethods { get; set; } = Array.Empty<PaymentMethod>();
    public bool HasPaymentMethods => PaymentMethods.Count > 0;
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cod;
    public bool IsTourist { get; set; }
    public string? Error { get; set; }
    public string? Notice { get; set; }
    // Server-drawn distance for this checkout. DistanceKm is display-only and never trusted from a post;
    // DistanceTicket is a Data Protection token the server verifies on Preview and Place.
    public decimal DistanceKm { get; set; }
    public string DistanceTicket { get; set; } = string.Empty;
    public int? SuggestedShipperId { get; set; }
    public decimal ShipperTip { get; set; }
    public IReadOnlyList<ShipperOptionDto> Shippers { get; set; } = Array.Empty<ShipperOptionDto>();
}

public sealed class TrackViewModel
{
    public OrderDetailDto Detail { get; set; } = null!;
    public IReadOnlyList<OrderHistoryDto> History { get; set; } = Array.Empty<OrderHistoryDto>();
    public CustomerOrderActions Actions { get; set; } = new(false, false);
    public bool CanReview { get; set; }
    public bool CanReviewShipper { get; set; }
    public bool CanTipShipper { get; set; }
    public string? Error { get; set; }
    public string? Notice { get; set; }
}

public sealed class EditItemsViewModel
{
    public int OrderId { get; set; }
    public List<CartLine> Lines { get; set; } = new();
    public string? Error { get; set; }
    public string? Notice { get; set; }
}

public sealed class MyOrdersViewModel
{
    public IReadOnlyList<OrderListItemDto> Orders { get; set; } = Array.Empty<OrderListItemDto>();
}
