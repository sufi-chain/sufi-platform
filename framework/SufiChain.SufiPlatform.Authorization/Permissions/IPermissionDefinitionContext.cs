using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.Authorization.Permissions;

public interface IPermissionDefinitionContext
{
    PermissionGroupDefinition AddGroup(string name, ILocalizableString? displayName = null);

    PermissionGroupDefinition GetGroup(string name);

    PermissionGroupDefinition? GetGroupOrNull(string name);

    PermissionDefinition? GetPermissionOrNull(string name);

    void RemoveGroup(string name);
}
