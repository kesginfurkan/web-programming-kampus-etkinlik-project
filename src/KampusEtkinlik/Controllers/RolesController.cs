using System.Security.Claims;
using KampusEtkinlik.Data;
using KampusEtkinlik.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace KampusEtkinlik.Controllers;

[Authorize(Roles = "Admin")]
public sealed class RolesController(CampusDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token) =>
        View(await db.Users.AsNoTracking().Include(user => user.Club)
            .OrderBy(user => user.DisplayName).ToListAsync(token));

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken token)
    {
        var user = await db.Users.FindAsync([id], token);
        if (user is null)
            return NotFound();

        return await EditView(new RoleForm { RoleCode = user.RoleCode, ClubId = user.ClubId }, user.DisplayName, token);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, RoleForm form, CancellationToken token)
    {
        var user = await db.Users.FindAsync([id], token);
        if (user is null)
            return NotFound();

        if (form.RoleCode is not ("Admin" or "Producer" or "Consumer"))
            ModelState.AddModelError(nameof(form.RoleCode), "Geçerli bir rol seç.");

        if (User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString() && form.RoleCode != "Admin")
            ModelState.AddModelError(nameof(form.RoleCode), "Kendi yönetici rolünü değiştiremezsin.");

        if (form.RoleCode == "Producer" && (form.ClubId is null ||
            !await db.Clubs.AnyAsync(club => club.Id == form.ClubId, token)))
            ModelState.AddModelError(nameof(form.ClubId), "Üretici için bir kulüp seç.");

        if (!ModelState.IsValid)
            return await EditView(form, user.DisplayName, token);

        user.RoleCode = form.RoleCode;
        user.ClubId = form.RoleCode == "Producer" ? form.ClubId : null;
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "fk_users_clubs" })
        {
            ModelState.AddModelError(nameof(form.ClubId), "Seçilen kulüp artık mevcut değil.");
            return await EditView(form, user.DisplayName, token);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> EditView(RoleForm form, string name, CancellationToken token)
    {
        form.DisplayName = name;
        form.Clubs = await db.Clubs.AsNoTracking().OrderBy(club => club.Name)
            .Select(club => new SelectListItem(club.Name, club.Id.ToString())).ToListAsync(token);
        return View("Edit", form);
    }
}
