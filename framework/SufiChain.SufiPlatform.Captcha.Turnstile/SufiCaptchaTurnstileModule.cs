using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Captcha.Turnstile;

[DependsOn(
    typeof(SufiCaptchaModule),
    typeof(AbpSettingsModule)
)]
public class SufiCaptchaTurnstileModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClient(TurnstileCaptchaProvider.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        context.Services.TryAddEnumerable(ServiceDescriptor.Transient<ICaptchaProvider, TurnstileCaptchaProvider>());
    }
}
