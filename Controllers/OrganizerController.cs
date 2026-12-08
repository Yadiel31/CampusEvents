using System.ComponentModel.DataAnnotations;
using System.Data;
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Controllers;

[Authorize(Roles = "Organizer,Administrator")]
[AutoValidateAntiforgeryToken]
public sealed class OrganizerController(CampusDbContext db, UserManager<ApplicationUser> users,
    TimeProvider clock) : Controller
{
    private static readonly TimeSpan Ast = TimeSpan.FromHours(-4);
    private string UserId => users.GetUserId(User)!;
    private IQueryable<EventRecord> Owned => db.Events.Where(e => e.OrganizerId == UserId);

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await Owned.AsNoTracking().Include(e => e.Category).Include(e => e.Registrations)
            .OrderBy(e => e.StartsAt).ThenBy(e => e.Id).ToListAsync(ct));

    [HttpGet]
    public Task<IActionResult> Create(CancellationToken ct) => Form(new(), "Create", ct);

    [HttpPost]
    public async Task<IActionResult> Create(EventInput input, CancellationToken ct)
    {
        await Validate(input, ct);
        if (!ModelState.IsValid) return await Form(input, "Create", ct);
        var entry = new EventRecord { OrganizerId = UserId, Status = EventStatus.Draft };
        Apply(entry, input);
        db.Events.Add(entry);
        await db.SaveChangesAsync(ct);
        TempData["Notice"] = "Draft created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var entry = await Owned.AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, ct);
        if (entry is null || entry.Status == EventStatus.Cancelled) return NotFound();
        return await Form(new EventInput
        {
            Id = id, Title = entry.Title, Description = entry.Description, Location = entry.Location,
            CategoryId = entry.CategoryId, Capacity = entry.Capacity,
            Starts = entry.StartsAt.ToOffset(Ast).DateTime, Ends = entry.EndsAt.ToOffset(Ast).DateTime
        }, "Edit", ct);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, EventInput input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var entry = await LockOwned(id, ct);
        if (entry is null || entry.Status == EventStatus.Cancelled) return NotFound();
        input.Id = id;
        await Validate(input, ct);
        if (entry.Status == EventStatus.Published && input.Capacity <
            await db.Registrations.CountAsync(r => r.EventId == id, ct))
            ModelState.AddModelError(nameof(input.Capacity), "Capacity cannot be less than current registrations.");
        if (!ModelState.IsValid) return await Form(input, "Edit", ct);
        Apply(entry, input);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["Notice"] = "Event updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost] public Task<IActionResult> Publish(int id, CancellationToken ct) => Change(id, "publish", ct);
    [HttpPost] public Task<IActionResult> Cancel(int id, CancellationToken ct) => Change(id, "cancel", ct);

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var entry = await Owned.AsNoTracking().SingleOrDefaultAsync(e => e.Id == id && e.Status == EventStatus.Draft, ct);
        return entry is null ? NotFound() : View(entry);
    }

    [HttpPost, ActionName("Delete")]
    public Task<IActionResult> DeleteConfirmed(int id, CancellationToken ct) => Change(id, "delete", ct);

    [HttpGet]
    public async Task<IActionResult> Roster(int id, CancellationToken ct)
    {
        var entry = await Owned.AsNoTracking().Include(e => e.Registrations)
            .ThenInclude(r => r.Participant).SingleOrDefaultAsync(e => e.Id == id, ct);
        return entry is null ? NotFound() : View(entry);
    }

    private async Task<IActionResult> Change(int id, string action, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var entry = await LockOwned(id, ct);
        if (entry is null) return NotFound();
        var now = clock.GetUtcNow();
        if (action == "publish" && EventRules.CanPublish(entry.Status, entry.StartsAt, now))
            entry.Status = EventStatus.Published;
        else if (action == "cancel" && EventRules.CanCancel(entry.Status, entry.StartsAt, now))
            entry.Status = EventStatus.Cancelled;
        else if (action == "delete" && EventRules.CanDelete(entry.Status,
            await db.Registrations.CountAsync(r => r.EventId == id, ct)))
            db.Events.Remove(entry);
        else
        {
            TempData["Notice"] = "The event is not eligible for that action.";
            return RedirectToAction(nameof(Index));
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["Notice"] = "Event updated.";
        return RedirectToAction(nameof(Index));
    }

    private Task<EventRecord?> LockOwned(int id, CancellationToken ct) => db.Events.FromSqlInterpolated(
        $"SELECT * FROM [Events] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id} AND [OrganizerId] = {UserId}")
        .SingleOrDefaultAsync(ct);

    private async Task<IActionResult> Form(EventInput input, string action, CancellationToken ct)
    {
        ViewData["FormAction"] = action;
        ViewBag.Categories = new SelectList(await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct), "Id", "Name");
        return View("Form", input);
    }

    private async Task Validate(EventInput input, CancellationToken ct)
    {
        if (input.Starts is DateTime a && input.Ends is DateTime b &&
            (a >= b || a.Year < 2000 || b.Year > 2100))
            ModelState.AddModelError(nameof(input.Ends), "End must be after start, with both dates within 2000–2100.");
        if (!await db.Categories.AnyAsync(c => c.Id == input.CategoryId, ct))
            ModelState.AddModelError(nameof(input.CategoryId), "Select an existing category.");
    }

    private static void Apply(EventRecord entry, EventInput input)
    {
        entry.Title = input.Title.Trim();
        entry.Description = input.Description.Trim();
        entry.Location = input.Location.Trim();
        entry.StartsAt = new DateTimeOffset(DateTime.SpecifyKind(input.Starts!.Value, DateTimeKind.Unspecified), Ast);
        entry.EndsAt = new DateTimeOffset(DateTime.SpecifyKind(input.Ends!.Value, DateTimeKind.Unspecified), Ast);
        entry.CategoryId = input.CategoryId;
        entry.Capacity = input.Capacity;
    }
}

public sealed class EventInput
{
    public int Id { get; set; }
    [Required, StringLength(160)] public string Title { get; set; } = "";
    [Required, StringLength(2000)] public string Description { get; set; } = "";
    [Required, StringLength(160)] public string Location { get; set; } = "";
    [Required] public DateTime? Starts { get; set; }
    [Required] public DateTime? Ends { get; set; }
    [Range(1, int.MaxValue)] public int CategoryId { get; set; }
    [Range(1, int.MaxValue)] public int Capacity { get; set; } = 25;
}

