using Microsoft.AspNetCore.Identity;

namespace CampusEvents.Models;

public sealed class ApplicationUser : IdentityUser;

public sealed class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string NormalizedName { get; set; } = "";
}

public sealed class EventRecord
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public int Capacity { get; set; }
    public EventStatus Status { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public string OrganizerId { get; set; } = "";
    public ApplicationUser Organizer { get; set; } = null!;
    public byte[] RowVersion { get; set; } = [];
    public ICollection<EventRegistration> Registrations { get; set; } = new List<EventRegistration>();
}

public sealed class EventRegistration
{
    public int EventId { get; set; }
    public EventRecord Event { get; set; } = null!;
    public string ParticipantId { get; set; } = "";
    public ApplicationUser Participant { get; set; } = null!;
    public DateTimeOffset RegisteredAt { get; set; }
}
