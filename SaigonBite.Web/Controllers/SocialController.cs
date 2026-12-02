using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Web.Services;

namespace SaigonBite.Web.Controllers;

[Authorize]
public sealed class SocialController : Controller
{
    private readonly SocialService _social;
    private readonly ChatUploadService _chatUpload;

    public SocialController(SocialService social, ChatUploadService chatUpload)
    {
        _social = social;
        _chatUpload = chatUpload;
    }

    [HttpGet]
    public async Task<IActionResult> People() => View(await _social.GetPeoplePageAsync(CurrentUserId()));

    public IActionResult Friends() => RedirectToAction(nameof(People));

    [HttpPost]
    public async Task<IActionResult> AddFriend(string identifier)
    {
        var result = await _social.AddFriendAsync(CurrentUserId(), identifier);
        Notify(result.Accepted, "FriendRequestSent", result.Error);
        return RedirectToAction(nameof(People));
    }

    [HttpPost]
    public async Task<IActionResult> AddFriendById(int userId)
    {
        var result = await _social.AddFriendByIdAsync(CurrentUserId(), userId);
        Notify(result.Accepted, "FriendRequestSent", result.Error);
        return RedirectToAction(nameof(People));
    }

    [HttpPost]
    public async Task<IActionResult> AcceptFriend(int requestId)
    {
        var result = await _social.AcceptFriendRequestAsync(CurrentUserId(), requestId);
        Notify(result.Accepted, "FriendRequestAccepted", result.Error);
        return RedirectToAction(nameof(People));
    }

    [HttpPost]
    public async Task<IActionResult> DeclineFriend(int requestId)
    {
        var result = await _social.DeclineFriendRequestAsync(CurrentUserId(), requestId);
        Notify(result.Accepted, "FriendRequestDeclined", result.Error);
        return RedirectToAction(nameof(People));
    }

    [HttpPost]
    public async Task<IActionResult> CancelFriendRequest(int requestId)
    {
        var result = await _social.CancelFriendRequestAsync(CurrentUserId(), requestId);
        Notify(result.Accepted, "FriendRequestCancelled", result.Error);
        return RedirectToAction(nameof(People));
    }

    [HttpPost]
    public async Task<IActionResult> Unfriend(int userId)
    {
        var result = await _social.UnfriendAsync(CurrentUserId(), userId);
        Notify(result.Accepted, "FriendRemoved", result.Error);
        return RedirectToAction(nameof(People));
    }

    private void Notify(bool accepted, string successKey, string? error)
    {
        TempData["Toast"] = accepted ? successKey : (error ?? "Error");
        TempData["ToastType"] = accepted ? "success" : "error";
    }

    [HttpGet]
    public async Task<IActionResult> Chat(int? with)
    {
        if (with is null or <= 0)
            return RedirectToAction(nameof(People));
        var thread = await _social.GetThreadAsync(CurrentUserId(), with.Value);
        ViewBag.With = with.Value;
        ViewBag.WithName = await _social.GetDisplayNameAsync(with.Value);
        return View(thread);
    }

    [HttpPost]
    [RequestSizeLimit(ChatUploadService.MaxBytes + 64_000)]
    public async Task<IActionResult> Send(int toUserId, string? body, IFormFile? attachment)
    {
        string? attachUrl = null;
        if (attachment is { Length: > 0 })
        {
            var saved = await _chatUpload.SaveAsync(CurrentUserId(), attachment);
            if (!saved.Ok)
            {
                TempData["Toast"] = saved.Error ?? "Upload failed.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(Chat), new { with = toUserId });
            }

            attachUrl = saved.PublicPath;
        }

        var result = await _social.SendMessageAsync(CurrentUserId(), toUserId, body, attachUrl);
        if (!result.Accepted)
        {
            TempData["Toast"] = result.Error ?? "Could not send.";
            TempData["ToastType"] = "error";
        }

        return RedirectToAction(nameof(Chat), new { with = toUserId });
    }

    private int CurrentUserId() =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;
}