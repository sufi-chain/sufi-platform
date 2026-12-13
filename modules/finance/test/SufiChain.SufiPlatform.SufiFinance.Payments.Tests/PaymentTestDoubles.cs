using NSubstitute;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

internal static class PaymentTestDoubles
{
    public static ZarinPalRecoverySettingsReader DisabledRecovery()
    {
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(Arg.Any<string>()).Returns(Task.FromResult<string?>(null));
        return new ZarinPalRecoverySettingsReader(settings);
    }
}
