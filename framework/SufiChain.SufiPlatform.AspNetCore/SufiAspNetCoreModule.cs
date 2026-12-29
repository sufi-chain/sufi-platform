using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.AspNetCore.Auditing;
using SufiChain.SufiPlatform.AspNetCore.DataProtection;
using Volo.Abp.AspNetCore;
using Volo.Abp.AspNetCore.Auditing;
using Volo.Abp.AspNetCore.Uow;
using Volo.Abp.Auditing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.AspNetCore;

[DependsOn(typeof(AbpAspNetCoreModule))]
public class SufiAspNetCoreModule : AbpModule
{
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

        context.Services.ConfigureOptions<SufiAuditingOptionsConfigurator>();
    }
}
