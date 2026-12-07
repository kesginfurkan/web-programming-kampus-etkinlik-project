using KampusEtkinlik.Data;
using KampusEtkinlik.Models;
using KampusEtkinlik.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace KampusEtkinlik.Controllers;

[Authorize(Roles = "Admin")]
public sealed class ClubsController(CampusDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token) =>
        View(await db.Clubs.AsNoTracking().OrderBy(club => club.Name).ToListAsync(token));

    [HttpGet]
    public async Task<IActionResult> Edit(int? id, CancellationToken token)
    {
        if (id is null)
            return View(new ClubForm());

        var club = await db.Clubs.FindAsync([id.Value], token);
        return club is null ? NotFound() : View(new ClubForm { Name = club.Name, Description = club.Description });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int? id, ClubForm form, CancellationToken token)
    {
        var club = id is null ? new Club() : await db.Clubs.FindAsync([id.Value], token);
        if (club is null)
            return NotFound();

        if (!ModelState.IsValid)
            return View(form);

        club.Name = form.Name.Trim();
        club.Description = form.Description.Trim();
        if (id is null)
            db.Clubs.Add(club);

        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "uq_clubs_name" })
        {
            ModelState.AddModelError(nameof(form.Name), "Bu adda bir kulüp zaten var.");
            return View(form);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken token)
    {
        var club = await db.Clubs.FindAsync([id], token);
        if (club is null)
            return NotFound();

        db.Clubs.Remove(club);
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            TempData["Error"] = "Bu kulübe bağlı etkinlik veya üretici olduğu için kulüp silinemedi.";
        }

        return RedirectToAction(nameof(Index));
    }
}
