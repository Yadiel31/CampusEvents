using System.Data;
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Controllers;

public sealed record AdminPage(IReadOnlyList<EventRecord> Events, IReadOnlyList<Category> Categories, int Page, int Pages);
public sealed record OrganizerLookup(string Id, string Email, bool Organizer);

[Authorize(Roles = "Administrator")]
[AutoValidateAntiforgeryToken]
public sealed class AdminController(CampusDbContext db, UserManager<ApplicationUser> users, TimeProvider clock) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default)
    {
        const int size = 10;
        int pages = Math.Max(1, (int)Math.Ceiling(await db.Events.CountAsync(ct) / (double)size));
        page = Math.Clamp(page, 1, pages);
        var events = await db.Events.AsNoTracking().Include(e => e.Organizer).OrderBy(e => e.StartsAt)
            .ThenBy(e => e.Id).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return View(new AdminPage(events, await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct), page, pages));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var entry = await db.Events.FromSqlInterpolated(
            $"SELECT * FROM [Events] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id}").SingleOrDefaultAsync(ct);
        if (entry is null) return NotFound();
        if (!EventRules.CanCancel(entry.Status, entry.StartsAt, clock.GetUtcNow()))
            return Notice("Only future published events can be cancelled.");
        entry.Status = EventStatus.Cancelled;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Notice("Event cancelled.");
    }

    [HttpGet]
    public async Task<IActionResult> Organizer(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return RedirectToAction(nameof(Index));
        var user = await users.FindByEmailAsync(email.Trim());
        if (user is null) return Notice("No matching account.");
        return View(new OrganizerLookup(user.Id, user.Email!, await users.IsInRoleAsync(user, "Organizer")));
    }

    [HttpPost]
    public async Task<IActionResult> OrganizerRole(string id, bool grant)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        var current = await users.IsInRoleAsync(user, "Organizer");
        if (current == grant) return Notice("No change needed.");
        var result = grant ? await users.AddToRoleAsync(user, "Organizer") : await users.RemoveFromRoleAsync(user, "Organizer");
        if (!result.Succeeded) return Notice("Could not change the organizer role.");
        await users.UpdateSecurityStampAsync(user);
        return Notice(grant ? "Organizer access granted." : "Organizer access removed.");
    }

    [HttpPost]
    public async Task<IActionResult> SaveCategory(int? id, string? name, CancellationToken ct)
    {
        name = name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 80)
            return Notice("Category name must contain 1–80 characters.");
        var normalized = name.ToUpperInvariant();
        if (await db.Categories.AnyAsync(c => c.NormalizedName == normalized && c.Id != id, ct))
            return Notice("That category already exists.");
        Category? category;
        if (id is int existingId)
        {
            category = await db.Categories.FindAsync([existingId], ct);
            if (category is null) return NotFound();
        }
        else
        {
            category = new Category();
            db.Categories.Add(category);
        }
        category.Name = name;
        category.NormalizedName = normalized;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        { return Notice("That category already exists."); }
        return Notice("Category saved.");
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCategory(int id, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([id], ct);
        if (category is null) return NotFound();
        if (await db.Events.AnyAsync(e => e.CategoryId == id, ct))
            return Notice("A category assigned to events cannot be deleted.");
        db.Categories.Remove(category);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 547 })
        { return Notice("A category assigned to events cannot be deleted."); }
        return Notice("Category deleted.");
    }

    private IActionResult Notice(string message)
    { TempData["Notice"] = message; return RedirectToAction(nameof(Index)); }
}
