using System.Security.Claims;
using SaigonBite.Web.Data;

namespace SaigonBite.Web.Services;

public static class AccountClaims
{
    public const string DisplayNameType = "urn:saigonbite:displayname";
    public const string AvatarPathType = "urn:saigonbite:avatar";
    public const string HomeDistrictType = "urn:saigonbite:homedistrict";
    public const string SuspendedOnlyType = "urn:saigonbite:account-suspended";
    public const string DeactivationReasonType = "urn:saigonbite:deactivation-reason";

    public static IEnumerable<Claim> ForUser(User user)
    {
        var display = string.IsNullOrWhiteSpace(user.DisplayName) ? user.Identifier : user.DisplayName.Trim();
        yield return new Claim(ClaimTypes.NameIdentifier, user.Id.ToString());
        yield return new Claim(ClaimTypes.Name, user.Identifier);
        yield return new Claim(ClaimTypes.Role, user.Role.ToString());
        yield return new Claim(DisplayNameType, display);
        if (!string.IsNullOrWhiteSpace(user.HomeDistrict) && user.HomeDistrict.Length <= 64)
            yield return new Claim(HomeDistrictType, user.HomeDistrict.Trim());
        if (!string.IsNullOrWhiteSpace(user.AvatarUrl) && user.AvatarUrl.Length <= 256)
            yield return new Claim(AvatarPathType, user.AvatarUrl);
        if (!user.IsActive)
        {
            yield return new Claim(SuspendedOnlyType, "1");
            if (!string.IsNullOrWhiteSpace(user.DeactivationReason))
                yield return new Claim(DeactivationReasonType, user.DeactivationReason.Trim());
        }
    }

    public static bool IsSuspendedOnly(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && user.HasClaim(c => c.Type == SuspendedOnlyType && c.Value == "1");

    public static string? DeactivationReason(ClaimsPrincipal user) =>
        user.FindFirst(DeactivationReasonType)?.Value;

    public static string PanelName(ClaimsPrincipal user)
    {
        var custom = user.FindFirst(DisplayNameType)?.Value;
        if (!string.IsNullOrWhiteSpace(custom)) return custom;
        return user.Identity?.Name ?? string.Empty;
    }

    public static string? AvatarPath(ClaimsPrincipal user) =>
        user.FindFirst(AvatarPathType)?.Value;

    public static string? HomeDistrict(ClaimsPrincipal user) =>
        user.FindFirst(HomeDistrictType)?.Value;
}