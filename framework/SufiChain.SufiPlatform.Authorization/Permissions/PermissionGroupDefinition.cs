using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.Authorization.Permissions;

public class PermissionGroupDefinition
{
    protected Volo.Abp.Authorization.Permissions.PermissionGroupDefinition Inner { get; }

    public PermissionGroupDefinition(Volo.Abp.Authorization.Permissions.PermissionGroupDefinition inner)
    {
        Inner = inner;
    }

    public virtual PermissionDefinition AddPermission(
        string name,
        ILocalizableString? displayName = null,
        MultiTenancySides multiTenancySide = MultiTenancySides.Both,
        bool isEnabled = true)
    {
        return new PermissionDefinition(Inner.AddPermission(name, displayName, multiTenancySide, isEnabled));
    }

    public virtual PermissionDefinition? GetPermissionOrNull(string name)
    {
        var permission = Inner.GetPermissionOrNull(name);
        return permission == null ? null : new PermissionDefinition(permission);
    }
}
