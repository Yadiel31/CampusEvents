namespace CampusEvents.Models;

public enum EventStatus { Draft, Published, Cancelled }

public record CampusEvent(int Id, string Title, string Description, string Category,
    string Location, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity,
    EventStatus Status);