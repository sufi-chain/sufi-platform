using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal;

/// <summary>
/// Applies <see cref="ZarinPalRecoverySettings.HttpTimeoutSeconds"/> to each call.
/// The named client timeout stays infinite so this setting is the only deadline.
/// </summary>
public sealed class ZarinPalTimeoutHandler : DelegatingHandler
{
    private readonly IServiceScopeFactory _scopes;

    public ZarinPalTimeoutHandler(IServiceScopeFactory scopes)
    {
        _scopes = scopes;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var seconds = await ReadTimeoutSecondsAsync();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
        return await base.SendAsync(request, timeout.Token);
    }

    private async Task<int> ReadTimeoutSecondsAsync()
    {
        using var scope = _scopes.CreateScope();
        var settings = scope.ServiceProvider.GetRequiredService<ISettingProvider>();
        var raw = await settings.GetOrNullAsync(ZarinPalRecoverySettings.HttpTimeoutSeconds);
        return ZarinPalRecoveryPeriods.ReadBounded(
            raw,
            ZarinPalRecoverySettings.HttpTimeoutSecondsDefault,
            minimum: 1,
            maximum: 600);
    }
}
