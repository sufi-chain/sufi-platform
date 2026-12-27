namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public interface IHelpDeskProjectAccessActorResolver
{
    Task<HelpDeskProjectAccessActor> ResolveAsync(CancellationToken cancellationToken = default);
}
