namespace SufiChain.SufiPlatform.HelpDesk.Projects;

/// <summary>
/// The signed-in person used to evaluate project access grants.
/// Organization unit ids are the units the user is a member of.
/// </summary>
public sealed class HelpDeskProjectAccessActor
{
    public bool IsAuthenticated { get; init; }

    /// <summary>
    /// True when the caller may open every project.
    /// This follows the HelpDesk all-projects permission, not a role name.
    /// </summary>
    public bool IsAdministrator { get; init; }

    public Guid? UserId { get; init; }

    public IReadOnlyCollection<Guid> RoleIds { get; init; } = [];

    public IReadOnlyCollection<Guid> OrganizationUnitIds { get; init; } = [];

    public static HelpDeskProjectAccessActor Anonymous { get; } = new();

    public static HelpDeskProjectAccessActor Administrator(Guid userId) => new()
    {
        IsAuthenticated = true,
        IsAdministrator = true,
        UserId = userId
    };
}
