using System.Security.Claims;
using KampusEtkinlik.Data;
using KampusEtkinlik.Models;
using KampusEtkinlik.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KampusEtkinlik.Controllers;

[Authorize(Roles = "Consumer")]
public sealed class EventsController(CampusDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token)
    {
        var now = DateTime.UtcNow;
        var upcoming = db.Events.Where(item => item.EndsAtUtc > now)
            .OrderBy(item => item.StartsAtUtc).ThenBy(item => item.Id);
        return View(await EventCards(upcoming).ToListAsync(token));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken token)
    {
        var item = await EventCards(db.Events.Where(item => item.Id == id)).SingleOrDefaultAsync(token);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost]
    public async Task<IActionResult> Participation(int id, [FromForm] bool? join, CancellationToken token)
    {
        if (!ModelState.IsValid || join is null)
            return BadRequest(new { message = "Geçerli bir katılım işlemi seç." });

        var userId = CurrentUserId;
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var lockedEvents = await db.Events
            .FromSqlInterpolated($"SELECT * FROM public.events WHERE id = {id} FOR UPDATE")
            .AsNoTracking().ToListAsync(token);
        var item = lockedEvents.SingleOrDefault();
        if (item is null)
            return NotFound(new { message = "Etkinlik artık mevcut değil." });

        var registration = await db.Registrations.FindAsync([id, userId], token);
        var count = await db.Registrations.CountAsync(entry => entry.EventId == id, token);
        var closed = item.StartsAtUtc <= DateTime.UtcNow;

        if (closed)
            return Conflict(new { message = "Etkinlik başladığı için katılım değiştirilemez.",
                joined = registration is not null, remaining = item.Capacity - count, closed });

        if (join.Value && registration is null)
        {
            if (count >= item.Capacity)
                return Conflict(new { message = "Etkinliğin kontenjanı doldu.",
                    joined = false, remaining = 0, closed });

            db.Registrations.Add(new Registration { EventId = id, UserId = userId });
            count++;
        }
        else if (!join.Value && registration is not null)
        {
            db.Registrations.Remove(registration);
            count--;
        }

        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        return Json(new
        {
            message = join.Value ? "Katılım kaydın oluşturuldu." : "Katılım kaydın iptal edildi.",
            joined = join.Value,
            remaining = item.Capacity - count,
            closed
        });
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private IQueryable<CampusEventView> EventCards(IQueryable<Event> events)
    {
        var userId = CurrentUserId;
        return events.AsNoTracking().Select(item => new CampusEventView(
            item.Id, item.Title, item.Description, item.Location, item.ClubId, item.Club.Name,
            item.StartsAtUtc, item.EndsAtUtc, item.Capacity - item.Registrations.Count,
            item.Registrations.Any(entry => entry.UserId == userId)));
    }
}
