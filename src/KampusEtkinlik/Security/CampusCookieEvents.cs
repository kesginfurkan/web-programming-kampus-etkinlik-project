using System.Security.Claims;
using KampusEtkinlik.Data;
using KampusEtkinlik.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace KampusEtkinlik.Security;

public sealed class CampusCookieEvents(CampusDbContext db) : CookieAuthenticationEvents
{
    public static ClaimsPrincipal CreatePrincipal(User user) =>
        new(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim(ClaimTypes.Role, user.RoleCode)
        ], CookieAuthenticationDefaults.AuthenticationScheme));

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = int.TryParse(id, out var userId)
            ? await db.Users.AsNoTracking().SingleOrDefaultAsync(
                item => item.Id == userId, context.HttpContext.RequestAborted)
            : null;

        if (user is null)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
            return;
        }

        if (!string.Equals(context.Principal?.FindFirstValue(ClaimTypes.Role), user.RoleCode, StringComparison.Ordinal)
            || !string.Equals(context.Principal?.Identity?.Name, user.DisplayName, StringComparison.Ordinal))
        {
            context.ReplacePrincipal(CreatePrincipal(user));
            context.ShouldRenew = true;
        }
    }
}
