using SufiChain.SufiPlatform.SufiWorks.Projects;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Budgets;

public static class HelpDeskBudgetProjectFilter
{
    public static List<HelpDeskProject> Select(
        IEnumerable<HelpDeskProject> projects,
        HelpDeskProjectAccessScope scope,
        IReadOnlySet<Guid> projectsWithBudget)
    {
        return projects
            .WhereAllowed(scope, project => (Guid?)project.Id)
            .Where(project => projectsWithBudget.Contains(project.Id))
            .OrderBy(project => project.Name)
            .ToList();
    }

    public static List<HelpDeskProject> Choices(
        IEnumerable<HelpDeskProject> projects,
        HelpDeskProjectAccessScope scope)
    {
        return projects
            .WhereAllowed(scope, project => (Guid?)project.Id)
            .OrderBy(project => project.Name)
            .ToList();
    }
}
