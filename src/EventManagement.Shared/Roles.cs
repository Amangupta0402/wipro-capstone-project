namespace EventManagement.Shared;

/// <summary>Role names used by JWT claims, [Authorize] attributes and the Blazor UI.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Organiser = "Organiser";
    public const string Participant = "Participant";
    public const string AdminOrOrganiser = Admin + "," + Organiser;

    public static readonly string[] All = [Admin, Organiser, Participant];
}
