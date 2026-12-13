using Microsoft.Extensions.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal;

public static class ZarinPalHttpClientSetup
{
    public static IHttpClientBuilder Add(IServiceCollection services)
    {
        services.AddTransient<ZarinPalTimeoutHandler>();
        return services.AddHttpClient(ZarinPalPaymentProviderOptions.HttpClientName, client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
        }).AddHttpMessageHandler<ZarinPalTimeoutHandler>();
    }
}
