namespace SufiChain.SufiPlatform.SufiWorks.Ai;

/// <summary>
/// Resolves the effective AI binding for HelpDesk features.
/// </summary>
public interface IHelpDeskAiWorkspaceResolver
{
    Task<HelpDeskAiBindingResultDto> ResolveAsync(
        Guid? projectId,
        HelpDeskAiWorkspacePurpose purpose,
        CancellationToken cancellationToken = default);
}
