using SufiChain.SufiPlatform.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

/// <summary>
/// Registers per-project settings tabs from HelpDesk suite modules (LiveChat, Ticketing, …)
/// without cross-module Blazor references in <c>HelpDesk.Blazor</c>.
/// Implementations are registered explicitly by each module's Blazor layer.
/// </summary>
public interface IProjectSettingsTabContributor
{
    Task ContributeAsync(ProjectSettingsTabContributorContext context);
}
