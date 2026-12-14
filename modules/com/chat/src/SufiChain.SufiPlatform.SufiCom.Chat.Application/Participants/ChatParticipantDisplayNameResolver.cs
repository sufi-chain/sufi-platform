using SufiChain.SufiPlatform.Identity.Integration;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Participants;

public interface IChatParticipantDisplayNameResolver
{
    Task<string?> ResolveAsync(Guid userId);
}

/// <summary>
/// Resolves participant display names via Identity's user IntegrationService.
/// </summary>
public class ChatParticipantDisplayNameResolver : IChatParticipantDisplayNameResolver, ITransientDependency
{
    protected IIdentityUserIntegrationService UserIntegrationService { get; }

    public ChatParticipantDisplayNameResolver(IIdentityUserIntegrationService userIntegrationService)
    {
        UserIntegrationService = userIntegrationService;
    }

    public virtual async Task<string?> ResolveAsync(Guid userId)
    {
        var user = await UserIntegrationService.FindByIdAsync(userId);
        if (user == null)
        {
            return null;
        }

        var displayName = $"{user.Name} {user.Surname}".Trim();
        return displayName.IsNullOrWhiteSpace()
            ? user.UserName
            : displayName;
    }
}
