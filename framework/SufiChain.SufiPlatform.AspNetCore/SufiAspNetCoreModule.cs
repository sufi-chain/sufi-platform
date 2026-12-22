using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.AspNetCore.Auditing;
using SufiChain.SufiPlatform.AspNetCore.DataProtection;
using Volo.Abp;
using Volo.Abp.AspNetCore;
using Volo.Abp.AspNetCore.Auditing;
using Volo.Abp.AspNetCore.Uow;
using Volo.Abp.Auditing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.AspNetCore;

[DependsOn(typeof(AbpAspNetCoreModule))]
public class SufiAspNetCoreModule : AbpModule
{
    private IServiceProvider? _applicationServices;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSufiPublicRateLimiter();
        context.Services.AddHostedService<SufiDataProtectionRingStartupLogger>();

        // Replace default AuditingInterceptor so app service calls are audited even when
        // invoked via interface (method.DeclaringType would be the interface, which doesn't
        // implement IAuditingEnabled — SufiAuditingInterceptor also checks the target type).
        context.Services.Replace(
            ServiceDescriptor.Transient<AuditingInterceptor, SufiAuditingInterceptor>());

        context.Services.Replace(
            ServiceDescriptor.Transient<Volo.Abp.AspNetCore.Auditing.AbpAuditingMiddleware, SufiAuditingMiddleware>());

        // HTTP method filter: default blacklist GET/HEAD. Hosts can override via Configure<SufiAuditingHttpMethodFilterOptions>.
        Configure<SufiAuditingHttpMethodFilterOptions>(_ => { });

        // Exclude Blazor Server SignalR circuit from auditing to avoid OperationCanceledException
        // when the circuit is torn down during tenant switch (forceLoad) or page navigation.
        Configure<AbpAspNetCoreAuditingOptions>(options =>
        {
            options.IgnoredUrls.AddIfNotContains("/_blazor");
        });

        // AbpUnitOfWorkMiddleware skips only Razor endpoints that carry RootComponentMetadata.
        // The interactive circuit is /_blazor and stays inside that middleware until the socket
        // closes. One reserved unit of work then shares a DbContext across concurrent circuit
        // calls (the structures page never leaves its loading state) and commits in-circuit
        // saves only when the socket ends, so a refresh rolls them back.
        Configure<AbpAspNetCoreUnitOfWorkOptions>(options =>
        {
            options.IgnoredUrls.AddIfNotContains("/_blazor");
        });

        Configure<AbpAuditingOptions>(options =>
        {
            options.Contributors.Add(new SufiAuditLogFallbackContributor());

            // Force logging of Blazor Server direct in-process calls (e.g. delete, copy, move),
            // but only when the action is NOT a blacklisted HTTP method (e.g. GET).
            // Otherwise we'd bypass the GET filter and log read operations.
            options.AlwaysLogSelectors.Add(auditInfo =>
            {
                if (auditInfo.Actions?.Count == 0)
                    return Task.FromResult(false);
                var hasAuditableAction = auditInfo.Actions!.Any(a =>
                    a.ServiceName != null &&
                    (a.ServiceName.EndsWith("AppService") || a.ServiceName.EndsWith("Controller")));
                if (!hasAuditableAction)
                    return Task.FromResult(false);

                var filter = _applicationServices?
                    .GetService<IOptions<SufiAuditingHttpMethodFilterOptions>>()
                    ?.Value ?? new SufiAuditingHttpMethodFilterOptions();
                var first = auditInfo.Actions!.FirstOrDefault();
                var effectiveMethod = first?.MethodName != null
                    ? SufiAuditHttpMethod.InferFromMethodName(first.MethodName)
                    : auditInfo.HttpMethod ?? "Invoke";
                return Task.FromResult(SufiAuditHttpMethod.ShouldAudit(effectiveMethod, filter));
            });
        });
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        _applicationServices = context.ServiceProvider;
    }
}
