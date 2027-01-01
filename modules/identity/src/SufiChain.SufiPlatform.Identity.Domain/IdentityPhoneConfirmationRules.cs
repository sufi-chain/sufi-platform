using System.Threading.Tasks;
using SufiChain.SufiPlatform.Identity.Settings;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Identity;

/// <summary>
/// Phone confirmation is a registration step. It takes effect only when SufiCom has an enabled SMS provider.
/// The stored identity setting does not block password sign-in by itself.
/// </summary>
public static class IdentityPhoneConfirmationRules
{
    public const string SmsChannelEnabledSetting = "SufiCom.Channel.Sms.Enabled";

    public const string SmsProviderCodeSetting = "SufiCom.Channel.Sms.ProviderCode";

    public static async Task<bool> IsSmsProviderConfiguredAsync(ISettingProvider settingProvider)
    {
        if (!await settingProvider.IsTrueAsync(SmsChannelEnabledSetting))
        {
            return false;
        }

        var providerCode = await settingProvider.GetOrNullAsync(SmsProviderCodeSetting);
        return !string.IsNullOrWhiteSpace(providerCode);
    }

    public static async Task<bool> IsRequiredForRegistrationAsync(ISettingProvider settingProvider)
    {
        return await settingProvider.IsTrueAsync(IdentitySettingNames.SignIn.RequireConfirmedPhoneNumber)
               && await IsSmsProviderConfiguredAsync(settingProvider);
    }

    /// <summary>
    /// Seeded administrators often have no phone number. They cannot complete a confirmation flow,
    /// so an empty phone on an admin-role user does not block sign-in.
    /// </summary>
    public static bool IsExemptFromPhoneConfirmationSignIn(IdentityUser user, bool isInAdminRole)
    {
        return isInAdminRole && string.IsNullOrWhiteSpace(user.PhoneNumber);
    }

    public static async Task<bool> IsRequiredToConfirmPhoneToSignInAsync(
        ISettingProvider settingProvider,
        IdentityUser user,
        IdentityUserManager userManager)
    {
        if (user.PhoneNumberConfirmed)
        {
            return false;
        }

        if (!await IsRequiredForRegistrationAsync(settingProvider))
        {
            return false;
        }

        var isInAdminRole = await userManager.IsInRoleAsync(
            user,
            IdentityDataSeedConsts.AdminRoleNameDefaultValue);
        return !IsExemptFromPhoneConfirmationSignIn(user, isInAdminRole);
    }
}
