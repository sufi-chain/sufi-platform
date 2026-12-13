namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public static class HelpDeskProjectAccessEvaluator
{
    public static HelpDeskProjectAccessScope Evaluate(
        HelpDeskProjectAccessActor actor,
        IEnumerable<HelpDeskProjectAccessGrant> grants)
    {
        if (actor == null || !actor.IsAuthenticated || actor.IsAdministrator)
        {
            return HelpDeskProjectAccessScope.Unrestricted;
        }

        var projectIds = new HashSet<Guid>();
        if (grants != null)
        {
            foreach (var grant in grants)
            {
                if (grant.Matches(actor))
                {
                    projectIds.Add(grant.ProjectId);
                }
            }
        }

        return HelpDeskProjectAccessScope.Restricted(projectIds);
    }
}
