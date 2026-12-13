using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SufiChain.SufiPlatform.SufiCMS.Analytics;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCMS;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(SufiCMSHttpApiModule))]
public class AnalyticsCaptureTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAuthentication()
            .AddCookie("Identity.Application", options =>
            {
                options.Cookie.Name = ".AspNetCore.Identity.Application";
            });
        context.Services.AddSingleton(AnalyticsCaptureTestHost.Recorder);
        context.Services.AddSingleton<IPublicAnalyticsAppService>(AnalyticsCaptureTestHost.Recorder);
    }
}

public sealed class AnalyticsCaptureTestHost : IAsyncDisposable
{
    public static RecordingPublicAnalyticsAppService Recorder { get; } = new();

    private WebApplication? _app;

    public HttpClient Client { get; private set; } = null!;

    public static async Task<AnalyticsCaptureTestHost> StartAsync()
    {
        var host = new AnalyticsCaptureTestHost();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production,
            ApplicationName = typeof(AnalyticsCaptureTestHost).Assembly.GetName().Name
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Host.UseAutofac();
        await builder.AddApplicationAsync<AnalyticsCaptureTestModule>();
        host._app = builder.Build();
        await host._app.InitializeApplicationAsync();
        host._app.UseRouting();
        host._app.UseAntiforgery();
        host._app.UseAuthorization();
        host._app.UseConfiguredEndpoints();
        await host._app.StartAsync();
        host.Client = new HttpClient { BaseAddress = new Uri(host._app.Urls.Single()) };
        return host;
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        if (_app != null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }
}

public sealed class RecordingPublicAnalyticsAppService : IPublicAnalyticsAppService
{
    public List<CaptureAnalyticsEventDto> Events { get; } = new();

    public Task CaptureAsync(CaptureAnalyticsEventDto input)
    {
        Events.Add(input);
        return Task.CompletedTask;
    }
}
