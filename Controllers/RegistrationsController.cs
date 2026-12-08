using CampusEvents.Data;
using CampusEvents.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusEvents.Models;

namespace CampusEvents.Controllers;

[Authorize(Roles = "Participant")]
[AutoValidateAntiforgeryToken]
public sealed class RegistrationsController(CampusDbContext db, RegistrationService registrations,
    UserManager<ApplicationUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = users.GetUserId(User);
        if (userId is null) return Challenge();
        var roster = await db.Registrations.AsNoTracking().Include(r => r.Event)
            .Where(r => r.ParticipantId == userId).OrderBy(r => r.Event.StartsAt).ToListAsync(ct);
        return View(roster);
    }

    [HttpPost]
    public async Task<IActionResult> Reserve(int id, CancellationToken ct)
    {
        var userId = users.GetUserId(User);
        if (userId is null) return Challenge();
        var result = await registrations.ReserveAsync(id, userId, ct);
        if (result == ReserveResult.NotFound) return NotFound();
        TempData["Notice"] = result switch
        {
            ReserveResult.Reserved => "Your place is reserved.",
            ReserveResult.AlreadyRegistered => "You already have a place for this event.",
            ReserveResult.Full => "This event is full.",
            ReserveResult.Retry => "A competing update occurred. Try again.",
            _ => "This event is no longer accepting registrations."
        };
        return result == ReserveResult.Reserved
            ? RedirectToAction(nameof(Index))
            : RedirectToAction("Details", "Events", new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        var userId = users.GetUserId(User);
        if (userId is null) return Challenge();
        if (!await registrations.CancelAsync(id, userId, ct)) return NotFound();
        TempData["Notice"] = "Your registration was cancelled.";
        return RedirectToAction(nameof(Index));
    }
}
