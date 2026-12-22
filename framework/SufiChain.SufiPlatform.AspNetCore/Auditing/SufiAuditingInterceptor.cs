using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.Aspects;
using Volo.Abp.Auditing;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DynamicProxy;

namespace SufiChain.SufiPlatform.AspNetCore.Auditing;

/// <summary>
/// Fixes audit logging for Blazor Server and other non-HTTP app service calls.
/// ABP's AuditingHelper.ShouldSaveAudit uses method.DeclaringType, which for interface methods
/// returns the interface (e.g. ILocalizationTextAppService). Interfaces don't implement
/// IAuditingEnabled — only the implementation class does — so ShouldSaveAudit returns false
/// and no audit logs are created. This interceptor also checks the target implementation type.
/// </summary>
public class SufiAuditingInterceptor : AuditingInterceptor, ITransientDependency
{
    public SufiAuditingInterceptor(IServiceScopeFactory serviceScopeFactory)
        : base(serviceScopeFactory)
    {
    }

    protected override bool ShouldIntercept(
        IAbpMethodInvocation invocation,
        AbpAuditingOptions options,
        IAuditingHelper auditingHelper)
    {
        if (base.ShouldIntercept(invocation, options, auditingHelper))
        {
            return true;
        }

        if (!options.IsEnabled)
        {
            return false;
        }

        if (AbpCrossCuttingConcerns.IsApplied(invocation.TargetObject, AbpCrossCuttingConcerns.Auditing))
        {
            return false;
        }

        // Base returned false — often because method.DeclaringType is the interface.
        // Re-evaluate the implementation method so [DisableAuditing] and type defaults still apply.
        var implementationMethod = GetImplementationMethod(invocation);
        return auditingHelper.ShouldSaveAudit(
            implementationMethod,
            ignoreIntegrationServiceAttribute: options.IsEnabledForIntegrationServices);
    }

    private static MethodInfo GetImplementationMethod(IAbpMethodInvocation invocation)
    {
        var targetType = invocation.TargetObject?.GetType();
        if (targetType == null)
        {
            return invocation.Method;
        }

        var parameterTypes = invocation.Method.GetParameters()
            .Select(parameter => parameter.ParameterType)
            .ToArray();

        return targetType.GetMethod(
                   invocation.Method.Name,
                   BindingFlags.Instance | BindingFlags.Public,
                   binder: null,
                   types: parameterTypes,
                   modifiers: null)
               ?? invocation.Method;
    }
}
