using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiForms;
using SufiChain.SufiPlatform.SufiForms.Features;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiForms.Fill;

public interface IFormAgentFillAccess
{
    Task EnsureAsync(string permission);
}

/// <summary>
/// Agent fill is a per-tenant feature, off until enabled. It is not a paid plan.
/// The caller still needs the form-record permission for the tool.
/// </summary>
public class FormAgentFillAccess : IFormAgentFillAccess, ITransientDependency
{
    private readonly IFeatureChecker _features;
    private readonly IPermissionChecker _permissions;

    public FormAgentFillAccess(IFeatureChecker features, IPermissionChecker permissions)
    {
        _features = features;
        _permissions = permissions;
    }

    public virtual async Task EnsureAsync(string permission)
    {
        if (!await _features.IsEnabledAsync(SufiFormsFeatures.AgentFill))
        {
            throw new BusinessException(SufiFormsErrorCodes.AgentFillDisabled);
        }

        if (!await _permissions.IsGrantedAsync(permission))
        {
            throw new AbpAuthorizationException(SufiFormsPermissions.GroupName + ":" + permission);
        }
    }
}
