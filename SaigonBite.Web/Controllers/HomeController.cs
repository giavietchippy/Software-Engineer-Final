using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Core;
using SaigonBite.Web.Models;
using SaigonBite.Web.Services;

namespace SaigonBite.Web.Controllers;

public class HomeController : Controller
{
    private readonly SupportService _support;

    public HomeController(SupportService support) => _support = support;

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Help() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestStaffAccount(
        string contact, string staffRole, string? hubName, string message)
    {
        var result = await _support.SubmitGuestStaffRequestAsync(contact, staffRole, hubName, message);
        if (!result.Accepted)
        {
            ViewData["StaffRequestError"] = result.Error;
            return View("Help");
        }

        ViewData["StaffRequestNotice"] = true;
        return View("Help");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}