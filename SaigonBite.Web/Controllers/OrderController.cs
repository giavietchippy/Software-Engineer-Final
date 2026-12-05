using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Core;
using SaigonBite.Core.Payments;
using SaigonBite.Core.Pricing;
using SaigonBite.Web.Data;
using SaigonBite.Web.Models;
using SaigonBite.Web.Services;

namespace SaigonBite.Web.Controllers;

/// <summary>
/// FR-C1..C5: customer ordering UI. The controller only calls OrderService and
/// OrderStatusService; every business rule stays in the service/Core layers.
/// </summary>
[Authorize(Policy = "Customer")]
public sealed class OrderController : Controller
{
    private const string CartKey = "SaigonBite.Cart";
    private const string CheckoutKey = "SaigonBite.Checkout";

    private static readonly JsonSerializerOptions MenuCartJson = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly OrderService _orders;
    private readonly OrderStatusService _status;
    private readonly CheckoutDistanceService _distance;
    private readonly CustomerEngagementService _extras;
    private readonly StaffOrderReadService _staffRead;

    public OrderController(OrderService orders, OrderStatusService status, CheckoutDistanceService distance,
        CustomerEngagementService extras, StaffOrderReadService staffRead)
    {
        _orders = orders;
        _status = status;
        _distance = distance;
        _extras = extras;
        _staffRead = staffRead;
    }

    [HttpGet]
    public async Task<IActionResult> Hubs() =>
        View(new HubsViewModel { Hubs = await _orders.GetHubCardsAsync(CurrentUserId()) });

    /// <summary>
    /// Live hub load for the hub page (polled every 10 s). Customers only (class-level policy);
    /// returns just what the meters need: no names, no order data.
    /// </summary>
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> HubLoads()
    {
        var hubs = await _orders.GetHubCardsAsync(CurrentUserId());
        return Json(hubs.Select(h => new
        {
            id = h.Id,
            busy = h.Busy,
            capacity = h.Capacity,
            load = h.Load,
            isBusy = h.IsBusy,
            isQuiet = h.IsQuiet
        }));
    }

    [HttpGet]
    public async Task<IActionResult> Menu(int hubId)
    {
        var hub = (await _orders.GetHubCardsAsync(CurrentUserId())).FirstOrDefault(h => h.Id == hubId);
        if (hub is null) return NotFound();
        var cartLines = ReadCart().Where(c => c.MenuItemId > 0).ToList();
        return View(new MenuViewModel
        {
            HubId = hub.Id,
            HubName = hub.Name,
            Hub = hub,
            CartLines = cartLines,
            Brands = await _orders.GetMenuAsync(hub.Id),
            SuggestedItems = await _extras.GetSuggestedItemsAsync(CurrentUserId(), hub.Id),
            VoucherHints = await _extras.GetVoucherHintsAsync(hub.Id),
            Reviews = await _extras.GetHubReviewsAsync(hub.Id),
            HubOrderChoices = await _extras.GetHubMenuOrderChoicesAsync(CurrentUserId(), hub.Id)
        });
    }

    [HttpPost]
    public async Task<IActionResult> ToggleFavorite(int hubId)
    {
        await _extras.ToggleFavoriteAsync(CurrentUserId(), hubId);
        return RedirectToAction(nameof(Hubs));
    }

    // FR-C2: only positive quantities become cart lines; BR12 is still checked by the service.
    [HttpPost]
    public IActionResult Cart(int hubId, string? cartLinesJson, int[] itemIds, int[] quantities, string[]? toppingIds)
    {
        var cart = TryParseMenuCartJson(cartLinesJson);
        if (cart.Count == 0)
            cart = BuildCartFromMenuForm(itemIds, quantities, toppingIds);

        TempData[CartKey] = JsonSerializer.Serialize(cart);
        return RedirectToAction(nameof(Checkout), new { hubId });
    }

    private static List<CartInput> TryParseMenuCartJson(string? cartLinesJson)
    {
        if (string.IsNullOrWhiteSpace(cartLinesJson)) return new List<CartInput>();
        try
        {
            return (JsonSerializer.Deserialize<List<MenuCartLinePost>>(cartLinesJson, MenuCartJson)
                    ?? new List<MenuCartLinePost>())
                .Where(l => l.MenuItemId > 0 && l.Quantity > 0)
                .Select(l => new CartInput
                {
                    MenuItemId = l.MenuItemId,
                    Quantity = l.Quantity,
                    ToppingIds = l.ToppingIds ?? Array.Empty<int>()
                })
                .ToList();
        }
        catch (JsonException)
        {
            return new List<CartInput>();
        }
    }

    private static List<CartInput> BuildCartFromMenuForm(int[]? itemIds, int[]? quantities, string[]? toppingIds)
    {
        var ids = itemIds ?? Array.Empty<int>();
        var qs = quantities ?? Array.Empty<int>();
        var tops = toppingIds ?? Array.Empty<string>();
        var cart = new List<CartInput>();
        for (var i = 0; i < Math.Min(ids.Length, qs.Length); i++)
        {
            if (qs[i] <= 0) continue;
            var topCsv = i < tops.Length ? tops[i] : string.Empty;
            cart.Add(new CartInput
            {
                MenuItemId = ids[i],
                Quantity = qs[i],
                ToppingIds = CartToppingIds.Parse(topCsv)
            });
        }
        return cart;
    }

    // A-06: entering Checkout draws the distance once and seals it in a ticket (no client ticket here).
    [HttpGet]
    public async Task<IActionResult> Checkout(int hubId)
    {
        var model = ReadCheckoutState(hubId) ?? new CheckoutViewModel();
        model.HubId = hubId;
        var quote = _distance.Resolve(CurrentUserId(), hubId, model.District, null);
        return View(await BuildCheckoutAsync(hubId, model, quote));
    }

    [HttpPost]
    public IActionResult ReturnToMenu(CheckoutViewModel model)
    {
        if (model.HubId <= 0)
            return BadRequest();
        WriteCheckoutState(model);
        WriteCart(model.Lines);
        return RedirectToAction(nameof(Menu), new { hubId = model.HubId });
    }

    // FR-C3: one voucher box; Apply only re-prices, it never writes. The ticket keeps the km unchanged.
    [HttpPost]
    public async Task<IActionResult> Preview(CheckoutViewModel model)
    {
        WriteCheckoutState(model);
        var quote = _distance.Resolve(CurrentUserId(), model.HubId, model.District, model.DistanceTicket);
        return View("Checkout", await BuildCheckoutAsync(model.HubId, model, quote));
    }

    [HttpPost]
    public async Task<IActionResult> Place(CheckoutViewModel model)
    {
        var quote = _distance.Resolve(CurrentUserId(), model.HubId, model.District, model.DistanceTicket);
        if (!quote.IsReused)
        {
            // Missing, forged, expired or other-hub ticket: never place with an unverified distance.
            // Show the freshly priced checkout (new km, new ticket) and let the customer confirm again.
            var refreshed = await BuildCheckoutAsync(model.HubId, model, quote);
            refreshed.Error = "DistanceRecalculated"; // Checkout.cshtml maps this key to the localised text
            return View("Checkout", refreshed);
        }

        var outcome = await _orders.PlaceOrderAsync(ToPlaceInput(model, quote.Km));
        if (!string.IsNullOrWhiteSpace(outcome.RedirectUrl))
            return Redirect(outcome.RedirectUrl);

        if (!outcome.Accepted)
        {
            var rejected = await BuildCheckoutAsync(model.HubId, model, quote);
            rejected.Error = outcome.Message ?? "The order was rejected.";
            rejected.RejectReason = outcome.RuleReason;
            rejected.LineErrors = outcome.LineErrors;
            return View("Checkout", rejected);
        }

        TempData.Remove(CartKey);
        TempData.Remove(CheckoutKey);
        TempData["NoticeKey"] = "OrderPlaced";
        return RedirectToAction(nameof(Track), new { id = outcome.OrderId });
    }

    [HttpGet]
    public async Task<IActionResult> Track(int id)
    {
        var detail = await _orders.GetDetailAsync(id);
        if (detail.CustomerId != CurrentUserId()) return Forbid();
        return View(await BuildTrackAsync(detail));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string? reason)
    {
        var result = await _status.CancelAsync(id, CurrentUserId(), reason);
        if (!result.Accepted)
        {
            var vm = await BuildTrackAsync(await _orders.GetDetailAsync(id));
            vm.Error = result.Error;
            return View("Track", vm);
        }

        TempData["NoticeKey"] = "OrderCancelled";
        return RedirectToAction(nameof(Track), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var detail = await _orders.GetDetailAsync(id);
        if (detail.CustomerId != CurrentUserId()) return Forbid();
        if (!_status.CustomerActions(detail.Status).CanEdit)
        {
            TempData["NoticeKey"] = "EditOnlyWhilePlaced";
            return RedirectToAction(nameof(Track), new { id });
        }

        return View(new EditItemsViewModel
        {
            OrderId = id,
            Lines = detail.Lines.Select(l => new CartLine
            {
                MenuItemId = l.MenuItemId,
                Name = l.ItemName,
                Category = l.Category,
                UnitPrice = l.UnitPrice,
                Quantity = l.Quantity,
                ToppingIds = l.ToppingIds?.ToArray() ?? Array.Empty<int>()
            }).ToList()
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditItemsViewModel model)
    {
        var lines = model.Lines.Select(l => new OrderLineInput(l.MenuItemId, l.Quantity, l.ToppingIds)).ToList();
        var result = await _status.EditItemsAsync(model.OrderId, CurrentUserId(), lines);
        if (!result.Accepted)
        {
            model.Error = result.Error;
            return View(model);
        }

        TempData["NoticeKey"] = "ItemsUpdated";
        return RedirectToAction(nameof(Track), new { id = model.OrderId });
    }

    [HttpGet]
    public async Task<IActionResult> MyOrders() =>
        View(new MyOrdersViewModel { Orders = await _orders.GetCustomerOrdersAsync(CurrentUserId()) });

    [HttpPost]
    public async Task<IActionResult> ReviewShipper(int orderId, int rating, string comment)
    {
        var result = await _extras.SubmitShipperReviewAsync(CurrentUserId(), orderId, rating, comment);
        if (!result.Accepted)
        {
            var vm = await BuildTrackAsync(await _orders.GetDetailAsync(orderId));
            vm.Error = result.Error;
            return View("Track", vm);
        }

        TempData["NoticeKey"] = "ShipperReviewSaved";
        return RedirectToAction(nameof(Track), new { id = orderId });
    }

    [HttpPost]
    public async Task<IActionResult> Review(int orderId, int rating, string comment, int? hubId)
    {
        var result = await _extras.SubmitReviewAsync(CurrentUserId(), orderId, rating, comment);
        if (!result.Accepted)
        {
            if (hubId is { } hub)
            {
                var hubCard = (await _orders.GetHubCardsAsync(CurrentUserId())).FirstOrDefault(h => h.Id == hub);
                if (hubCard is null) return NotFound();
                return View(nameof(Menu), new MenuViewModel
                {
                    HubId = hubCard.Id,
                    HubName = hubCard.Name,
                    Hub = hubCard,
                    Brands = await _orders.GetMenuAsync(hub),
                    SuggestedItems = await _extras.GetSuggestedItemsAsync(CurrentUserId(), hub),
                    VoucherHints = await _extras.GetVoucherHintsAsync(hub),
                    Reviews = await _extras.GetHubReviewsAsync(hub),
                    HubOrderChoices = await _extras.GetHubMenuOrderChoicesAsync(CurrentUserId(), hub),
                    Error = result.Error
                });
            }

            var vm = await BuildTrackAsync(await _orders.GetDetailAsync(orderId));
            vm.Error = result.Error;
            return View("Track", vm);
        }

        TempData["NoticeKey"] = "ReviewSaved";
        if (hubId is { } returnHub)
            return RedirectToAction(nameof(Menu), new { hubId = returnHub, fragment = "hub-review-write" });
        return RedirectToAction(nameof(Track), new { id = orderId });
    }

    [HttpPost]
    public async Task<IActionResult> TipShipper(int orderId, decimal tip)
    {
        var result = await _extras.SetShipperTipAsync(CurrentUserId(), orderId, tip);
        if (!result.Accepted)
        {
            var vm = await BuildTrackAsync(await _orders.GetDetailAsync(orderId));
            vm.Error = result.Error;
            return View("Track", vm);
        }

        TempData["NoticeKey"] = "ShipperTipSaved";
        return RedirectToAction(nameof(Track), new { id = orderId });
    }

    private async Task<CheckoutViewModel> BuildCheckoutAsync(int hubId, CheckoutViewModel input, DistanceQuote quote)
    {
        input.HubId = hubId;
        // Whatever the client posted for km/ticket is replaced by the server's verified quote.
        ModelState.Remove(nameof(CheckoutViewModel.DistanceTicket));
        ModelState.Remove(nameof(CheckoutViewModel.DistanceKm));
        input.DistanceKm = quote.Km;
        input.DistanceTicket = quote.Ticket;
        input.Districts = _orders.Districts;
        var customerId = CurrentUserId();
        var customerRole = await _orders.GetCustomerRoleAsync(customerId);
        input.IsTourist = customerRole == Role.Tourist;

        // A posted checkout line is authoritative, including Quantity=0. Only a genuinely
        // missing Lines collection falls back to the server/cart draft.
        var cart = input.Lines.Count > 0 ? ResolveCart(input) : ReadCart();
        var items = await _orders.GetItemsAsync(cart.Select(c => c.MenuItemId));
        var toppingIds = cart.SelectMany(c => c.ToppingIds).Distinct().ToList();
        var toppingsById = await _orders.GetToppingEntitiesAsync(toppingIds);
        input.Lines = cart.Where(c => items.ContainsKey(c.MenuItemId)).Select(c =>
        {
            var item = items[c.MenuItemId];
            var stub = new MenuItem { Id = item.Id, Price = item.Price };
            var (priced, _) = MenuToppingPricing.PriceLine(stub, c.Quantity, c.ToppingIds, toppingsById);
            var unit = priced?.UnitPrice ?? item.Price;
            return new CartLine
            {
                MenuItemId = item.Id, Quantity = c.Quantity, Name = item.Name,
                Category = item.Category, UnitPrice = unit, ToppingIds = c.ToppingIds,
                ToppingLabels = c.ToppingIds
                    .Select(id => toppingsById.TryGetValue(id, out var t) ? t.Name : string.Empty)
                    .ToArray()
            };
        }).ToList();

        // Preview and placement share OrderService.PrepareAsync, so this card is the final price (BR17).
        // An explicitly posted zero quantity must update TempData immediately instead of
        // falling back to the previous cart after a preview response.
        if (input.Lines.Count > 0)
            WriteCart(input.Lines);

        var preview = await _orders.PreviewPriceAsync(ToPlaceInput(input, quote.Km));
        if (preview.Accepted)
        {
            input.Breakdown = preview.Breakdown;
            input.Notice = preview.Breakdown?.VoucherNote;
            // Only persist cart lines the server accepted (BR1/BR12). Failed previews keep the last good basket.
            WriteCart(input.Lines);
        }
        else
        {
            input.Error = preview.Message;
            input.RejectReason = preview.Reason;
            input.LineErrors = preview.LineErrors;
        }

        // BR13/BR14: filter by DB role and the rounded total from Preview (never subtotal-only or cookie role).
        if (input.Breakdown is { Total: var roundedTotal })
        {
            input.PaymentMethods = await _orders.AllowedPaymentMethodsForCustomerAsync(customerId, roundedTotal);
            if (input.PaymentMethods.Count > 0 && !input.PaymentMethods.Contains(input.PaymentMethod))
                input.PaymentMethod = input.PaymentMethods[0];
        }
        else
        {
            input.PaymentMethods = Array.Empty<PaymentMethod>();
        }

        input.Shippers = await _staffRead.GetShippersAsync();

        return input;
    }

    private async Task<TrackViewModel> BuildTrackAsync(OrderDetailDto detail)
    {
        var delivered = detail.Status == OrderStatus.Delivered;
        var canReview = delivered && !await _extras.HasReviewedOrderAsync(detail.Id);
        var canReviewShipper = delivered
            && detail.AssignedShipperId is not null
            && !await _extras.HasReviewedShipperAsync(detail.Id);
        var canTipShipper = delivered && detail.AssignedShipperId is not null;
        return new TrackViewModel
        {
            Detail = detail,
            History = await _orders.GetHistoryAsync(detail.Id),
            Actions = _status.CustomerActions(detail.Status),
            CanReview = canReview,
            CanReviewShipper = canReviewShipper,
            CanTipShipper = canTipShipper,
            Notice = TempData["NoticeKey"] as string
        };
    }

    private PlaceOrderInput ToPlaceInput(CheckoutViewModel m, decimal distanceKm) => new(
        CurrentUserId(), m.HubId, m.District ?? string.Empty,
        m.Lines.Where(l => l.Quantity > 0)
            .Select(l => new OrderLineInput(l.MenuItemId, l.Quantity, l.ToppingIds)).ToList(),
        m.PaymentMethod,
        string.IsNullOrWhiteSpace(m.VoucherCode) ? null : new[] { m.VoucherCode },
        m.DeliveryAddress ?? string.Empty, m.HotelName ?? string.Empty, m.RoomNumber ?? string.Empty,
        distanceKm, m.SuggestedShipperId, m.ShipperTip);

    /// <summary>Prefer posted line quantities; fall back to the server cart when the form had no valid rows (refresh, binding glitch).</summary>
    private static List<CartInput> ResolveCart(CheckoutViewModel input)
    {
        var posted = input.Lines
            .Where(l => l.MenuItemId > 0 && l.Quantity > 0)
            .Select(l => new CartInput
            {
                MenuItemId = l.MenuItemId,
                Quantity = l.Quantity,
                ToppingIds = l.ToppingIds
            })
            .ToList();
        return posted;
    }

    private List<CartInput> MergeWithStoredCart(List<CartInput> posted)
    {
        if (posted.Count > 0) return posted;
        return ReadCart();
    }

    private List<CartInput> ReadCart()
    {
        var raw = TempData[CartKey] as string;
        if (!string.IsNullOrEmpty(raw))
            TempData.Keep(CartKey);
        return string.IsNullOrEmpty(raw)
            ? new List<CartInput>()
            : JsonSerializer.Deserialize<List<CartInput>>(raw) ?? new List<CartInput>();
    }

    private CheckoutViewModel? ReadCheckoutState(int hubId)
    {
        var raw = TempData[CheckoutKey] as string;
        if (string.IsNullOrEmpty(raw)) return null;
        TempData.Keep(CheckoutKey);
        var state = JsonSerializer.Deserialize<CheckoutState>(raw);
        if (state is null || state.HubId != hubId) return null;

        return new CheckoutViewModel
        {
            HubId = state.HubId,
            District = state.District,
            DeliveryAddress = state.DeliveryAddress,
            HotelName = state.HotelName,
            RoomNumber = state.RoomNumber,
            VoucherCode = state.VoucherCode,
            PaymentMethod = state.PaymentMethod,
            SuggestedShipperId = state.SuggestedShipperId,
            ShipperTip = state.ShipperTip,
            Lines = new List<CartLine>()
        };
    }

    private void WriteCheckoutState(CheckoutViewModel model)
    {
        var state = new CheckoutState(
            model.HubId,
            model.District,
            model.DeliveryAddress,
            model.HotelName,
            model.RoomNumber,
            model.VoucherCode,
            model.PaymentMethod,
            model.SuggestedShipperId,
            model.ShipperTip,
            model.Lines
                .Where(l => l.MenuItemId > 0 && l.Quantity > 0)
                .Select(l => new CheckoutCartLine(l.MenuItemId, l.Quantity, l.ToppingIds))
                .ToList());
        TempData[CheckoutKey] = JsonSerializer.Serialize(state);
    }

    private void WriteCart(IEnumerable<CartLine> lines)
    {
        var cart = lines
            .Where(l => l.MenuItemId > 0 && l.Quantity > 0)
            .Select(l => new CartInput
            {
                MenuItemId = l.MenuItemId,
                Quantity = l.Quantity,
                ToppingIds = l.ToppingIds
            })
            .ToList();
        if (cart.Count == 0)
            TempData.Remove(CartKey);
        else
            TempData[CartKey] = JsonSerializer.Serialize(cart);
    }

    private int CurrentUserId() =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;

    private sealed record CheckoutCartLine(int MenuItemId, int Quantity, int[] ToppingIds);

    private sealed record CheckoutState(
        int HubId,
        string District,
        string DeliveryAddress,
        string HotelName,
        string RoomNumber,
        string? VoucherCode,
        PaymentMethod PaymentMethod,
        int? SuggestedShipperId,
        decimal ShipperTip,
        IReadOnlyList<CheckoutCartLine> Lines);
}
