using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Budgets;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks;

public class HelpDeskBudgetProjectFilterTests
{
    [Fact]
    public void A_project_without_a_saved_budget_is_omitted()
    {
        var funded = new HelpDeskProject(Guid.NewGuid(), "Funded", "funded");
        var plain = new HelpDeskProject(Guid.NewGuid(), "Plain", "plain");

        var selected = HelpDeskBudgetProjectFilter.Select(
            [plain, funded],
            HelpDeskProjectAccessScope.Unrestricted,
            new HashSet<Guid> { funded.Id });

        selected.ShouldBe([funded]);
    }

    [Fact]
    public void A_project_outside_the_user_access_is_omitted()
    {
        var allowed = new HelpDeskProject(Guid.NewGuid(), "Allowed", "allowed");
        var hidden = new HelpDeskProject(Guid.NewGuid(), "Hidden", "hidden");

        var selected = HelpDeskBudgetProjectFilter.Select(
            [allowed, hidden],
            HelpDeskProjectAccessScope.Restricted([allowed.Id]),
            new HashSet<Guid> { allowed.Id, hidden.Id });

        selected.ShouldBe([allowed]);
    }

    [Fact]
    public void A_choice_includes_a_project_that_has_no_budget_yet()
    {
        var funded = new HelpDeskProject(Guid.NewGuid(), "Funded", "funded");
        var plain = new HelpDeskProject(Guid.NewGuid(), "Plain", "plain");
        var hidden = new HelpDeskProject(Guid.NewGuid(), "Hidden", "hidden");

        var choices = HelpDeskBudgetProjectFilter.Choices(
            [hidden, plain, funded],
            HelpDeskProjectAccessScope.Restricted([plain.Id, funded.Id]));

        choices.Select(project => project.Name).ShouldBe(["Funded", "Plain"]);
    }
}
