using SufiChain.SufiPlatform.HelpDesk.Projects;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

/// <summary>
/// Which projects a caller may see or start intake on.
/// A project with no matching grant is visible to administrators only.
/// HelpDesk has no project setting that marks a project public for intake.
/// The knowledge-base public flag is not that setting, so it is ignored here.
/// An anonymous caller is not an administrator and matches no grant.
/// </summary>
public static class TicketIntakeProjectAccess
{
    public static IReadOnlyList<HelpDeskProject> Visible(
        bool isAdministrator,
        HelpDeskProjectAccessActor? actor,
        IEnumerable<HelpDeskProjectAccessGrant>? grants,
        IEnumerable<HelpDeskProject> projects)
    {
        if (isAdministrator)
        {
            return projects.ToList();
        }

        var granted = GrantedProjectIds(actor, grants);
        return projects.Where(project => granted.Contains(project.Id)).ToList();
    }

    public static bool Allows(
        bool isAdministrator,
        HelpDeskProjectAccessActor? actor,
        IEnumerable<HelpDeskProjectAccessGrant>? grants,
        Guid projectId)
    {
        if (projectId == Guid.Empty)
        {
            return false;
        }

        if (isAdministrator)
        {
            return true;
        }

        return GrantedProjectIds(actor, grants).Contains(projectId);
    }

    private static HashSet<Guid> GrantedProjectIds(
        HelpDeskProjectAccessActor? actor,
        IEnumerable<HelpDeskProjectAccessGrant>? grants)
    {
        var ids = new HashSet<Guid>();
        if (actor is not { IsAuthenticated: true, IsAdministrator: false } || grants == null)
        {
            return ids;
        }

        foreach (var grant in grants)
        {
            if (grant.Matches(actor))
            {
                ids.Add(grant.ProjectId);
            }
        }

        return ids;
    }
}
