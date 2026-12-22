using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.UI.Blazor.Server.Circuit;
using SufiChain.SufiPlatform.UI.Blazor.Server.MultiTenancy;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using Xunit;
using AbpCurrentTenant = Volo.Abp.MultiTenancy.ICurrentTenant;

namespace SufiChain.SufiPlatform.UI.Blazor.Tests;

public class UiBlazorServerReviewTests
{
    [Theory]
    [InlineData("/panel/dashboard", true)]
    [InlineData("/", true)]
    [InlineData("//evil.example", false)]
    [InlineData("/\\evil.example", false)]
    [InlineData("https://evil.example", false)]
    [InlineData("", false)]
    public void TenantSwitch_return_url_accepts_only_local_paths(string? returnUrl, bool expected)
    {
        SufiChain.SufiPlatform.UI.Blazor.Server.MultiTenancy.ApplicationBuilderExtensions.IsLocalReturnUrl(returnUrl).ShouldBe(expected);
    }

    [Fact]
    public async Task TenantSwitch_middleware_falls_back_when_mvc_does_not_handle_the_route()
    {
        var tenantId = Guid.NewGuid();
        var context = await InvokeSwitchAsync(
            $"/Account/SwitchTenant?tenantId={tenantId}&returnUrl=/panel",
            terminalStatusCode: StatusCodes.Status404NotFound);

        context.Response.StatusCode.ShouldBe(StatusCodes.Status302Found);
        context.Response.Headers.Location.ToString().ShouldBe("/panel");
        context.Response.Headers.SetCookie.ToString().ShouldContain($"__tenant={tenantId}");
    }

    [Fact]
    public async Task TenantSwitch_middleware_leaves_an_mvc_response_alone()
    {
        var context = await InvokeSwitchAsync(
            "/Account/SwitchTenant?returnUrl=/panel",
            terminalStatusCode: StatusCodes.Status200OK,
            terminalBody: "controller");

        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        context.Response.Headers.Location.ToString().ShouldBeEmpty();
    }

    [Fact]
    public async Task TenantSwitch_middleware_rejects_an_open_redirect()
    {
        var context = await InvokeSwitchAsync(
            "/Account/SwitchTenant?returnUrl=//evil.example",
            terminalStatusCode: StatusCodes.Status404NotFound);

        context.Response.Headers.Location.ToString().ShouldBe("/");
    }

    [Fact]
    public void CircuitIdAccessor_reads_the_async_local_value()
    {
        var accessor = new BlazorServerCircuitIdAccessor();
        accessor.CurrentCircuitId.ShouldBeNull();

        BlazorServerCircuitIdAccessor.SetCurrentCircuitId("circuit-1");
        accessor.CurrentCircuitId.ShouldBe("circuit-1");

        BlazorServerCircuitIdAccessor.SetCurrentCircuitId(null);
        accessor.CurrentCircuitId.ShouldBeNull();
    }

    [Fact]
    public void CurrentTenantAdapter_forwards_abp_tenant_state()
    {
        var tenantId = Guid.NewGuid();
        var abpTenant = Substitute.For<AbpCurrentTenant>();
        abpTenant.Id.Returns(tenantId);
        abpTenant.Name.Returns("Acme");
        abpTenant.IsAvailable.Returns(true);
        var change = Substitute.For<IDisposable>();
        abpTenant.Change(tenantId, "Acme").Returns(change);

        var adapter = new AbpCurrentTenantAdapter(abpTenant);

        adapter.Id.ShouldBe(tenantId);
        adapter.Name.ShouldBe("Acme");
        adapter.IsAvailable.ShouldBeTrue();
        adapter.Change(tenantId, "Acme").ShouldBe(change);
    }

    [Fact]
    public void SufiScripts_persists_the_prerendered_file_list()
    {
        var source = File.ReadAllText(Find("framework/SufiChain.SufiPlatform.UI.Blazor.Server/Components/SufiScripts.razor"));
        source.ShouldContain("TryTakeFromJson<List<string>>(PrerenderedKey, out var persistedFiles)");
        source.ShouldContain("PersistAsJson(PrerenderedKey, ScriptFiles)");
        source.ShouldContain("ScriptFiles = persistedFiles;");
    }

    private static async Task<DefaultHttpContext> InvokeSwitchAsync(
        string url,
        int terminalStatusCode,
        string? terminalBody = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.Configure<TenantSwitchOptions>(_ => { });
        var provider = services.BuildServiceProvider();

        var app = new ApplicationBuilder(provider);
        app.UseSpTenantSwitch();
        app.Run(async context =>
        {
            context.Response.StatusCode = terminalStatusCode;
            if (terminalBody != null)
            {
                await context.Response.WriteAsync(terminalBody);
            }
        });

        var context = new DefaultHttpContext
        {
            RequestServices = provider
        };
        var uri = new Uri("https://app.local" + url);
        context.Request.Scheme = uri.Scheme;
        context.Request.Host = new HostString(uri.Host);
        context.Request.Path = uri.AbsolutePath;
        context.Request.QueryString = new QueryString(uri.Query);
        context.Request.Method = HttpMethods.Get;
        context.Response.Body = new MemoryStream();

        await app.Build()(context);
        context.Response.Body.Position = 0;
        return context;
    }

    private static string Find(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, relative)))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        return Path.Combine(dir!.FullName, relative);
    }
}
