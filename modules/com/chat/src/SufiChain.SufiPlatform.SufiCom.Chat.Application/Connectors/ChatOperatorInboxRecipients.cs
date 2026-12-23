using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels;

/// <summary>
/// Users granted the operator inbox permission, including users who receive it through a role.
/// </summary>
public class ChatOperatorInboxRecipients : ITransientDependency
{
    public const string UserProvider = "U";
    public const string RoleProvider = "R";

    private readonly IPermissionGrantRepository _grants;
    private readonly IIdentityUserRepository _users;

    public ChatOperatorInboxRecipients(
        IPermissionGrantRepository grants,
        IIdentityUserRepository users)
    {
        _grants = grants;
        _users = users;
    }

    public virtual async Task<IReadOnlyList<Guid>> GetAsync(CancellationToken cancellationToken = default)
    {
        var grants = await _grants.GetListAsync(cancellationToken: cancellationToken);
        var users = new List<Guid>();
        foreach (var grant in grants.Where(item => item.Name == ChatPermissions.Inbox.Operator))
        {
            if (grant.ProviderName == UserProvider)
            {
                AddUser(users, grant.ProviderKey);
                continue;
            }

            if (grant.ProviderName != RoleProvider || string.IsNullOrWhiteSpace(grant.ProviderKey))
            {
                continue;
            }

            var roleUsers = await _users.GetListByNormalizedRoleNameAsync(
                grant.ProviderKey.ToUpperInvariant(),
                includeDetails: false,
                cancellationToken);
            foreach (var user in roleUsers)
            {
                AddUser(users, user.Id.ToString("D"));
            }
        }

        return users;
    }

    private static void AddUser(List<Guid> users, string? key)
    {
        if (Guid.TryParse(key, out var userId) && userId != Guid.Empty && !users.Contains(userId))
        {
            users.Add(userId);
        }
    }
}
