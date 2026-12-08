using CampusEvents.Models;

namespace CampusEvents.Services;

public sealed class EventCatalog(TimeProvider clock)
{
    private static readonly TimeSpan CampusOffset = TimeSpan.FromHours(-4);

    private readonly CampusEvent[] events = Seed(clock.GetUtcNow().ToOffset(CampusOffset));

    private IEnumerable<CampusEvent> PublicEvents(DateTimeOffset now) =>
        events.Where(e => e.Status == EventStatus.Published && e.StartsAt > now);

    public CampusEvent? Find(int id) =>
        PublicEvents(clock.GetUtcNow()).FirstOrDefault(e => e.Id == id);

    public CatalogPage Browse(string? query, string? category, int page)
    {
        const int pageSize = 10;
        query = query?.Trim();
        category = category?.Trim();
        var available = PublicEvents(clock.GetUtcNow()).ToArray();
        var categories = available.Select(e => e.Category)
            .Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray();
        var filtered = available.Where(e =>
            (string.IsNullOrEmpty(query) || e.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
             || e.Description.Contains(query, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrEmpty(category) || string.Equals(e.Category, category, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(e => e.StartsAt).ThenBy(e => e.Id).ToArray();
        var pageCount = Math.Max(1, (filtered.Length + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, pageCount);
        return new(filtered.Skip((page - 1) * pageSize).Take(pageSize).ToArray(),
            categories, query, category, page, pageCount);
    }

    private static CampusEvent[] Seed(DateTimeOffset now)
    {
        var start = new DateTimeOffset(now.Date.AddDays(1).AddHours(10), now.Offset);
        CampusEvent[] initial = [
            new(1, "Resume Workshop", "Bring a draft and get feedback on your resume.",
                "Career", "Library, Room 201", start, start.AddHours(1), 25, EventStatus.Published),
            new(2, "Campus Coding Meetup", "Meet other students and work on a short coding challenge.",
                "Technology", "Computer Lab", start.AddDays(2), start.AddDays(2).AddHours(2), 30, EventStatus.Published),
            new(3, "Film Night", "Watch a film and discuss it with the campus film club.",
                "Arts", "Student Center", start.AddDays(3), start.AddDays(3).AddHours(2), 50, EventStatus.Published),
            new(4, "Planning Meeting", "An unpublished sample event.", "Career", "Library",
                start.AddDays(4), start.AddDays(4).AddHours(1), 10, EventStatus.Draft)
        ];
        var extra = Enumerable.Range(1, 10).Select(i => new CampusEvent(10 + i,
            $"Student Activity {i:00}", "A sample campus event for testing the catalogue.",
            "Student Life", "Student Center", start.AddDays(i + 5), start.AddDays(i + 5).AddHours(1),
            20, EventStatus.Published));
        return [.. initial, .. extra];
    }
}