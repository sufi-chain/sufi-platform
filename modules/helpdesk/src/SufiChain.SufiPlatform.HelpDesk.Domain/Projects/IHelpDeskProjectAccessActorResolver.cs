namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public interface IHelpDeskProjectAccessActorResolver
{
    Task<HelpDeskProjectAccessActor> ResolveAsync(CancellationToken cancellationToken = default);
}
