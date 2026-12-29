using Microsoft.Extensions.Options;
using Volo.Abp.Auditing;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.AspNetCore.Auditing;

/// <summary>
/// Adds the fallback contributor and the selector that forces logging of direct in-process
/// calls (e.g. delete, copy, move) unless the effective HTTP method is filtered out.
/// </summary>
public class SufiAuditingOptionsConfigurator : IConfigureOptions<AbpAuditingOptions>, ITransientDependency
{
    private readonly SufiAuditingHttpMethodFilterOptions _methodFilter;

    public SufiAuditingOptionsConfigurator(IOptions<SufiAuditingHttpMethodFilterOptions> methodFilter)
    {
        _methodFilter = methodFilter.Value;
    }

    public void Configure(AbpAuditingOptions options)
    {
        options.Contributors.Add(new SufiAuditLogFallbackContributor());
        options.AlwaysLogSelectors.Add(ShouldAlwaysLogAsync);
    }

    private Task<bool> ShouldAlwaysLogAsync(AuditLogInfo auditInfo)
    {
        if (auditInfo.Actions is not { Count: > 0 } actions)
        {
            return Task.FromResult(false);
        }

        var hasAuditableAction = actions.Any(action =>
            action.ServiceName != null &&
            (action.ServiceName.EndsWith("AppService") || action.ServiceName.EndsWith("Controller")));
        if (!hasAuditableAction)
        {
            return Task.FromResult(false);
        }

        var first = actions[0];
        var effectiveMethod = first.MethodName != null
            ? SufiAuditHttpMethod.InferFromMethodName(first.MethodName)
            : auditInfo.HttpMethod ?? "Invoke";
        return Task.FromResult(SufiAuditHttpMethod.ShouldAudit(effectiveMethod, _methodFilter));
    }
}
