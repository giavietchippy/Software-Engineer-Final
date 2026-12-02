using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;

namespace SaigonBite.Web.Services;

/// <summary>
/// After admin edits an account, the DB changes but the auth cookie may still hold the old role or identifier.
/// Re-issue the cookie when it no longer matches the database so the user sees updates without signing in again.
/// </summary>
public sealed class AccountClaimsRefreshMiddleware
{
    private readonly RequestDelegate _next;

    public AccountClaimsRefreshMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, SaigonBiteDbContext db)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var idClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(idClaim, out var userId))
            {
                var user = await db.Users.IgnoreQueryFilters().AsNoTracking()
                    .SingleOrDefaultAsync(u => u.Id == userId);
                if (user is not null && !user.IsDeleted && NeedsRefresh(context.User, user))
                {
                    var identity = new ClaimsIdentity(
                        AccountClaims.ForUser(user), CookieAuthenticationDefaults.AuthenticationScheme);
                    await context.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(identity));
                }
            }
        }

        await _next(context);
    }

    private static bool NeedsRefresh(ClaimsPrincipal principal, User user)
    {
        var roleClaim = principal.FindFirst(ClaimTypes.Role)?.Value;
        var nameClaim = principal.FindFirst(ClaimTypes.Name)?.Value;
        if (!string.Equals(roleClaim, user.Role.ToString(), StringComparison.Ordinal))
            return true;
        if (!string.Equals(nameClaim, user.Identifier, StringComparison.Ordinal))
            return true;

        var suspendedInCookie = AccountClaims.IsSuspendedOnly(principal);
        var suspendedInDb = !user.IsActive;
        if (suspendedInCookie != suspendedInDb)
            return true;

        var reasonClaim = principal.FindFirst(AccountClaims.DeactivationReasonType)?.Value ?? string.Empty;
        var reasonDb = user.DeactivationReason ?? string.Empty;
        if (suspendedInDb && !string.Equals(reasonClaim, reasonDb, StringComparison.Ordinal))
            return true;

        var display = string.IsNullOrWhiteSpace(user.DisplayName) ? user.Identifier : user.DisplayName.Trim();
        if (!string.Equals(AccountClaims.PanelName(principal), display, StringComparison.Ordinal))
            return true;

        var avatarClaim = principal.FindFirst(AccountClaims.AvatarPathType)?.Value ?? string.Empty;
        if (!string.Equals(avatarClaim, user.AvatarUrl ?? string.Empty, StringComparison.Ordinal))
            return true;

        var districtClaim = principal.FindFirst(AccountClaims.HomeDistrictType)?.Value ?? string.Empty;
        if (!string.Equals(districtClaim, user.HomeDistrict ?? string.Empty, StringComparison.Ordinal))
            return true;

        return false;
    }
}