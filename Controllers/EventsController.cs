using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Controllers;

public sealed class EventsController(EventCatalog sample, CampusDatabaseState database,
    CampusDbContext db, TimeProvider clock, UserManager<ApplicationUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? category, int page = 1, CancellationToken ct = default)
    {
        if (!database.Configured) return View(sample.Browse(q, category, page));
        q = q?.Trim();
        category = category?.Trim();
        var now = clock.GetUtcNow();
        var published = db.Events.AsNoTracking().Where(e => e.Status == EventStatus.Published && e.StartsAt > now);
        var categories = await db.Categories.AsNoTracking().OrderBy(c => c.Name).Select(c => c.Name).ToArrayAsync(ct);
        if (!string.IsNullOrEmpty(q))
            published = published.Where(e => e.Title.Contains(q) || e.Description.Contains(q));
        if (!string.IsNullOrEmpty(category))
        {
            var normalized = category.ToUpperInvariant();
            published = published.Where(e => e.Category.NormalizedName == normalized);
        }
        const int pageSize = 10;
        var count = await published.CountAsync(ct);
        var pages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize));
        page = Math.Clamp(page, 1, pages);
        var entries = await published.OrderBy(e => e.StartsAt).ThenBy(e => e.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(e => new CampusEvent(e.Id, e.Title, e.Description, e.Category.Name, e.Location,
                e.StartsAt, e.EndsAt, e.Capacity, e.Status)).ToArrayAsync(ct);
        return View(new CatalogPage(entries, categories, q, category, page, pages));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        if (!database.Configured)
        {
            var entry = sample.Find(id);
            return entry is null ? NotFound() : View(new EventDetailsPage(entry, entry.Capacity, false, false));
        }
        var userId = users.GetUserId(User);
        var admin = User.IsInRole("Administrator");
        var organizer = User.IsInRole("Organizer");
        var data = await db.Events.AsNoTracking()
            .Where(e => e.Id == id && (e.Status != EventStatus.Draft ||
                admin || (organizer && e.OrganizerId == userId)))
            .Select(e => new
            {
                Entry = new CampusEvent(e.Id, e.Title, e.Description, e.Category.Name, e.Location,
                    e.StartsAt, e.EndsAt, e.Capacity, e.Status),
                Count = e.Registrations.Count,
                Registered = userId != null && e.Registrations.Any(r => r.ParticipantId == userId)
            }).SingleOrDefaultAsync(ct);
        if (data is null) return NotFound();
        var eligible = EventRules.Registration(data.Entry.Status, data.Entry.StartsAt, clock.GetUtcNow(),
            data.Entry.Capacity, data.Count, data.Registered) == RegistrationDecision.Allowed;
        return View(new EventDetailsPage(data.Entry, Math.Max(0, data.Entry.Capacity - data.Count),
            data.Registered, eligible && User.IsInRole("Participant")));
    }
}
