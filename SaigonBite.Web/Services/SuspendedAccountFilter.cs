using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SaigonBite.Web.Services;

/// <summary>Deactivated accounts may sign in but only use Help (and sign out / language).</summary>
public sealed class SuspendedAccountFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;
        if (!AccountClaims.IsSuspendedOnly(user))
        {
            await next();
            return;
        }

        var controller = context.RouteData.Values["controller"] as string ?? string.Empty;
        var action = context.RouteData.Values["action"] as string ?? string.Empty;

        var allowed = (controller, action) switch
        {
            ("Support", "Help") => true,
            ("Account", "Logout") => true,
            ("Localization", "Set") => true,
            ("Account", "Login") when context.HttpContext.Request.Method == "GET" => true,
            _ => false
        };

        if (!allowed)
        {
            context.Result = new RedirectToActionResult("Help", "Support", null);
            return;
        }

        if (controller == "Account" && action == "Login" && user.Identity?.IsAuthenticated == true)
        {
            context.Result = new RedirectToActionResult("Help", "Support", null);
            return;
        }

        await next();
    }
}