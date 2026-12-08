using System.Data;
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Services;

public enum ReserveResult { Reserved, NotFound, NotOpen, AlreadyRegistered, Full, Retry }

public sealed class RegistrationService(CampusDbContext db, TimeProvider clock)
{
    public async Task<ReserveResult> ReserveAsync(int eventId, string participantId, CancellationToken ct)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
            // All writes that affect event availability should take this same event lock first.
            var entry = await db.Events.FromSqlInterpolated(
                $"SELECT * FROM [Events] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {eventId}")
                .SingleOrDefaultAsync(ct);
            if (entry is null || entry.Status == EventStatus.Draft) return ReserveResult.NotFound;
            var roster = db.Registrations.Where(r => r.EventId == eventId);
            var duplicate = await roster.AnyAsync(r => r.ParticipantId == participantId, ct);
            var count = await roster.CountAsync(ct);
            var now = clock.GetUtcNow();
            var result = EventRules.Registration(entry.Status, entry.StartsAt, now, entry.Capacity, count, duplicate);
            if (result != RegistrationDecision.Allowed)
                return result switch
                {
                    RegistrationDecision.Duplicate => ReserveResult.AlreadyRegistered,
                    RegistrationDecision.Full => ReserveResult.Full,
                    _ => ReserveResult.NotOpen
                };
            db.Registrations.Add(new EventRegistration
            { EventId = eventId, ParticipantId = participantId, RegisteredAt = now });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return ReserveResult.Reserved;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            db.ChangeTracker.Clear();
            return ReserveResult.AlreadyRegistered;
        }
        catch (SqlException ex) when (ex.Number == 1205)
        {
            db.ChangeTracker.Clear();
            return ReserveResult.Retry;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 1205 })
        {
            db.ChangeTracker.Clear();
            return ReserveResult.Retry;
        }
    }

    public async Task<bool> CancelAsync(int eventId, string participantId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var entry = await db.Events.FromSqlInterpolated(
            $"SELECT * FROM [Events] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {eventId}").SingleOrDefaultAsync(ct);
        if (entry is null) return false;
        var reservation = await db.Registrations.FindAsync([eventId, participantId], ct);
        if (reservation is null) return false;
        db.Registrations.Remove(reservation);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }
}
