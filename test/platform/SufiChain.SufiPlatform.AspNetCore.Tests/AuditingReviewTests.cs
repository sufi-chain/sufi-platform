using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.AspNetCore.Auditing;
using Volo.Abp.AspNetCore.WebClientInfo;
using Volo.Abp.Auditing;
using Volo.Abp.DynamicProxy;
using Xunit;

namespace SufiChain.SufiPlatform.AspNetCore.Tests;

public class AuditingReviewTests
{
    [Fact]
    public void Method_filter_blacklists_get_and_head_by_default()
    {
        var options = new SufiAuditingHttpMethodFilterOptions();
        SufiAuditHttpMethod.ShouldAudit("GET", options).ShouldBeFalse();
        SufiAuditHttpMethod.ShouldAudit("HEAD", options).ShouldBeFalse();
        SufiAuditHttpMethod.ShouldAudit("POST", options).ShouldBeTrue();
        SufiAuditHttpMethod.InferFromMethodName("DeleteItem").ShouldBe("DELETE");
        SufiAuditHttpMethod.InferFromMethodName("GetList").ShouldBe("GET");
        SufiAuditHttpMethod.ShouldApplyFilter(alwaysLogOnException: true, hasError: true).ShouldBeFalse();
        SufiAuditHttpMethod.ShouldApplyFilter(alwaysLogOnException: true, hasError: false).ShouldBeTrue();
    }

    [Fact]
    public void Fallback_contributor_fills_in_process_url_and_method()
    {
        var clientInfo = Substitute.For<IWebClientInfoProvider>();
        clientInfo.ClientIpAddress.Returns("203.0.113.10");
        var services = new ServiceCollection();
        services.AddSingleton(clientInfo);

        var auditInfo = new AuditLogInfo();
        auditInfo.Actions.Add(new AuditLogActionInfo
        {
            ServiceName = "DemoAppService",
            MethodName = "DeleteAsync"
        });

        new SufiAuditLogFallbackContributor().PostContribute(
            new AuditLogContributionContext(services.BuildServiceProvider(), auditInfo));

        auditInfo.Url.ShouldBe("DemoAppService.DeleteAsync");
        auditInfo.HttpMethod.ShouldBe("DELETE");
        auditInfo.ClientIpAddress.ShouldBe("203.0.113.10");
    }

    [Fact]
    public void Interceptor_audits_implementation_methods_and_honors_disable_and_global_switch()
    {
        var interceptor = new TestableSufiAuditingInterceptor();
        var helper = Substitute.For<IAuditingHelper>();
        var implementation = new DemoAppService();
        var interfaceMethod = typeof(IDemoAppService).GetMethod(nameof(IDemoAppService.DeleteAsync))!;
        var implementationMethod = typeof(DemoAppService).GetMethod(nameof(DemoAppService.DeleteAsync))!;

        helper.ShouldSaveAudit(interfaceMethod, Arg.Any<bool>(), Arg.Any<bool>()).Returns(false);
        helper.ShouldSaveAudit(implementationMethod, Arg.Any<bool>(), Arg.Any<bool>()).Returns(true);

        var invocation = Substitute.For<IAbpMethodInvocation>();
        invocation.Method.Returns(interfaceMethod);
        invocation.TargetObject.Returns(implementation);

        interceptor.InvokeShouldIntercept(invocation, new AbpAuditingOptions { IsEnabled = true }, helper)
            .ShouldBeTrue();

        interceptor.InvokeShouldIntercept(invocation, new AbpAuditingOptions { IsEnabled = false }, helper)
            .ShouldBeFalse();

        helper.ShouldSaveAudit(implementationMethod, Arg.Any<bool>(), Arg.Any<bool>()).Returns(false);
        interceptor.InvokeShouldIntercept(invocation, new AbpAuditingOptions { IsEnabled = true }, helper)
            .ShouldBeFalse();
    }

    [Fact]
    public void Module_does_not_build_a_second_service_provider()
    {
        var root = FindRepoRoot();
        var module = File.ReadAllText(Path.Combine(
            root,
            "framework/SufiChain.SufiPlatform.AspNetCore/SufiAspNetCoreModule.cs"));
        module.ShouldNotContain("BuildServiceProvider(");
        module.ShouldContain("ConfigureOptions<SufiAuditingOptionsConfigurator>");
    }

    [Fact]
    public async Task Always_log_selector_works_after_host_initialization_and_uses_the_configured_filter()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        await builder.AddApplicationAsync<SufiAspNetCoreModule>();
        builder.Services.Configure<SufiAuditingHttpMethodFilterOptions>(options =>
            options.BlacklistedHttpMethods.Add("DELETE"));
        await using var app = builder.Build();
        await app.InitializeApplicationAsync();

        var auditing = app.Services.GetRequiredService<IOptions<AbpAuditingOptions>>().Value;
        var selector = auditing.AlwaysLogSelectors.Single();

        (await selector(AuditFor("CreateAsync"))).ShouldBeTrue();
        (await selector(AuditFor("GetListAsync"))).ShouldBeFalse();
        (await selector(AuditFor("DeleteAsync"))).ShouldBeFalse();
        auditing.Contributors.OfType<SufiAuditLogFallbackContributor>().Count().ShouldBe(1);
    }

    private static AuditLogInfo AuditFor(string methodName)
    {
        var auditInfo = new AuditLogInfo();
        auditInfo.Actions.Add(new AuditLogActionInfo { ServiceName = "DemoAppService", MethodName = methodName });
        return auditInfo;
    }

    private static string FindRepoRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "SufiChain.SufiPlatform.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Repository root was not found.");
    }

    private interface IDemoAppService
    {
        Task DeleteAsync();
    }

    private sealed class DemoAppService : IDemoAppService
    {
        public Task DeleteAsync() => Task.CompletedTask;
    }

    private sealed class TestableSufiAuditingInterceptor : SufiAuditingInterceptor
    {
        public TestableSufiAuditingInterceptor()
            : base(Substitute.For<IServiceScopeFactory>())
        {
        }

        public bool InvokeShouldIntercept(
            IAbpMethodInvocation invocation,
            AbpAuditingOptions options,
            IAuditingHelper auditingHelper)
        {
            return ShouldIntercept(invocation, options, auditingHelper);
        }
    }
}
