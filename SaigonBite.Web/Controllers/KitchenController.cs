using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Core;
using SaigonBite.Web.Models;
using SaigonBite.Web.Services;

namespace SaigonBite.Web.Controllers;

/// <summary>Kitchen screen: confirm, start preparing, mark ready, or cancel a Placed order with a reason.</summary>
[Authorize(Policy = nameof(Role.KitchenStaff))]
public sealed class KitchenController : Controller
{
    private readonly StaffOrderReadService _read;
    private readonly OrderStatusService _status;
    private readonly KitchenHubService _hub;
    private readonly ShipperAssignmentService _assignments;
    private readonly MenuImageUploadService _menuImages;
    private readonly MenuImageResolver _menuImagePaths;
    private readonly HubImageUploadService _hubImages;
    private readonly HubImageResolver _hubImagePaths;

    public KitchenController(StaffOrderReadService read, OrderStatusService status, KitchenHubService hub,
        ShipperAssignmentService assignments, MenuImageUploadService menuImages, MenuImageResolver menuImagePaths,
        HubImageUploadService hubImages, HubImageResolver hubImagePaths)
    {
        _read = read;
        _status = status;
        _hub = hub;
        _assignments = assignments;
        _menuImages = menuImages;
        _menuImagePaths = menuImagePaths;
        _hubImages = hubImages;
        _hubImagePaths = hubImagePaths;
    }

    [HttpGet]
    public async Task<IActionResult> Orders()
    {
        var hubId = await _read.GetHubIdAsync(CurrentUserId());
        if (hubId is null) return View(new KitchenViewModel { HasHub = false });

        return View(new KitchenViewModel
        {
            HasHub = true,
            HubName = await _read.GetHubNameAsync(hubId.Value) ?? string.Empty,
            AutoAcceptOrders = await _hub.GetAutoAcceptAsync(CurrentUserId()) ?? false,
            Orders = await _read.GetKitchenOrdersAsync(hubId.Value),
            Shippers = await _read.GetShippersAsync()
        });
    }

    // Only the three kitchen steps are accepted here; cancelling has its own action so the refund runs.
    [HttpPost]
    public async Task<IActionResult> Advance(int id, OrderStatus to)
    {
        if (to is not (OrderStatus.Confirmed or OrderStatus.Preparing or OrderStatus.Ready))
            return BadRequest();

        var result = await _status.ChangeStatusAsync(id, to, CurrentUserId());
        Notify(result.Accepted, "KitchenUpdated", result.Error);
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string? reason)
    {
        var result = await _status.CancelAsync(id, CurrentUserId(), reason);
        Notify(result.Accepted, "OrderCancelled", result.Error);
        return RedirectToAction(nameof(Orders));
    }

    [HttpGet]
    public async Task<IActionResult> Inventory()
    {
        var hubId = await _read.GetHubIdAsync(CurrentUserId());
        if (hubId is null) return RedirectToAction(nameof(Orders));
        var menu = await _hub.GetMenuForHubAsync(hubId.Value);
        var stock = await _hub.GetStockAsync(hubId.Value);
        ViewBag.Menu = menu.Select(m => m with
        {
            ImageUrl = _menuImagePaths.ResolveDisplayPath(m.Id, m.Name, m.ImageUrl)
        }).ToList();
        ViewBag.Vouchers = await _hub.ListActiveVouchersAsync();
        ViewBag.Brands = await _hub.GetHubBrandsAsync(hubId.Value);
        var profile = await _hub.GetHubProfileAsync(CurrentUserId());
        if (profile is not null)
        {
            ViewBag.HubProfile = profile with
            {
                ImageUrl = _hubImagePaths.ResolveDisplayPath(profile.HubId, profile.ImageUrl)
            };
        }
        var stockRows = stock.Select(s => s with
        {
            ImageUrl = _menuImagePaths.ResolveDisplayPath(s.MenuItemId, s.Name, s.ImageUrl)
        }).ToList();
        return View(stockRows);
    }

    [HttpPost]
    [RequestSizeLimit(1_000_000)]
    public async Task<IActionResult> AddProduct(
        int brandId, string name, string category, decimal price, int initialQuantity, IFormFile? image)
    {
        var input = new AddProductInput(brandId, name, category, price, initialQuantity);
        var (result, menuItemId) = await _hub.AddProductAsync(CurrentUserId(), input);
        if (!result.Accepted)
        {
            Notify(false, "ProductSaved", result.Error);
            return RedirectToAction(nameof(Inventory));
        }

        if (image is { Length: > 0 } && menuItemId is { } id)
        {
            var uploaded = await _menuImages.SaveAsync(id, image);
            if (uploaded.Ok)
                await _hub.SetProductImageAsync(CurrentUserId(), id, uploaded.PublicPath!);
            else
            {
                Notify(false, "ProductSaved", uploaded.Error);
                return RedirectToAction(nameof(Inventory));
            }
        }

        Notify(true, "ProductSaved", null);
        return RedirectToAction(nameof(Inventory));
    }

    [HttpPost]
    [RequestSizeLimit(1_500_000)]
    public async Task<IActionResult> UploadHubImage(IFormFile image)
    {
        if (image is null or { Length: 0 })
        {
            Notify(false, "HubSaved", "Choose an image file.");
            return RedirectToAction(nameof(Inventory));
        }

        var profile = await _hub.GetHubProfileAsync(CurrentUserId());
        if (profile is null)
        {
            Notify(false, "HubSaved", "No hub linked.");
            return RedirectToAction(nameof(Inventory));
        }

        var uploaded = await _hubImages.SaveAsync(profile.HubId, image);
        if (!uploaded.Ok)
        {
            Notify(false, "HubSaved", uploaded.Error);
            return RedirectToAction(nameof(Inventory));
        }

        var result = await _hub.SetHubImageAsync(CurrentUserId(), uploaded.PublicPath!);
        Notify(result.Accepted, "HubSaved", result.Error);
        return RedirectToAction(nameof(Inventory));
    }

    [HttpPost]
    public async Task<IActionResult> SaveStock(int menuItemId, int quantity)
    {
        var result = await _hub.UpdateStockAsync(CurrentUserId(), menuItemId, quantity);
        Notify(result.Accepted, "StockSaved", result.Error);
        return RedirectToAction(nameof(Inventory));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleItem(int menuItemId, bool available)
    {
        var result = await _hub.SetMenuAvailableAsync(CurrentUserId(), menuItemId, available);
        Notify(result.Accepted, "MenuSaved", result.Error);
        return RedirectToAction(nameof(Inventory));
    }

    [HttpPost]
    public async Task<IActionResult> AutoAccept(bool enabled)
    {
        var result = await _hub.SetAutoAcceptAsync(CurrentUserId(), enabled);
        Notify(result.Accepted, "SettingsSaved", result.Error);
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost]
    public async Task<IActionResult> AssignShipper(int orderId, int? shipperId, bool autoPick = false)
    {
        var result = await _assignments.AssignForKitchenAsync(orderId, CurrentUserId(), shipperId, autoPick);
        Notify(result.Accepted, "AdminAssigned", result.Error);
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost]
    public async Task<IActionResult> AddVoucherHint(int voucherId, string hint)
    {
        var result = await _hub.AddVoucherHintAsync(CurrentUserId(), voucherId, hint);
        Notify(result.Accepted, "VoucherHintSaved", result.Error);
        return RedirectToAction(nameof(Inventory));
    }

    private void Notify(bool accepted, string successKey, string? error)
    {
        TempData["Toast"] = accepted ? successKey : (error ?? "Error");
        TempData["ToastType"] = accepted ? "success" : "error";
    }

    private int CurrentUserId() =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;
}
