namespace CampusEvents.Models;

public record CatalogPage(IReadOnlyList<CampusEvent> Events, IReadOnlyList<string> Categories,
    string? Query, string? Category, int Page, int PageCount);