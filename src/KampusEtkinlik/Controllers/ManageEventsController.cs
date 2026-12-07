using System.Security.Claims;
using KampusEtkinlik.Data;
using KampusEtkinlik.Models;
using KampusEtkinlik.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace KampusEtkinlik.Controllers;

[Authorize(Roles = "Admin,Producer")]
public sealed class ManageEventsController(CampusDbContext db) : Controller
{
    private static readonly TimeZoneInfo CampusTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token) =>
        View(await AccessibleEvents().AsNoTracking().Include(item => item.Club)
            .OrderBy(item => item.StartsAtUtc).ToListAsync(token));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken token)
    {
        var item = await AccessibleEvents().AsNoTracking().Include(item => item.Club)
            .Include(item => item.Registrations).ThenInclude(registration => registration.User)
            .SingleOrDefaultAsync(item => item.Id == id, token);
        return item is null ? NotFound() : View(item);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id, CancellationToken token)
    {
        if (id is null)
            return await EditView(new EventForm { Capacity = 30 }, token);

        var item = await AccessibleEvents().SingleOrDefaultAsync(item => item.Id == id, token);
        if (item is null)
            return NotFound();

        return await EditView(new EventForm
        {
            ClubId = item.ClubId,
            Title = item.Title,
            Description = item.Description,
            Location = item.Location,
            StartsAt = TimeZoneInfo.ConvertTimeFromUtc(item.StartsAtUtc, CampusTime),
            EndsAt = TimeZoneInfo.ConvertTimeFromUtc(item.EndsAtUtc, CampusTime),
            Capacity = item.Capacity
        }, token);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int? id, EventForm form, CancellationToken token)
    {
        var item = id is null ? new Event()
            : await AccessibleEvents().SingleOrDefaultAsync(item => item.Id == id, token);

        if (item is null)
            return NotFound();

        var isAdmin = User.IsInRole("Admin");
        int? clubId = isAdmin
            ? form.ClubId
            : await db.Users.Where(user => user.Id == CurrentUserId && user.RoleCode == "Producer")
                .Select(user => user.ClubId).SingleOrDefaultAsync(token);

        if (!isAdmin && id is not null && item.ClubId != clubId)
            return NotFound();

        if (clubId is null || !await db.Clubs.AnyAsync(club => club.Id == clubId, token))
        {
            if (!isAdmin)
                return Forbid();

            ModelState.AddModelError(nameof(form.ClubId), "Geçerli bir kulüp seç.");
        }

        var startsAtUtc = ToUtc(form.StartsAt, nameof(form.StartsAt));
        var endsAtUtc = ToUtc(form.EndsAt, nameof(form.EndsAt));
        if (startsAtUtc.HasValue && endsAtUtc.HasValue && endsAtUtc <= startsAtUtc)
            ModelState.AddModelError(nameof(form.EndsAt), "Bitiş başlangıçtan sonra olmalıdır.");

        if (!ModelState.IsValid)
            return await EditView(form, token);

        await using var transaction = await db.Database.BeginTransactionAsync(token);
        if (id is not null)
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM public.events WHERE id = {id.Value} FOR UPDATE", token);

        if (id is not null && form.Capacity <
            await db.Registrations.CountAsync(registration => registration.EventId == id, token))
        {
            ModelState.AddModelError(nameof(form.Capacity), "Kontenjan mevcut katılımcı sayısının altına düşürülemez.");
            return await EditView(form, token);
        }

        item.ClubId = clubId!.Value;
        item.Title = form.Title.Trim();
        item.Description = form.Description.Trim();
        item.Location = form.Location.Trim();
        item.StartsAtUtc = startsAtUtc!.Value;
        item.EndsAtUtc = endsAtUtc!.Value;
        item.Capacity = form.Capacity;
        if (id is null)
            db.Events.Add(item);

        try
        {
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "fk_events_clubs" })
        {
            await transaction.RollbackAsync(token);
            ModelState.AddModelError(nameof(form.ClubId), "Seçilen kulüp artık mevcut değil.");
            return await EditView(form, token);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken token)
    {
        var deleted = await AccessibleEvents().Where(item => item.Id == id).ExecuteDeleteAsync(token);
        return deleted == 0 ? NotFound() : RedirectToAction(nameof(Index));
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private DateTime? ToUtc(DateTime? value, string field)
    {
        if (value is null)
            return null;

        var local = DateTime.SpecifyKind(value.Value, DateTimeKind.Unspecified);
        if (local.Year is < 1900 or > 9998 || CampusTime.IsInvalidTime(local))
        {
            ModelState.AddModelError(field, "1900–9998 aralığında geçerli bir Türkiye tarihi ve saati gir.");
            return null;
        }

        var utc = TimeZoneInfo.ConvertTimeToUtc(local, CampusTime);
        return utc.AddTicks(-(utc.Ticks % TimeSpan.TicksPerSecond));
    }

    private IQueryable<Event> AccessibleEvents()
    {
        if (User.IsInRole("Admin"))
            return db.Events;

        var userId = CurrentUserId;
        return db.Events.Where(item => db.Users.Any(
            user => user.Id == userId && user.RoleCode == "Producer" && user.ClubId == item.ClubId));
    }

    private async Task<IActionResult> EditView(EventForm form, CancellationToken token)
    {
        if (User.IsInRole("Admin"))
            form.Clubs = await db.Clubs.AsNoTracking().OrderBy(club => club.Name)
                .Select(club => new SelectListItem(club.Name, club.Id.ToString())).ToListAsync(token);

        return View("Edit", form);
    }
}
