namespace EventManagement.Application.Common;

/// <summary>The authenticated caller, resolved from JWT claims by the API layer.</summary>
public sealed record CurrentUser(Guid Id, bool IsAdmin, bool IsOrganiser)
{
    public bool CanManageEvents => IsAdmin || IsOrganiser;
}
