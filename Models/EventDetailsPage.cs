namespace CampusEvents.Models;
public sealed record EventDetailsPage(CampusEvent Entry, int Available, bool Registered, bool CanRegister);
