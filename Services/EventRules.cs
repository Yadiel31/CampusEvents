using CampusEvents.Models;

namespace CampusEvents.Services;

public enum RegistrationDecision { Allowed, NotOpen, Duplicate, Full }

public static class EventRules
{
    public static RegistrationDecision Registration(EventStatus status, DateTimeOffset startsAt,
        DateTimeOffset now, int capacity, int count, bool alreadyRegistered)
    {
        if (status != EventStatus.Published || startsAt <= now) return RegistrationDecision.NotOpen;
        if (alreadyRegistered) return RegistrationDecision.Duplicate;
        return count >= capacity ? RegistrationDecision.Full : RegistrationDecision.Allowed;
    }

    public static bool CanPublish(EventStatus status, DateTimeOffset startsAt, DateTimeOffset now) =>
        status == EventStatus.Draft && startsAt > now;

    public static bool CanCancel(EventStatus status, DateTimeOffset startsAt, DateTimeOffset now) =>
        status == EventStatus.Published && startsAt > now;

    public static bool CanDelete(EventStatus status, int registrationCount) =>
        status == EventStatus.Draft && registrationCount == 0;
}
