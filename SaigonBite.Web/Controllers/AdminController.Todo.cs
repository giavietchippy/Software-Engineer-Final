using Microsoft.AspNetCore.Mvc;
using SaigonBite.Core.Pricing;
using SaigonBite.Web.Models;
using SaigonBite.Web.Services;

namespace SaigonBite.Web.Controllers;

public sealed partial class AdminController
{
    [HttpGet]
    public async Task<IActionResult> Hubs(
        [FromServices] HubManagementService hubs,
        [FromServices] IDistrictCatalog districtCatalog,
        [FromServices] HubImageResolver hubImages)
    {
        ViewBag.Districts = districtCatalog.Districts;
        var list = await hubs.ListAsync();
        return View(list.Select(h => h with
        {
            ImageUrl = hubImages.ResolveDisplayPath(h.Id, h.ImageUrl)
        }).ToList());
    }

    [HttpPost]
    [RequestSizeLimit(1_500_000)]
    public async Task<IActionResult> UploadHubImage(
        int id,
        IFormFile image,
        [FromServices] HubManagementService hubs,
        [FromServices] HubImageUploadService upload)
    {
        if (image is null or { Length: 0 })
        {
            Notify(false, "HubSaved", "Choose an image file.");
            return RedirectToAction(nameof(Hubs));
        }

        var uploaded = await upload.SaveAsync(id, image);
        if (!uploaded.Ok)
        {
            Notify(false, "HubSaved", uploaded.Error);
            return RedirectToAction(nameof(Hubs));
        }

        var result = await hubs.SetHubImageAsync(id, uploaded.PublicPath!, CurrentUserId());
        Notify(result.Accepted, "HubSaved", result.Error);
        return RedirectToAction(nameof(Hubs));
    }

    [HttpPost]
    public async Task<IActionResult> CreateHub(HubEditInput model, [FromServices] HubManagementService hubs)
    {
        var result = await hubs.CreateAsync(model, CurrentUserId());
        Notify(result.Accepted, "HubSaved", result.Error);
        return RedirectToAction(nameof(Hubs));
    }

    [HttpPost]
    public async Task<IActionResult> UpdateHub(int id, HubEditInput model, [FromServices] HubManagementService hubs)
    {
        var result = await hubs.UpdateAsync(id, model, CurrentUserId());
        Notify(result.Accepted, "HubSaved", result.Error);
        return RedirectToAction(nameof(Hubs));
    }

    [HttpGet]
    public async Task<IActionResult> Vouchers([FromServices] VoucherManagementService vouchers) =>
        View(await vouchers.ListAsync());

    [HttpPost]
    public async Task<IActionResult> CreateVoucher(VoucherEditInput model, [FromServices] VoucherManagementService vouchers)
    {
        var result = await vouchers.CreateAsync(model, CurrentUserId());
        Notify(result.Accepted, "VoucherSaved", result.Error);
        return RedirectToAction(nameof(Vouchers));
    }

    [HttpPost]
    public async Task<IActionResult> DeactivateVoucher(int id, [FromServices] VoucherManagementService vouchers)
    {
        var result = await vouchers.DeactivateAsync(id, CurrentUserId());
        Notify(result.Accepted, "VoucherSaved", result.Error);
        return RedirectToAction(nameof(Vouchers));
    }

    [HttpPost]
    public async Task<IActionResult> UpdateVoucher(int id, VoucherEditInput model, [FromServices] VoucherManagementService vouchers)
    {
        var result = await vouchers.UpdateAsync(id, model, CurrentUserId());
        Notify(result.Accepted, "VoucherSaved", result.Error);
        return RedirectToAction(nameof(Vouchers));
    }

    [HttpGet]
    public async Task<IActionResult> Support([FromServices] SupportService support) =>
        View(await support.ListForAdminAsync());

    [HttpPost]
    public async Task<IActionResult> ReplySupport(int id, string reply, [FromServices] SupportService support)
    {
        var result = await support.ReplyAsync(id, reply, CurrentUserId());
        Notify(result.Accepted, "SupportReplied", result.Error);
        return RedirectToAction(nameof(Support));
    }

    [HttpPost]
    public async Task<IActionResult> AssignSmart(int orderId, bool random, string? returnUrl,
        [FromServices] ShipperAssignmentService assignments)
    {
        var result = await assignments.AssignSmartAsync(orderId, CurrentUserId(), random);
        Notify(result.Accepted, "AdminAssigned", result.Error);
        return BackToOrders(returnUrl);
    }
}