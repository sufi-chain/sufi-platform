using SufiChain.SufiPlatform.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels;

/// <summary>
/// Users granted the operator inbox permission. Role grants are not expanded.
/// </summary>
public class ChatOperatorInboxRecipients : ITransientDependency
{
    public const string UserProvider = "U";

    private readonly IPermissionGrantRepository _grants;

    public ChatOperatorInboxRecipients(IPermissionGrantRepository grants)
    {
        _grants = grants;
    }

    public virtual async Task<IReadOnlyList<Guid>> GetAsync(CancellationToken cancellationToken = default)
    {
        var grants = await _grants.GetListAsync(cancellationToken: cancellationToken);
        var keys = grants
            .Where(grant => grant.Name == ChatPermissions.Inbox.Operator && grant.ProviderName == UserProvider)
            .Select(grant => grant.ProviderKey);

        var users = new List<Guid>();
        foreach (var key in keys)
        {
            if (Guid.TryParse(key, out var userId) && userId != Guid.Empty && !users.Contains(userId))
            {
                users.Add(userId);
            }
        }

        return users;
    }
}
