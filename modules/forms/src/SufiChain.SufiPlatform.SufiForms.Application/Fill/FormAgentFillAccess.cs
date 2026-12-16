using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiForms;
using SufiChain.SufiPlatform.SufiForms.Features;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using SufiChain.SufiPlatform.SufiForms.Settings;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiForms.Fill;

public interface IFormAgentFillAccess
{
    Task EnsureAsync(string permission);
}

/// <summary>
/// Agent fill needs the host feature and the tenant setting. Both default so fill stays off until a tenant turns the setting on.
/// </summary>
public class FormAgentFillAccess : IFormAgentFillAccess, ITransientDependency
{
    private readonly IFeatureChecker _features;
    private readonly IPermissionChecker _permissions;
    private readonly ISettingProvider _settings;

    public FormAgentFillAccess(IFeatureChecker features, IPermissionChecker permissions, ISettingProvider settings)
    {
        _features = features;
        _permissions = permissions;
        _settings = settings;
    }

    public virtual async Task EnsureAsync(string permission)
    {
        if (!await _features.IsEnabledAsync(SufiFormsFeatures.AgentFill)
            || !await SettingOnAsync())
        {
            throw new BusinessException(SufiFormsErrorCodes.AgentFillDisabled);
        }

        if (!await _permissions.IsGrantedAsync(permission))
        {
            throw new AbpAuthorizationException(SufiFormsPermissions.GroupName + ":" + permission);
        }
    }

    private async Task<bool> SettingOnAsync()
    {
        var raw = await _settings.GetOrNullAsync(SufiFormsSettings.AgentFillEnabled);
        return string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase) || raw == "1";
    }
}
