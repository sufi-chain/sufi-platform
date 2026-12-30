using System.Linq;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.Settings;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Account;

/// <summary>
/// Phone-first OTP registration is active only when OTP registration is allowed and a phone channel is available.
/// </summary>
public static class OtpPhoneFirstRegistrationRules
{
    public static async Task<bool> IsEnabledAsync(
        ISettingProvider settingProvider,
        IVerificationChannelAvailabilityChecker channelAvailabilityChecker)
    {
        if (!await settingProvider.IsTrueAsync(IdentitySettingNames.Otp.IsEnabled) ||
            !await settingProvider.IsTrueAsync(IdentitySettingNames.Otp.AllowRegistration) ||
            !await settingProvider.IsTrueAsync(IdentitySettingNames.Otp.PhoneFirstSignIn) ||
            !await IdentitySelfRegistrationRules.IsEnabledAsync(settingProvider))
        {
            return false;
        }

        var allowedSetting = await settingProvider.GetOrNullAsync(IdentitySettingNames.Otp.AllowedChannels);
        var allowedNames = ParseChannelList(allowedSetting);
        var available = await channelAvailabilityChecker.GetAvailableChannelsAsync();
        return available.Any(channel =>
            channel.IsPhoneChannel() &&
            allowedNames.Contains(channel.ToString(), StringComparer.OrdinalIgnoreCase));
    }

    private static HashSet<string> ParseChannelList(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Email" };
        }

        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
