namespace KampusEtkinlik.ViewModels;

public sealed record CampusEventView(
    int Id,
    string Title,
    string Description,
    string Location,
    int ClubId,
    string ClubName,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    int Remaining,
    bool Joined)
{
    private static readonly TimeZoneInfo CampusTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public DateTime StartsAt => TimeZoneInfo.ConvertTimeFromUtc(StartsAtUtc, CampusTime);
    public DateTime EndsAt => TimeZoneInfo.ConvertTimeFromUtc(EndsAtUtc, CampusTime);
}
