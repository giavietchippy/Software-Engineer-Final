using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Core;
using SaigonBite.Web.Services;

namespace SaigonBite.Web.Controllers;

[Authorize(Policy = "HelpUser")]
public sealed class SupportController : Controller
{
    private readonly SupportService _support;

    public SupportController(SupportService support) => _support = support;

    [HttpGet]
    public async Task<IActionResult> Help() => View(await _support.ListForUserAsync(CurrentUserId()));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Help(string subject, string body)
    {
        var userId = CurrentUserId();
        var result = await _support.SubmitAsync(userId, subject, body);
        if (!result.Accepted)
        {
            ViewData["Error"] = result.Error;
            return View(await _support.ListForUserAsync(userId));
        }

        ViewData["SupportNotice"] = true;
        return View(await _support.ListForUserAsync(userId));
    }

    private int CurrentUserId() =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;
}