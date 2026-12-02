using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Core;
using SaigonBite.Web.Services;

namespace SaigonBite.Web.Controllers;

/// <summary>Minimal Admin wiring: Chart.js dashboard JSON plus account management (FR-R3, BR18).</summary>
[Authorize(Policy = "Admin")]
public sealed partial class AdminController : Controller
{
    private readonly ReportService _reports;
    private readonly AccountManagementService _accounts;

    public AdminController(ReportService reports, AccountManagementService accounts)
    {
        _reports = reports;
        _accounts = accounts;
    }

    public IActionResult Dashboard() => View();

    [HttpGet]
    public async Task<IActionResult> RevenueByCategory(DateTime? from, DateTime? to)
    {
        var range = Range(from, to); // A-16: inclusive 'to' date, Vietnam local time
        var report = await _reports.GetRevenueAsync(range.From, range.To);
        return Json(report.ByCategory);
    }

    [HttpGet]
    public async Task<IActionResult> RevenueByMethod(DateTime? from, DateTime? to)
    {
        var range = Range(from, to);
        var report = await _reports.GetRevenueAsync(range.From, range.To);
        return Json(report.ByMethod);
    }

    [HttpGet]
    public async Task<IActionResult> CurrentHubLoad() =>
        Json((await _reports.GetHubPerformanceAsync())
            .Select(h => new { h.HubId, h.HubName, h.CurrentLoad }));

    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Accounts([FromServices] HubManagementService hubs, string? search = null) =>
        await RenderAccountsAsync(hubs, search, TempData["Notice"] as string);

    private async Task<IActionResult> RenderAccountsAsync(
        HubManagementService hubs, string? search, string? notice)
    {
        ViewBag.Hubs = await hubs.ListAsync();
        ViewBag.Search = search ?? string.Empty;
        if (!string.IsNullOrEmpty(notice))
            ViewData["Notice"] = notice;
        Response.Headers.CacheControl = "no-store";
        return View("Accounts", await _accounts.ListAsync(search));
    }

    [HttpGet]
    public async Task<IActionResult> NextKitchenIdentifier(int hubId)
    {
        var identifier = await _accounts.SuggestKitchenIdentifierAsync(hubId);
        return Json(new { identifier });
    }

    [HttpPost]
    public async Task<IActionResult> CreateStaff(
        [FromForm] Role role,
        [FromForm] string identifier,
        [FromForm] string? password,
        [FromForm] int? hubId)
    {
        if (hubId is 0 or < 0) hubId = null;
        var model = new StaffAccountInput(role, identifier ?? string.Empty, password ?? string.Empty, hubId);
        var result = await _accounts.CreateStaffAsync(model, CurrentUserId());
        TempData["Notice"] = result.Accepted ? "Account created." : result.Error;
        return RedirectToAction(nameof(Accounts));
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStaff(
        int id,
        [FromForm] Role role,
        [FromForm] string identifier,
        [FromForm] string? password,
        [FromForm] int? hubId,
        [FromForm] string? returnSearch)
    {
        if (hubId is 0 or < 0) hubId = null;
        var model = new StaffAccountInput(role, identifier ?? string.Empty, password ?? string.Empty, hubId);
        var result = await _accounts.UpdateAsync(id, model, CurrentUserId());
        if (!result.Accepted)
        {
            TempData["Notice"] = result.Error;
            return RedirectToAction(nameof(Accounts), new { search = returnSearch });
        }

        TempData["Notice"] = "AdminAccountSettingsSaved";
        return RedirectToAction(nameof(Accounts), new { search = returnSearch });
    }

    [HttpPost]
    public async Task<IActionResult> Deactivate(int id, string reason)
    {
        if (id == CurrentUserId())
        {
            TempData["Notice"] = "You cannot deactivate your own account while signed in.";
            return RedirectToAction(nameof(Accounts));
        }

        var result = await _accounts.SuspendAsync(id, CurrentUserId(), reason);
        TempData["Notice"] = result.Accepted ? "Account deactivated." : result.Error;
        return RedirectToAction(nameof(Accounts));
    }

    [HttpPost]
    public async Task<IActionResult> RemoveAccount(int id)
    {
        if (id == CurrentUserId())
        {
            TempData["Notice"] = "You cannot remove your own account while signed in.";
            return RedirectToAction(nameof(Accounts));
        }

        var result = await _accounts.RemoveAccountAsync(id, CurrentUserId());
        TempData["Notice"] = result.Accepted ? "Account removed." : result.Error;
        return RedirectToAction(nameof(Accounts));
    }

    [HttpPost]
    public async Task<IActionResult> Reactivate(int id)
    {
        var result = await _accounts.ReactivateAsync(id, CurrentUserId());
        TempData["Notice"] = result.Accepted ? "Account reactivated." : result.Error;
        return RedirectToAction(nameof(Accounts));
    }

    // A-16: default to the last 30 calendar days INCLUDING today. ReportService adds the +1 day.
    private static (DateTime From, DateTime To) Range(DateTime? from, DateTime? to) =>
        (from ?? DateTime.Today.AddDays(-29), to ?? DateTime.Today);

    private int CurrentUserId()
    {
        var value = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(value, out var id) ? id : 0;
    }
}
